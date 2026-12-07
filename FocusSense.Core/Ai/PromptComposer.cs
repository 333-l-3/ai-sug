using System;
using System.Text;
using FocusSense.Core.Models;
using FocusSense.Core.Suggesting;

namespace FocusSense.Core.Ai
{
    public static class PromptComposer
    {
        public enum AppScene { Edit, Chat, Web }

        private static AppScene SceneOf(string processName)
        {
            string p = (processName ?? "").ToLowerInvariant();
            string[] chat = { "qq", "wechat", "weixin" };
            foreach (string s in chat)
                if (p.Contains(s)) return AppScene.Chat;
            string[] web = { "chrome", "msedge", "firefox" };
            foreach (string s in web)
                if (p.Contains(s)) return AppScene.Web;
            return AppScene.Edit;
        }

        public static string System(RankResult rank, string processName = null)
        {
            AppScene scene = SceneOf(processName);
            var sb = new StringBuilder();

            sb.Append("你是桌面助手，只读。基于给定内容给一条有用、简洁的中文建议。\n");
            sb.Append("输出纯文本 1–2 句，不写 Markdown、编号、URL、引号。\n");
            sb.Append("只依据给定内容回答。缺信息时给保守判断，不说“需要更多上下文”或“无法确定”。\n");
            sb.Append("末尾可附 [[intent=类别,conf=0-1]]，此行不展示给用户。\n");

            if (scene == AppScene.Chat)
                sb.Append("你在读聊天消息：只解释消息内容，不假设用户要发送、回复或执行操作。\n");
            else if (scene == AppScene.Web)
                sb.Append("你在读网页内容：只概述页面信息，不假设用户要点击或操作。\n");

            if (rank != null && rank.Mode == PromptMode.RuleLed)
            {
                string c = Contract(rank.TopTag);
                if (!string.IsNullOrEmpty(c)) sb.Append(c);
            }

            return sb.ToString();
        }

        public static string User(ContextData ctx, RankResult rank)
        {
            AppScene scene = SceneOf(ctx.ProcessName);
            var sb = new StringBuilder();

            string caret = string.IsNullOrEmpty(ctx.DisplayLine)
                ? (ctx.CaretLine ?? "") : ctx.DisplayLine;
            sb.Append("当前消息：").Append(AiText.MaskSensitive(caret)).Append("\n");

            string context = BuildContextText(ctx, scene);
            if (!string.IsNullOrEmpty(context))
            {
                sb.Append("\n").Append(context).Append("\n");
            }

            if (rank != null && rank.Ranked != null && rank.Ranked.Count > 0)
            {
                sb.Append("\n线索（可选参考）：\n");
                for (int i = 0; i < rank.Ranked.Count; i++)
                {
                    Evidence e = rank.Ranked[i];
                    sb.Append("- ").Append(e.SignalId).Append("(")
                      .Append(e.Score.ToString("0.00")).Append("):")
                      .Append(AiText.MaskSensitive(e.Snippet ?? "")).Append("\n");
                }
            }

            string env = ctx.ProcessName ?? "";
            if (!string.IsNullOrEmpty(env))
                sb.Append("\n来源：").Append(env).Append("\n");

            return sb.ToString();
        }

        private static string BuildContextText(ContextData ctx, AppScene scene)
        {
            string full = ctx.FullText ?? "";
            string caret = ctx.CaretLine ?? "";
            if (string.IsNullOrWhiteSpace(full)) return "";

            if (scene == AppScene.Chat)
            {
                string before = WindowBefore(full, caret, 2);
                return string.IsNullOrEmpty(before) ? "" : "【相邻消息·弱相关，仅供参考】" + before;
            }

            if (scene == AppScene.Web)
            {
                string head = HeadLines(full, 3);
                return "【网页开头·中相关】" + (string.IsNullOrEmpty(head) ? "" : head);
            }

            string around = WindowAround(full, caret, 3, 1);
            return "【同文档连续行·强相关】" + around;
        }

        private static string WindowBefore(string full, string caret, int count)
        {
            string[] lines = full.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
            string c = caret.Trim();
            int idx = -1;
            for (int i = 0; i < lines.Length; i++)
            {
                if (c.Length > 0 && lines[i].Trim() == c) { idx = i; break; }
            }
            if (idx < 0) return "";

            int start = Math.Max(0, idx - count);
            var sb = new StringBuilder();
            for (int i = start; i < idx; i++)
            {
                string line = lines[i].Trim();
                if (line.Length > 0) sb.Append(line).Append(" | ");
            }
            return sb.ToString().TrimEnd(' ', '|');
        }

        private static string WindowAround(string full, string caret, int before, int after)
        {
            string[] lines = full.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
            string c = caret.Trim();
            int idx = -1;
            for (int i = 0; i < lines.Length; i++)
            {
                if (c.Length > 0 && lines[i].Trim() == c) { idx = i; break; }
            }
            if (idx < 0) return "";

            int start = Math.Max(0, idx - before);
            int end = Math.Min(lines.Length - 1, idx + after);
            var sb = new StringBuilder();
            for (int i = start; i <= end; i++)
            {
                string line = lines[i].Trim();
                if (line.Length == 0) continue;
                sb.Append(i == idx ? "▶ " : "  ").Append(line);
                if (i < end) sb.Append("\n");
            }
            return sb.ToString();
        }

        private static string HeadLines(string full, int count)
        {
            string[] lines = full.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
            var sb = new StringBuilder();
            int n = Math.Min(count, lines.Length);
            for (int i = 0; i < n; i++)
            {
                string line = lines[i].Trim();
                if (line.Length == 0) continue;
                sb.Append(line);
                if (i < n - 1) sb.Append(" | ");
            }
            return sb.ToString().TrimEnd(' ', '|');
        }

        private static string Contract(string tag)
        {
            switch (tag)
            {
                case "error":
                    return "聚焦排查：给 1–3 条按顺序执行的动作，不解释原理。\n";
                case "file":
                    return "聚焦文件：说用什么打开或处理，再给定位方法。\n";
                case "schedule":
                    return "聚焦日程：直接说该做什么、何时做。\n";
                default:
                    return "";
            }
        }
    }
}
