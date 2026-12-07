using System;

namespace WpfApp1
{
    /// <summary>
    /// 窗口间轻量通信总线：悬浮球与主页面通过事件解耦，互不持有引用。
    /// </summary>
    public static class AppBus
    {
        /// <summary>运行状态：待命 / 采集中 / 请求中</summary>
        public static event Action<string> StateChanged;

        /// <summary>路由模式：RuleLed / Hybrid / AiLed</summary>
        public static event Action<string> ModeChanged;

        /// <summary>触发 AI 建议（悬浮球单击或菜单）</summary>
        public static event Action RequestAi;

        /// <summary>AI 建议结果，供悬浮球气泡显示</summary>
        public static event Action<string> SuggestionReady;

        public static void RaiseState(string state)
        {
            var h = StateChanged;
            if (h != null) h(state);
        }

        public static void RaiseMode(string mode)
        {
            var h = ModeChanged;
            if (h != null) h(mode);
        }

        public static void RaiseRequestAi()
        {
            var h = RequestAi;
            if (h != null) h();
        }

        public static void RaiseSuggestion(string text)
        {
            var h = SuggestionReady;
            if (h != null) h(text);
        }
    }
}
