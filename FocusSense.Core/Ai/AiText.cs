using System;

namespace FocusSense.Core.Ai
{
    /// <summary>提示词前后处理：脱敏、去引号、去掉复述式开场白。纯函数，可单测。</summary>
    public static class AiText
    {
        private static readonly string[] LeadIns = {
            "当前行显示", "当前行是", "当前行内容", "当前行文本",
            "这一行显示", "这一行是", "这行内容是", "该行显示", "该行内容",
            "你提到的", "你提到", "用户提到的", "用户正在",
            "从当前行看", "根据当前行", "根据当前行内容",
            "建议你", "建议您", "可以尝试", "建议先", "请先", "建议核实"
        };

        /// <summary>发送前脱敏：密钥、密码字段、邮箱，并截断超长文本。</summary>
        public static string MaskSensitive(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            s = System.Text.RegularExpressions.Regex.Replace(s, @"sk-[A-Za-z0-9]{10,}", "sk-***");
            s = System.Text.RegularExpressions.Regex.Replace(
                s, @"(?i)(password|passwd|pwd|token|secret|apikey)\s*[=:]\s*\S+", "$1=***");
            s = System.Text.RegularExpressions.Regex.Replace(
                s, @"[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+", "***@***");
            return s.Length > 200 ? s.Substring(0, 200) : s;
        }

        /// <summary>展示前清洗：路径中的用户名脱敏，去掉各类引号。</summary>
        public static string MaskOutput(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";

            s = System.Text.RegularExpressions.Regex.Replace(
                s, @"([A-Za-z]:\\Users\\)[^\\]+", "$1***");

            s = s.Replace("「", "").Replace("」", "");
            s = s.Replace("\"", "");
            s = s.Replace("\u201C", "").Replace("\u201D", "");
            s = s.Replace("'", "");
            return s;
        }

        /// <summary>只剥一次开场白，避免循环剥掉有效语义。</summary>
        public static string StripLeadInOnce(string s)
        {
            if (string.IsNullOrEmpty(s)) return s;
            foreach (string l in LeadIns)
            {
                if (s.StartsWith(l))
                    return s.Substring(l.Length).TrimStart('，', '。', '：', ':', '、', ' ');
            }
            return s;
        }

        /// <summary>按句末标点截断，避免把句子从中间切断。</summary>
        public static string CutAtSentence(string s, int maxLen)
        {
            if (string.IsNullOrEmpty(s) || s.Length <= maxLen) return s;
            string cut = s.Substring(0, maxLen);
            int best = -1;
            for (int i = 0; i < cut.Length; i++)
            {
                char c = cut[i];
                if (c == '。' || c == '！' || c == '？' || c == '.' || c == '!' || c == '?') best = i;
            }
            if (best >= maxLen / 2) return cut.Substring(0, best + 1);
            return cut.TrimEnd() + "…";
        }

        /// <summary>去掉标点与空白，用于复述检测。</summary>
        public static string NormalizeForCompare(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            var sb = new System.Text.StringBuilder();
            foreach (char c in s)
                if (!char.IsWhiteSpace(c) && !char.IsPunctuation(c)) sb.Append(c);
            return sb.ToString();
        }

        /// <summary>
        /// 是否照抄原文。短文本放宽：只有几乎逐字等于原文才拦截；
        /// 输出比原文明显变长视为有实质补充，不判复述。
        /// </summary>
        public static double OverlapRatio(string output, string original)
        {
            string a = NormalizeForCompare(output);
            string b = NormalizeForCompare(original);
            if (b.Length < 8 || a.Length == 0) return 0;

            if (a.Length > b.Length * 1.3) return 0;
            if (a == b) return 1.0;

            if (a.StartsWith(b, System.StringComparison.Ordinal)
                && b.Length >= a.Length * 0.9) return 0.9;

            int common = LongestCommonSubstring(a, b);
            double ratio = (double)common / b.Length;
            return ratio >= 0.92 && a.Length <= b.Length * 1.1 ? 0.9 : 0.0;
        }

        private static int LongestCommonSubstring(string a, string b)
        {
            int best = 0;
            for (int i = 0; i < a.Length; i++)
            {
                for (int j = 0; j < b.Length; j++)
                {
                    int k = 0;
                    while (i + k < a.Length && j + k < b.Length && a[i + k] == b[j + k]) k++;
                    if (k > best) best = k;
                }
            }
            return best;
        }

        /// <summary>抽取模型附带的 [[intent=...,conf=...]] 元数据，仅用于日志。</summary>
        public static string ExtractMeta(string s, out string meta)
        {
            meta = "";
            if (string.IsNullOrEmpty(s)) return s;
            System.Text.RegularExpressions.Match m =
                System.Text.RegularExpressions.Regex.Match(s, @"\[\[([^\]]+)\]\]");
            if (!m.Success) return s;
            meta = m.Groups[1].Value;
            return (s.Substring(0, m.Index) + s.Substring(m.Index + m.Length)).Trim();
        }
    }
}
