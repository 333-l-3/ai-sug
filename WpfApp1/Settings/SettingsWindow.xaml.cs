using System;
using System.Speech.Synthesis;
using System.Windows;
using System.Windows.Controls;

namespace WpfApp1.Settings
{
    public partial class SettingsWindow : Window
    {
        private readonly AppSettings _settings;
        private SpeechSynthesizer _preview;

        public SettingsWindow(AppSettings settings)
        {
            InitializeComponent();
            _settings = settings;
            _preview = new SpeechSynthesizer();

            VoiceEnabledCheck.IsChecked = _settings.VoiceEnabled;
            RateSlider.Value = _settings.VoiceRate;
            RateText.Text = _settings.VoiceRate.ToString();
            RateSlider.ValueChanged += (s, e) => RateText.Text = ((int)RateSlider.Value).ToString();

            foreach (InstalledVoice v in _preview.GetInstalledVoices())
            {
                VoiceCombo.Items.Add(v.VoiceInfo.Name + " (" + v.VoiceInfo.Culture.Name + ")");
            }
            string selected = null;
            if (!string.IsNullOrEmpty(_settings.VoiceName))
            {
                foreach (var item in VoiceCombo.Items)
                {
                    string s = item as string ?? "";
                    if (s.StartsWith(_settings.VoiceName + " (", StringComparison.OrdinalIgnoreCase))
                    {
                        selected = s;
                        break;
                    }
                }
            }
            if (selected != null) VoiceCombo.SelectedItem = selected;
            else if (VoiceCombo.Items.Count > 0) VoiceCombo.SelectedIndex = 0;
        }

        private void TestButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (_preview == null) return;
                string display = VoiceCombo.SelectedItem as string;
                if (!string.IsNullOrEmpty(display))
                {
                    int p = display.IndexOf(" (");
                    _preview.SelectVoice(p > 0 ? display.Substring(0, p) : display);
                }
                _preview.Rate = (int)RateSlider.Value;
                _preview.SpeakAsyncCancelAll();
                _preview.Speak("这是一条测试建议，语音朗读效果预览。This is a test suggestion. Voice preview is working.");
            }
            catch (Exception ex)
            {
                MessageBox.Show("试听失败：" + ex.Message, "语音", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            _settings.VoiceEnabled = VoiceEnabledCheck.IsChecked == true;
            string display = VoiceCombo.SelectedItem as string ?? "";
            int p = display.IndexOf(" (");
            _settings.VoiceName = p > 0 ? display.Substring(0, p) : display;
            _settings.VoiceRate = (int)RateSlider.Value;
            _settings.Save();

            var app = Application.Current as App;
            if (app != null) app.ApplyVoiceSettings();

            Close();
        }

        protected override void OnClosed(EventArgs e)
        {
            if (_preview != null)
            {
                try { _preview.SpeakAsyncCancelAll(); _preview.Dispose(); } catch { }
                _preview = null;
            }
            base.OnClosed(e);
        }
    }
}
