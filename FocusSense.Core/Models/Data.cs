using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FocusSense.Core.Models
{
    public class ContextData
    {
        public string ProcessName { get; set; }
        public string WindowTitle { get; set; }
        public string ControlType { get; set; }
        public string ControlName { get; set; }
        public string FullText { get; set; }
        public string CaretLine { get; set; }
        public int LineNumber { get; set; }
        public System.DateTime Time { get; set; }
        public double DwellSeconds { get; set; }

        /// <summary>界面、日志与提示词统一使用的展示文本。</summary>
        public string DisplayLine { get; set; }
    }

}

