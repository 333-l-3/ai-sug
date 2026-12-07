using System;
using System.Collections.Generic;
using System.IO;

namespace WpfApp1.Settings
{
    public class AppSettings
    {
        public bool VoiceEnabled { get; set; }
        public string VoiceName { get; set; }
        public int VoiceRate { get; set; }

        // 后期扩展预留：形象管控、AI 语音替换
        public bool AvatarEnabled { get; set; }
        public string VoiceEngine { get; set; }

        private static string FilePath
        {
            get
            {
                string dir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "FocusSense");
                return Path.Combine(dir, "settings.txt");
            }
        }

        public static AppSettings Load()
        {
            var s = Defaults();
            try
            {
                if (!File.Exists(FilePath)) return s;
                foreach (string raw in File.ReadAllLines(FilePath))
                {
                    string line = raw == null ? "" : raw.Trim();
                    if (line.Length == 0 || line.StartsWith("#")) continue;
                    int eq = line.IndexOf('=');
                    if (eq <= 0) continue;
                    string key = line.Substring(0, eq).Trim();
                    string val = line.Substring(eq + 1).Trim();

                    bool b;
                    int i;
                    switch (key)
                    {
                        case "VoiceEnabled":
                            if (bool.TryParse(val, out b)) s.VoiceEnabled = b;
                            break;
                        case "VoiceName":
                            s.VoiceName = val;
                            break;
                        case "VoiceRate":
                            if (int.TryParse(val, out i)) s.VoiceRate = i;
                            break;
                        case "AvatarEnabled":
                            if (bool.TryParse(val, out b)) s.AvatarEnabled = b;
                            break;
                        case "VoiceEngine":
                            s.VoiceEngine = val;
                            break;
                    }
                }
            }
            catch { }
            return s;
        }

        public void Save()
        {
            try
            {
                string dir = Path.GetDirectoryName(FilePath);
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);

                var lines = new List<string>
                {
                    "# FocusSense settings",
                    "VoiceEnabled=" + VoiceEnabled,
                    "VoiceName=" + (VoiceName ?? ""),
                    "VoiceRate=" + VoiceRate,
                    "AvatarEnabled=" + AvatarEnabled,
                    "VoiceEngine=" + (VoiceEngine ?? "")
                };
                File.WriteAllLines(FilePath, lines.ToArray());
            }
            catch { }
        }

        public static AppSettings Defaults()
        {
            return new AppSettings
            {
                VoiceEnabled = true,
                VoiceName = "",
                VoiceRate = 1,
                AvatarEnabled = false,
                VoiceEngine = "SystemSpeech"
            };
        }
    }
}
