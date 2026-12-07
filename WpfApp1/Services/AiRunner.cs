using FocusSense.Core.Ai;
using FocusSense.Core.Models;
using FocusSense.Core.Suggesting;
using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Threading;

namespace WpfApp1.Services
{
    /// <summary>AI 层：加权路由 + 分通道提示词 + 输出过滤，结果通过 OnLog 回主窗。</summary>
    public class AiRunner
    {
        private readonly AiClient _client = new AiClient(new AiConfig());
        private readonly WeightedRuleEngine _engine;
        private readonly Dispatcher _dispatcher;
        private bool _busy;

        public event Action<string> OnLog;
        public bool IsBusy { get { return _busy; } }

        public AiRunner(Dispatcher dispatcher, WeightedRuleEngine engine = null)
        {
            _dispatcher = dispatcher;
            _engine = engine ?? new WeightedRuleEngine();
        }

        private void Log(string msg)
        {
            var h = OnLog;
            if (h != null) h(msg);
        }

        public void Run(ContextData ctx)
        {
            if (_busy) { Log("[AI] 上一请求未返回，本次跳过"); return; }
            if (ctx == null) { Log("[采集] 暂无缓存上下文"); return; }
            if ((DateTime.Now - ctx.Time).TotalSeconds > 60) { Log("[跳过] 缓存已过期"); return; }

            RankResult rank = _engine.Analyze(ctx);
            Log("[路由] " + rank.Mode + "/" + rank.TopTag);

            string sys = PromptComposer.System(rank, ctx.ProcessName);
            string usr = PromptComposer.User(ctx, rank);
            double temp = rank.Mode == PromptMode.AiLed ? 0.5 : 0.2;

            _busy = true;
            Log("[AI] 请求中…");

            ContextData snap = ctx;
            RankResult snapRank = rank;

            Task.Run(() =>
            {
                try { return _client.Chat(sys, usr, temp); }
                catch (Exception) { return null; }
            })
            .ContinueWith(t =>
            {
                _dispatcher.BeginInvoke(new Action(() =>
                {
                    _busy = false;

                    string tag = "（" + snap.ProcessName + " 第 " + snap.LineNumber + " 行）";
                    string r = t.Result;
                    if (string.IsNullOrEmpty(r)) { Log("[AI] 调用失败" + tag); return; }

                    string meta;
                    r = AiText.ExtractMeta(r, out meta);
                    if (!string.IsNullOrEmpty(meta)) Log("[AI自评] " + meta + tag);

                    string a = AiText.StripLeadInOnce(AiText.MaskOutput(r.Trim()));

                    if (AiText.OverlapRatio(a, snap.CaretLine ?? "") >= 0.7)
                    {
                        Log("[AI] 复述原文，已忽略" + tag);
                        return;
                    }

                    string[] banned = { "powershell", "cmd.exe", "regedit", "注册表", "结束进程", "卸载" };
                    var kept = new List<string>();
                    bool machineOnly = false;
                    foreach (string sentence in SplitSentences(a))
                    {
                        bool bad = false;
                        foreach (string w in banned)
                        {
                            if (sentence.IndexOf(w, StringComparison.OrdinalIgnoreCase) >= 0)
                            {
                                bad = true;
                                break;
                            }
                        }
                        if (sentence.Contains("```") || sentence.Contains("http://")
                            || sentence.Contains("https://")) bad = true;
                        if (sentence.Contains("需要更多上下文") || sentence.Contains("无法确定"))
                        {
                            bad = true;
                            machineOnly = true;
                        }
                        if (!bad) kept.Add(sentence);
                    }
                    if (kept.Count == 0)
                    {
                        a = machineOnly
                            ? "这条内容信息有限，结合前后文看会更清楚。"
                            : "";
                        if (string.IsNullOrEmpty(a))
                        {
                            Log("[AI] 输出越界，已丢弃" + tag);
                            return;
                        }
                    }
                    else a = string.Join("", kept.ToArray());

                    int maxLen = snapRank.Mode == PromptMode.RuleLed ? 140 : 110;
                    a = AiText.CutAtSentence(a, maxLen);
                    a = System.Text.RegularExpressions.Regex.Replace(a, @"\s+", " ").Trim();

                    Log("[AI/" + snapRank.Mode + "] " + a + tag);
                }));
            });
        }

        private static string[] SplitSentences(string s)
        {
            var list = new List<string>();
            var cur = new StringBuilder();
            foreach (char c in s)
            {
                cur.Append(c);
                if (c == '。' || c == '！' || c == '？' || c == '.' || c == '!' || c == '?')
                {
                    list.Add(cur.ToString());
                    cur.Length = 0;
                }
            }
            if (cur.Length > 0) list.Add(cur.ToString());
            return list.ToArray();
        }
    }
}
