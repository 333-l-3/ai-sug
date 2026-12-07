using System;

namespace FocusSense.Core.Ai
{
    /// <summary>扩展名到推荐软件的映射，避免模型瞎猜软件名。</summary>
    public static class FileHint
    {
        public static string AppHint(string path)
        {
            if (string.IsNullOrEmpty(path)) return "";
            string ext = System.IO.Path.GetExtension(path).ToLower();
            switch (ext)
            {
                case ".py": return "VS Code 或 PyCharm";
                case ".doc":
                case ".docx": return "Word 或 WPS";
                case ".xls":
                case ".xlsx": return "Excel 或 WPS";
                case ".ppt":
                case ".pptx": return "PowerPoint 或 WPS";
                case ".pdf": return "浏览器或 Adobe Reader";
                case ".txt": return "记事本或 VS Code";
                case ".zip":
                case ".rar":
                case ".7z": return "7-Zip 或 WinRAR";
                case ".md": return "VS Code 或 Typora";
                case ".java": return "IntelliJ IDEA 或 VS Code";
                case ".cs": return "Visual Studio 或 VS Code";
                default: return "系统默认程序";
            }
        }
    }
}
