using FocusSense.Core.Ai;
using FocusSense.Core.Collection;
using FocusSense.Core.Composing;
using FocusSense.Core.Models;
using FocusSense.Core.Suggesting;
using System;
using System.Windows.Automation;
using System.Windows.Threading;

namespace WpfApp1.Services
{
    /// <summary>采集层：两个定时器 + 上下文缓存，只对外暴露 LastContext 和 OnLog。</summary>
    public class FocusMonitor
    {
        private readonly UiaReader _reader = new UiaReader();
        private readonly ContextBuilder _builder = new ContextBuilder(new[] { "*" });
        private readonly WeightedRuleEngine _engine = new WeightedRuleEngine();

        private DispatcherTimer _poll;
        private DispatcherTimer _probe;
        private string _lastKey = "";
        private string _lastCtxKey = "";
        private DateTime _lineEnteredAt = DateTime.Now;

        /// <summary>上一次真实前台上下文，供按钮使用（避免按钮抢焦点后读到自身）。</summary>
        public ContextData LastContext { get; private set; }

        /// <summary>上次采集到的加权证据与路由结果。</summary>
        public RankResult LastRank { get; private set; }

        /// <summary>当前前台应用无法读取文本时为 true，供 AI 层给出明确提示。</summary>
        public bool CurrentUnreadable { get; private set; }

        /// <summary>供界面回写用户反馈，调整意图权重。</summary>
        public void Feedback(string tag, bool useful) { _engine.Feedback(tag, useful); }

        public event Action<string> OnLog;

        public void Start()
        {
            if (_poll != null) return;

            _poll = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(300) };
            _poll.Tick += (s, e) => PollFocus();
            _poll.Start();

            _probe = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(800) };
            _probe.Tick += (s, e) => CoreProbe();
            _probe.Start();
        }

        public void Stop()
        {
            if (_poll != null) { _poll.Stop(); _poll = null; }
            if (_probe != null) { _probe.Stop(); _probe = null; }
        }

        private void Log(string msg)
        {
            var h = OnLog;
            if (h != null) h(msg);
        }

        private void PollFocus()
        {
            try
            {
                var el = AutomationElement.FocusedElement;
                if (el == null) return;

                int pid = el.Current.ProcessId;
                if (pid == System.Diagnostics.Process.GetCurrentProcess().Id) return;

                string name = el.Current.Name;
                string type = el.Current.ControlType.ProgrammaticName;
                string key = pid + "|" + type + "|" + name;

                if (key == _lastKey) return;
                _lastKey = key;

                Log("[焦点] " + type + " | " + AiText.MaskSensitive(name) + " | PID=" + pid);
            }
            catch (ElementNotAvailableException) { }
            catch (System.Runtime.InteropServices.COMException) { }
            catch (Exception ex) { Log("[焦点错误] " + ex.GetType().Name); }
        }

        private void CoreProbe()
        {
            try
            {
                ContextData ctx = _reader.ReadForeground();
                if (ctx == null)
                {
                    HandleUnreadable();
                    return;
                }

                ctx = _builder.Build(ctx);
                if (ctx == null)
                {
                    HandleUnreadable();
                    return;
                }
                if (IsTrivialLine(ctx.CaretLine) || IsMeaningless(ctx.CaretLine, ctx.ControlName)) return;

                CurrentUnreadable = false;
                ctx.DisplayLine = ResolveDisplayLine(ctx);

                string key = ctx.ProcessName + "|" + ctx.WindowTitle
                           + "|" + ctx.LineNumber + "|" + (ctx.DisplayLine ?? "");
                bool changed = false;
                if (key != _lastCtxKey)
                {
                    _lastCtxKey = key;
                    _lineEnteredAt = DateTime.Now;
                    changed = true;
                    Log("[上下文] " + ctx.ProcessName + " | "
                        + AiText.MaskOutput(ctx.WindowTitle ?? "")
                        + " | 第 " + ctx.LineNumber + " 行 | "
                        + AiText.MaskOutput(AiText.MaskSensitive(ctx.DisplayLine ?? "")));
                }

                ctx.DwellSeconds = (DateTime.Now - _lineEnteredAt).TotalSeconds;
                LastContext = ctx;
                LastRank = _engine.Analyze(ctx);


            }
            catch (ElementNotAvailableException) { }
            catch (System.Runtime.InteropServices.COMException) { }
            catch (InvalidOperationException) { }
            catch (Exception ex) { Log("[采集错误] " + ex.GetType().Name + " " + ex.Message); }
        }

        private void HandleUnreadable()
        {
            ContextData id = _reader.ReadForegroundIdentity();
            if (id == null) return;   // 焦点在自身程序（点按钮），保留缓存

            CurrentUnreadable = true;

            if (LastContext == null) return;
            if (string.Equals(LastContext.ProcessName, id.ProcessName,
                    StringComparison.OrdinalIgnoreCase)) return;

            LastContext = null;
            LastRank = null;
            _lastCtxKey = "";
            Log("[上下文] 已切换到 " + id.ProcessName + "（无法读取文本），缓存已清空");
        }

        private static bool IsTrivialLine(string s)
        {
            if (string.IsNullOrEmpty(s)) return true;
            string t = s.Trim();
            if (t.Length == 0) return true;
            return System.Text.RegularExpressions.Regex.IsMatch(
                t, @"^[\d\s%.,:：+\-*/=<>]+$");
        }

        private static string ResolveDisplayLine(FocusSense.Core.Models.ContextData ctx)
        {
            string caret = ctx.CaretLine ?? "";
            string proc = (ctx.ProcessName ?? "").ToLowerInvariant();
            bool isChat = proc.Contains("qq") || proc.Contains("wechat") || proc.Contains("weixin");

            if (isChat)
            {
                string cn = ctx.ControlName ?? "";
                if (cn.Length > caret.Length + 4 && cn.IndexOf(caret, StringComparison.Ordinal) >= 0)
                    return cn;
            }
            return caret;
        }

        private static bool IsMeaningless(string caret, string controlName)
        {
            string t = (caret ?? "").Trim();
            if (t.Length == 0) return true;

            if (t == "￼" || t == "\uFFFC") return true;

            if (System.Text.RegularExpressions.Regex.IsMatch(
                    t, @"^@全体成员\s*$")) return true;

            if (System.Text.RegularExpressions.Regex.IsMatch(
                    t, @"^\[?[^\[\]]{0,10}(表情|图片|动画表情)[^\[\]]{0,10}\]?$"))
                return true;

            if (t.Length < 4)
            {
                string cn = (controlName ?? "").Trim();
                if (cn.Length <= t.Length) return true;
            }
            return false;
        }
    }
}
