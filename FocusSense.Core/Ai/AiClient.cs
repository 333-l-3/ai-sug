using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.IO;
using System.Net;
using System.Text.RegularExpressions;

namespace FocusSense.Core.Ai
{
    public class AiConfig
    {
        public string BaseUrl = "https://api.siliconflow.cn/v1";
        public string ApiKey = "sk-bqyebapszugscqroosckqzhmcowiyezovehbqhlvsszdgicz";
        public string Model = "Qwen/Qwen3-8B";
        public int TimeoutSeconds = 20;
    }

    public class AiClient
    {
        private readonly AiConfig _cfg;

        public AiClient(AiConfig cfg) { _cfg = cfg; }

        /// <summary>发一次对话，返回模型输出的一句话；失败抛异常，由调用方降级。</summary>
        public string Chat(string systemPrompt, string userPrompt, double temperature)
        {
            string temp = temperature.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture);
            string body = "{"
                + "\"model\":\"" + Esc(_cfg.Model) + "\","
                + "\"messages\":["
                + "{\"role\":\"system\",\"content\":\"" + Esc(systemPrompt) + "\"},"
                + "{\"role\":\"user\",\"content\":\"" + Esc(userPrompt) + "\"}"
                + "],"
                + "\"temperature\":" + temp + ","
                + "\"max_tokens\":200,"
                + "\"enable_thinking\":false,"
                + "\"stream\":false"
                + "}";

            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;

            var req = (HttpWebRequest)WebRequest.Create(_cfg.BaseUrl.TrimEnd('/') + "/chat/completions");
            req.Method = "POST";
            req.ContentType = "application/json";
            req.Headers["Authorization"] = "Bearer " + _cfg.ApiKey;
            req.Timeout = _cfg.TimeoutSeconds * 1000;
            req.ReadWriteTimeout = _cfg.TimeoutSeconds * 1000;

            byte[] data = Encoding.UTF8.GetBytes(body);
            req.ContentLength = data.Length;
            using (var s = req.GetRequestStream()) s.Write(data, 0, data.Length);

            try
            {
                using (var resp = (HttpWebResponse)req.GetResponse())
                using (var sr = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
                    return ParseContent(sr.ReadToEnd());
            }
            catch (WebException ex)
            {
                if (ex.Response != null)
                {
                    using (var sr = new StreamReader(ex.Response.GetResponseStream(), Encoding.UTF8))
                        throw new Exception("HTTP " + ((HttpWebResponse)ex.Response).StatusCode
                            + " : " + sr.ReadToEnd());
                }
                throw;
            }
        }

        private static string ParseContent(string json)
        {
            Match m = Regex.Match(json, "\"content\"\\s*:\\s*\"((?:[^\"\\\\]|\\\\.)*)\"");
            if (!m.Success) return null;
            return Unescape(m.Groups[1].Value);
        }

        private static string Esc(string s)
        {
            if (s == null) return "";
            return s.Replace("\\", "\\\\").Replace("\"", "\\\"")
                    .Replace("\r", "\\r").Replace("\n", "\\n").Replace("\t", "\\t");
        }

        private static string Unescape(string s)
        {
            if (string.IsNullOrEmpty(s)) return s;

            StringBuilder sb = new StringBuilder(s.Length);
            for (int i = 0; i < s.Length; i++)
            {
                if (s[i] == '\\' && i + 1 < s.Length)
                {
                    char c = s[i + 1];
                    if (c == 'n') { sb.Append('\n'); i++; }
                    else if (c == 'r') { sb.Append('\r'); i++; }
                    else if (c == 't') { sb.Append('\t'); i++; }
                    else if (c == '"') { sb.Append('"'); i++; }
                    else if (c == '\\') { sb.Append('\\'); i++; }
                    else sb.Append(s[i]);
                }
                else sb.Append(s[i]);
            }
            return sb.ToString();
        }

    }
}

