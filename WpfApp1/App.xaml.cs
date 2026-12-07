using System;
using System.Speech.Synthesis;
using System.Windows;
using WpfApp1.Services;
using WpfApp1.Settings;

namespace WpfApp1
{
    public partial class App : Application
    {
        private MainWindow _main;
        private FocusMonitor _monitor;
        private AiRunner _ai;
        private SpeechSynthesizer _speech;
        private AppSettings _settings;

        public FocusMonitor Monitor { get { return _monitor; } }
        public AiRunner Ai { get { return _ai; } }
        public AppSettings Settings { get { return _settings; } }

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            _main = new MainWindow();

            _settings = AppSettings.Load();

            _monitor = new FocusMonitor();
            _ai = new AiRunner(Dispatcher);

            InitSpeech();

            _monitor.OnLog += OnCoreLog;
            _ai.OnLog += OnCoreLog;
            AppBus.RequestAi += TriggerAi;

            _monitor.Start();
        }

        private void InitSpeech()
        {
            try
            {
                _speech = new SpeechSynthesizer();
                ApplyVoiceSettings();
                Log("[语音] 初始化完成");
            }
            catch (Exception ex)
            {
                _speech = null;
                Log("[语音] 初始化失败: " + ex.GetType().Name + " " + ex.Message);
            }
        }

        public void ApplyVoiceSettings()
        {
            if (_speech == null || _settings == null) return;
            try
            {
                _speech.Rate = _settings.VoiceRate;

                bool found = false;
                if (!string.IsNullOrEmpty(_settings.VoiceName))
                {
                    foreach (InstalledVoice v in _speech.GetInstalledVoices())
                    {
                        if (string.Equals(v.VoiceInfo.Name, _settings.VoiceName,
                                StringComparison.OrdinalIgnoreCase))
                        {
                            _speech.SelectVoice(v.VoiceInfo.Name);
                            found = true;
                            break;
                        }
                    }
                }
                if (!found)
                {
                    foreach (InstalledVoice v in _speech.GetInstalledVoices())
                    {
                        if (v.VoiceInfo.Culture.Name.ToLowerInvariant().StartsWith("zh"))
                        {
                            _speech.SelectVoice(v.VoiceInfo.Name);
                            found = true;
                            break;
                        }
                    }
                }
                Log("[语音] 设置已应用：启用=" + _settings.VoiceEnabled
                    + " 语速=" + _settings.VoiceRate + " 语音=" + _speech.Voice.Name);
            }
            catch (Exception ex)
            {
                Log("[语音] 应用设置失败: " + ex.GetType().Name);
            }
        }

        private void Log(string msg)
        {
            if (_main != null) _main.AppendLog(msg);
            else System.Diagnostics.Debug.WriteLine(msg);
        }

        private void Speak(string text)
        {
            if (_settings == null || !_settings.VoiceEnabled) return;
            if (_speech == null || string.IsNullOrEmpty(text)) return;
            try
            {
                bool hasChinese = System.Text.RegularExpressions.Regex.IsMatch(
                    text, @"[\u4e00-\u9fff]");
                if (hasChinese && !_speech.Voice.Culture.Name.ToLowerInvariant().StartsWith("zh"))
                {
                    foreach (InstalledVoice v in _speech.GetInstalledVoices())
                    {
                        if (v.VoiceInfo.Culture.Name.ToLowerInvariant().StartsWith("zh"))
                        {
                            _speech.SelectVoice(v.VoiceInfo.Name);
                            break;
                        }
                    }
                }

                Log("[语音] 朗读（" + _speech.Voice.Name + "）："
                    + (text.Length > 24 ? text.Substring(0, 24) + "…" : text));
                _speech.SpeakAsyncCancelAll();
                _speech.SpeakAsync(text);
            }
            catch (Exception ex)
            {
                Log("[语音] 朗读失败: " + ex.GetType().Name + " " + ex.Message);
            }
        }

        private static string ExtractAdvice(string msg)
        {
            int p = msg.IndexOf(']');
            string text = p >= 0 && p + 1 < msg.Length ? msg.Substring(p + 1).Trim() : msg;
            int q = text.LastIndexOf('（');
            if (q > 0) text = text.Substring(0, q).Trim();
            return text;
        }

        public void TriggerAi()
        {
            var ctx = _monitor.LastContext;
            if (ctx == null)
            {
                if (_monitor.CurrentUnreadable)
                    OnCoreLog("[采集] 当前应用无法读取文本内容，请切换到可读取的窗口");
                else
                    OnCoreLog("[采集] 暂无缓存上下文");
                return;
            }
            _ai.Run(ctx);
        }

        private void OnCoreLog(string msg)
        {
            if (msg.StartsWith("[AI/", StringComparison.Ordinal))
            {
                AppBus.RaiseSuggestion(msg);
                AppBus.RaiseState("空闲");
                Speak(ExtractAdvice(msg));
            }
            else if (msg.StartsWith("[AI] 请求中", StringComparison.Ordinal))
                AppBus.RaiseState("请求中");
            else if (IsFinished(msg))
                AppBus.RaiseState("空闲");

            if (_main != null) _main.AppendLog(msg);
        }

        private static bool IsFinished(string msg)
        {
            return msg.StartsWith("[跳过]", StringComparison.Ordinal)
                || msg.StartsWith("[采集]", StringComparison.Ordinal)
                || msg.IndexOf("调用失败", StringComparison.Ordinal) >= 0
                || msg.IndexOf("复述原文", StringComparison.Ordinal) >= 0
                || msg.IndexOf("输出越界", StringComparison.Ordinal) >= 0;
        }

        public void ShowMain()
        {
            if (_main == null) return;
            _main.Show();
            if (_main.WindowState == WindowState.Minimized)
                _main.WindowState = WindowState.Normal;
        }

        public void ShowSettings()
        {
            var win = new SettingsWindow(_settings);
            win.Show();
        }

        protected override void OnExit(ExitEventArgs e)
        {
            if (_monitor != null) _monitor.Stop();
            if (_speech != null) _speech.Dispose();
            base.OnExit(e);
        }
    }
}
