using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using FocusSense.Core.Models;

namespace FocusSense.Core.Suggesting
{
    public class WeightedRuleEngine
    {
        private readonly WeightsConfig _cfg;
        private readonly Dictionary<string, Regex> _regexes;
        private readonly Dictionary<string, double> _preferences;

        public WeightedRuleEngine() : this(null) { }

        public WeightedRuleEngine(WeightsConfig cfg = null)
        {
            _cfg = cfg ?? WeightConfigLoader.Load();
            _regexes = new Dictionary<string, Regex>();
            foreach (var sig in _cfg.Signals ?? new List<SignalDef>())
            {
                if (sig == null || string.IsNullOrEmpty(sig.Id) || string.IsNullOrEmpty(sig.Pattern)) continue;
                try { _regexes[sig.Id] = new Regex(sig.Pattern, RegexOptions.IgnoreCase | RegexOptions.Compiled); }
                catch (ArgumentException) { }
            }
            _preferences = new Dictionary<string, double>();
        }

        public void Feedback(string tag, bool useful)
        {
            if (string.IsNullOrEmpty(tag)) return;
            double cur;
            if (!_preferences.TryGetValue(tag, out cur)) cur = 1.0;
            _preferences[tag] = useful ? Math.Min(1.3, cur * 1.1) : Math.Max(0.5, cur * 0.7);
        }

        public RankResult Analyze(ContextData ctx)
        {
            var result = new RankResult
            {
                Ranked = new List<Evidence>(),
                TopTag = "general",
                SecondTag = "general",
                Mode = PromptMode.AiLed
            };
            if (ctx == null) return result;

            var evidences = new List<Evidence>();
            foreach (var sig in _cfg.Signals ?? new List<SignalDef>())
            {
                Regex re;
                if (sig == null || !_regexes.TryGetValue(sig.Id, out re)) continue;
                foreach (var source in sig.Sources ?? new string[0])
                {
                    string text = GetSourceText(ctx, source);
                    if (string.IsNullOrEmpty(text)) continue;
                    Match m = Longest(re, text);
                    if (m == null || !m.Success) continue;

                    double sw = Lookup(_cfg.Sources, source, 0.5);
                    double rec = Lookup(_cfg.Recency, source, 0.5);
                    if (source == "Dwell") rec = ctx.DwellSeconds >= 5 ? 1.0 : 0.3;

                    double pref;
                    if (!_preferences.TryGetValue(sig.Tag, out pref) || pref <= 0) pref = 1.0;

                    double lenFactor = Math.Min(1.2, 0.8 + m.Value.Length * 0.02);
                    double score = sw * sig.Strength * rec * pref * lenFactor;
                    evidences.Add(new Evidence
                    {
                        SignalId = sig.Id,
                        Tag = string.IsNullOrEmpty(sig.Tag) ? "general" : sig.Tag,
                        Source = source,
                        Snippet = m.Value,
                        SourceWeight = sw,
                        Strength = sig.Strength,
                        Recency = rec,
                        Score = Math.Min(1.0, score),
                        Index = m.Index
                    });
                }
            }

            if (ctx.DwellSeconds >= 5)
            {
                double dw = Lookup(_cfg.Sources, "Dwell", 0.4);
                evidences.Add(new Evidence
                {
                    SignalId = "dwell",
                    Tag = "explain",
                    Source = "Dwell",
                    Snippet = "同行停留 " + ctx.DwellSeconds.ToString("0.0") + " 秒",
                    SourceWeight = dw,
                    Strength = 0.4,
                    Recency = 1.0,
                    Score = Math.Min(1.0, dw * 0.4)
                });
            }

            const double MinEvidenceScore = 0.40;
            evidences = evidences.Where(e => e.Score >= MinEvidenceScore).ToList();

            foreach (var group in evidences.GroupBy(e => e.Tag))
            {
                int distinct = group.Select(e => e.Source).Distinct().Count();
                if (distinct >= 2)
                    foreach (var e in group)
                        e.Score = Math.Min(1.0, e.Score * (1 + _cfg.CorroborationBonus));
            }

            var tagScores = new Dictionary<string, double>();
            foreach (var e in evidences)
            {
                double s;
                tagScores.TryGetValue(e.Tag, out s);
                tagScores[e.Tag] = (1 - (1 - s) * (1 - e.Score)) * 0.9;
            }

            var ordered = tagScores.OrderByDescending(kv => kv.Value).ToList();
            result.HasSignal = ordered.Count > 0;
            if (result.HasSignal)
            {
                result.TopTag = ordered[0].Key;
                result.TopScore = ordered[0].Value;
                result.SecondTag = ordered.Count > 1 ? ordered[1].Key : "general";
                double second = ordered.Count > 1 ? ordered[1].Value : 0;
                result.Gap = result.TopScore - second;
            }
            result.Ranked = evidences.OrderByDescending(e => e.Score).Take(_cfg.MaxEvidence).ToList();

            var th = _cfg.Thresholds;
            bool clearWinner = result.TopScore >= 0.45 && result.Gap >= 0.30;
            if (!result.HasSignal) result.Mode = PromptMode.AiLed;
            else if ((result.TopScore >= th.RuleLed || clearWinner) && result.Gap >= th.Gap)
                result.Mode = PromptMode.RuleLed;
            else if (result.TopScore >= th.Hybrid || result.Gap < th.Gap) result.Mode = PromptMode.Hybrid;
            else result.Mode = PromptMode.AiLed;

            return result;
        }

        private static double Lookup(Dictionary<string, double> dict, string key, double fallback)
        {
            double v;
            return dict != null && dict.TryGetValue(key, out v) ? v : fallback;
        }

        private string GetSourceText(ContextData ctx, string source)
        {
            switch (source)
            {
                case "CaretLine": return ctx.CaretLine;
                case "ControlName": return ctx.ControlName;
                case "WindowTitle": return ctx.WindowTitle;
                case "ProcessName": return ctx.ProcessName;
                case "FullText": return FullTextWindow(ctx);
                default: return null;
            }
        }

        private string FullTextWindow(ContextData ctx)
        {
            if (string.IsNullOrEmpty(ctx.FullText)) return null;
            string[] lines = ctx.FullText.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
            string caret = ctx.CaretLine ?? "";
            int center = -1;
            for (int i = 0; i < lines.Length; i++)
            {
                if (caret.Length > 0 && lines[i].Trim() == caret.Trim()) { center = i; break; }
            }
            if (center < 0) center = Math.Min(lines.Length - 1, Math.Max(0, ctx.LineNumber - 1));
            int half = Math.Max(1, _cfg.ContextWindowLines / 2);
            int start = Math.Max(0, center - half);
            int end = Math.Min(lines.Length - 1, center + half);
            var sb = new System.Text.StringBuilder();
            for (int i = start; i <= end; i++) sb.AppendLine(lines[i]);
            return sb.ToString();
        }

        private static Match Longest(Regex re, string text)
        {
            Match best = null;
            foreach (Match m in re.Matches(text))
                if (best == null || m.Value.Length > best.Value.Length) best = m;
            return best;
        }
    }
}
