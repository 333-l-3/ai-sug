using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using FocusSense.Core.Models;

namespace FocusSense.Core.Composing
{
    public class ContextBuilder
    {
        public const int MaxFullLength = 800;
        public const int MaxLineLength = 200;

        private readonly string[] _whitelist;

        public ContextBuilder(string[] whitelist = null)
        {
            _whitelist = whitelist ?? new[]
            {
                "notepad", "winword", "excel", "wps", "et",
                "explorer", "notepad++", "sublime_text"
            };
        }

        public ContextData Build(ContextData raw)
        {
            if (raw == null) return null;
            if (!IsAllowed(raw.ProcessName)) return null;

            raw.FullText = Cut(raw.FullText, MaxFullLength);
            raw.CaretLine = Cut(raw.CaretLine, MaxLineLength);
            return raw;
        }

        public bool IsAllowed(string processName)
        {
            if (string.IsNullOrEmpty(processName)) return false;
            if (_whitelist.Length == 1 && _whitelist[0] == "*") return true;

            for (int i = 0; i < _whitelist.Length; i++)
            {
                if (string.Equals(_whitelist[i], processName,
                        StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }

        private static string Cut(string s, int max)
        {
            if (string.IsNullOrEmpty(s)) return s;
            return s.Length <= max ? s : s.Substring(0, max);
        }
    }
}