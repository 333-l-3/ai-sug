using System;
using System.Collections.Generic;
using System.IO;
using System.Web.Script.Serialization;

namespace FocusSense.Core.Suggesting
{
    public static class WeightConfigLoader
    {
        public static WeightsConfig Load(string path = null)
        {
            path = path ?? DefaultPath();
            try
            {
                if (!File.Exists(path)) return Defaults();
                string json = File.ReadAllText(path);
                var cfg = new JavaScriptSerializer().Deserialize<WeightsConfig>(json);
                return cfg != null && cfg.Signals != null ? Normalize(cfg) : Defaults();
            }
            catch
            {
                return Defaults();
            }
        }

        private static string DefaultPath()
        {
            return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Config", "weights.json");
        }

        private static WeightsConfig Normalize(WeightsConfig cfg)
        {
            if (cfg.Sources == null) cfg.Sources = Defaults().Sources;
            if (cfg.Recency == null) cfg.Recency = Defaults().Recency;
            if (cfg.Thresholds == null) cfg.Thresholds = Defaults().Thresholds;
            if (cfg.MaxEvidence <= 0) cfg.MaxEvidence = 6;
            if (cfg.ContextWindowLines <= 0) cfg.ContextWindowLines = 3;
            if (cfg.CorroborationBonus <= 0) cfg.CorroborationBonus = 0.15;
            return cfg;
        }

        public static WeightsConfig Defaults()
        {
            var cfg = new WeightsConfig
            {
                Sources = new Dictionary<string, double>
                {
                    { "CaretLine", 1.0 }, { "ControlName", 0.85 }, { "WindowTitle", 0.70 },
                    { "FullText", 0.60 }, { "ProcessName", 0.50 }, { "Dwell", 0.40 }
                },
                Recency = new Dictionary<string, double>
                {
                    { "CaretLine", 1.0 }, { "ControlName", 0.9 }, { "WindowTitle", 0.8 },
                    { "FullText", 0.6 }, { "ProcessName", 0.5 }, { "Dwell", 0.7 }
                },
                Thresholds = new Thresholds { RuleLed = 0.65, Hybrid = 0.35, Gap = 0.15 },
                MaxEvidence = 6,
                ContextWindowLines = 3,
                CorroborationBonus = 0.15,
                Signals = new List<SignalDef>()
            };

            cfg.Signals.Add(Sig("win_path", "file", "[A-Za-z]:\\\\[^\\s<>|*?]+", 0.95, "CaretLine", "FullText"));
            cfg.Signals.Add(Sig("url", "file", "https?://[^\\s]+", 0.90, "CaretLine"));
            cfg.Signals.Add(Sig("filename_ext", "file", "\\.(docx?|xlsx?|pptx?|pdf|py|cs|java|md|txt|zip|rar)\\b", 0.70, "CaretLine"));
            cfg.Signals.Add(Sig("strong_error", "error", "Traceback|Exception|Unhandled|Stack ?trace|0x[0-9A-Fa-f]{8}|NullReference|SyntaxError|IndexError|TypeError|ValueError|cannot open|could not|permission denied|not found", 0.90, "CaretLine", "FullText"));
            cfg.Signals.Add(Sig("weak_error", "error", "错误|失败|无法|不能|异常|报错|超时|拒绝访问|打不开|找不到", 0.60, "CaretLine"));
            cfg.Signals.Add(Sig("deadline", "schedule", "今天|明天|后天|本周|下周|周[一二三四五六日天]|截止|deadline|待办|todo|提醒|提交|报名", 0.60, "CaretLine"));
            cfg.Signals.Add(Sig("clock", "schedule", "\\d{1,2}\\s*[:：]\\s*\\d{1,2}|\\d{1,2}\\s*月\\s*\\d{1,2}\\s*[日号]", 0.55, "CaretLine"));
            cfg.Signals.Add(Sig("question", "explain", "怎么|为什么|如何|怎么办|[?？]", 0.45, "CaretLine"));
            cfg.Signals.Add(Sig("code_hint", "code", "(def |class |return |= |;|\\{|\\}|function\\s)", 0.45, "CaretLine"));
            return cfg;
        }

        private static SignalDef Sig(string id, string tag, string pattern, double strength, params string[] sources)
        {
            return new SignalDef { Id = id, Tag = tag, Pattern = pattern, Strength = strength, Sources = sources };
        }
    }
}
