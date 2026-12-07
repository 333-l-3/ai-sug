using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Automation;
using System.Windows.Automation.Text;
using FocusSense.Core.Models;

namespace FocusSense.Core.Collection
{
    public class UiaReader
    {
        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();

        public ContextData ReadForeground()
        {
            try
            {
                IntPtr hwnd = GetForegroundWindow();
                if (hwnd == IntPtr.Zero) return null;

                AutomationElement win;
                try { win = AutomationElement.FromHandle(hwnd); }
                catch { return null; }
                if (win == null) return null;

                int pid = win.Current.ProcessId;
                if (pid == Process.GetCurrentProcess().Id) return null;

                string proc;
                try { proc = Process.GetProcessById(pid).ProcessName; }
                catch { return null; }

                AutomationElement doc = FindTextHost(win);
                if (doc == null) return null;

                AutomationElement focus = null;
                try
                {
                    var f = AutomationElement.FocusedElement;
                    if (f != null && f.Current.ProcessId == pid) focus = f;
                }
                catch { }

                AutomationElement target = focus ?? doc;
                if (target == null) return null;
                if (target.Current.IsOffscreen) return null;
                if (target.Current.IsPassword) return null;

                var ctx = new ContextData
                {
                    ProcessName = proc,
                    WindowTitle = win.Current.Name,
                    ControlType = ShortName(target.Current.ControlType.ProgrammaticName),
                    ControlName = target.Current.Name,
                    LineNumber = 1,
                    Time = DateTime.Now
                };

                FillText(ctx, doc);
                return ctx;
            }
            catch (ElementNotAvailableException) { return null; }
            catch (COMException) { return null; }
        }

        private static void FillText(ContextData ctx, AutomationElement doc)
        {
            object p;
            if (!doc.TryGetCurrentPattern(TextPattern.Pattern, out p))
            {
                object vp;
                if (doc.TryGetCurrentPattern(ValuePattern.Pattern, out vp))
                    ctx.FullText = ((ValuePattern)vp).Current.Value;
                return;
            }

            var tp = (TextPattern)p;
            var docRange = tp.DocumentRange;
            ctx.FullText = docRange.GetText(-1);

            var sel = tp.GetSelection();
            if (sel.Length == 0 || sel[0] == null)
            {
                // 网页等只读场景没有选区，取文档首行作为当前行
                var first = docRange.Clone();
                first.MoveEndpointByRange(TextPatternRangeEndpoint.End, first, TextPatternRangeEndpoint.Start);
                first.ExpandToEnclosingUnit(TextUnit.Line);
                ctx.CaretLine = first.GetText(-1).TrimEnd('\r', '\n');
                ctx.LineNumber = 1;
                return;
            }

            var caret = sel[0];

            var line = caret.Clone();
            line.ExpandToEnclosingUnit(TextUnit.Line);
            ctx.CaretLine = line.GetText(-1).TrimEnd('\r', '\n');

            var prefix = docRange.Clone();
            prefix.MoveEndpointByRange(TextPatternRangeEndpoint.End, line, TextPatternRangeEndpoint.Start);
            ctx.LineNumber = Math.Max(1, Normalize(prefix.GetText(-1)).Split('\n').Length);
        }

        /// <summary>只读取前台窗口的进程名与标题，不要求存在文本控件。</summary>
        public ContextData ReadForegroundIdentity()
        {
            try
            {
                IntPtr hwnd = GetForegroundWindow();
                if (hwnd == IntPtr.Zero) return null;

                AutomationElement win;
                try { win = AutomationElement.FromHandle(hwnd); }
                catch { return null; }
                if (win == null) return null;

                int pid = win.Current.ProcessId;
                if (pid == Process.GetCurrentProcess().Id) return null;

                string proc;
                try { proc = Process.GetProcessById(pid).ProcessName; }
                catch { return null; }

                return new ContextData
                {
                    ProcessName = proc,
                    WindowTitle = win.Current.Name,
                    Time = DateTime.Now
                };
            }
            catch (ElementNotAvailableException) { return null; }
            catch (COMException) { return null; }
        }

        private static AutomationElement FindTextHost(AutomationElement win)
        {
            var docCond = new PropertyCondition(
                AutomationElement.ControlTypeProperty, ControlType.Document);
            var doc = win.FindFirst(TreeScope.Descendants, docCond);
            if (doc != null) return doc;

            var editCond = new PropertyCondition(
                AutomationElement.ControlTypeProperty, ControlType.Edit);
            var edits = win.FindAll(TreeScope.Descendants, editCond);
            foreach (AutomationElement e in edits)
            {
                string name = e.Current.Name == null ? "" : e.Current.Name;
                if (name.IndexOf("地址", StringComparison.OrdinalIgnoreCase) >= 0
                    || name.IndexOf("Address", StringComparison.OrdinalIgnoreCase) >= 0
                    || name.IndexOf("搜索", StringComparison.OrdinalIgnoreCase) >= 0)
                    continue;
                return e;
            }
            return null;
        }

        private static string ShortName(string programmaticName)
        {
            if (programmaticName == null) return null;
            int i = programmaticName.LastIndexOf('.');
            return i < 0 ? programmaticName : programmaticName.Substring(i + 1);
        }

        private static string Normalize(string s)
        {
            return s.Replace("\r\n", "\n").Replace('\r', '\n');
        }
    }
}
