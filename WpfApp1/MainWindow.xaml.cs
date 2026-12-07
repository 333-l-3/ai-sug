using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace WpfApp1
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
            Closing += MainWindow_Closing;
        }

        private void MainWindow_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            e.Cancel = true;
            Hide();
        }

        private void BtnAi_Click(object sender, RoutedEventArgs e)
        {
            ((App)Application.Current).TriggerAi();
        }

        public void AppendLog(string msg)
        {
            string line = "[" + DateTime.Now.ToString("HH:mm:ss") + "] " + msg;
            var box = FindName("OutputBox") as TextBox;
            if (box == null)
            {
                System.Diagnostics.Debug.WriteLine(line);
                return;
            }
            box.AppendText(line + Environment.NewLine);
            box.ScrollToEnd();
            RefreshDisplay();
        }

        private void RefreshDisplay()
        {
            var app = Application.Current as App;
            if (app == null || app.Monitor == null) return;

            var ctx = app.Monitor.LastContext;
            var rank = app.Monitor.LastRank;

            ModeText.Text = rank == null ? "待命" : rank.Mode.ToString();
            AppBus.RaiseMode(ModeText.Text);
            ContextMeta.Text = ctx == null ? "暂无上下文"
                : ctx.ProcessName + " · 第 " + ctx.LineNumber + " 行";
            CaretLineText.Text = ctx == null ? "" : (ctx.DisplayLine ?? ctx.CaretLine ?? "");

            if (rank == null || !rank.HasSignal)
            {
                WeightSummary.Text = "无明确信号 · AiLed 交由 AI 判断";
                EvidenceList.ItemsSource = null;
            }
            else
            {
                WeightSummary.Text = rank.Mode + " · " + rank.TopTag + " "
                    + rank.TopScore.ToString("0.00") + " · 分差 "
                    + rank.Gap.ToString("0.00") + " · " + rank.Ranked.Count + " 条证据";
                EvidenceList.ItemsSource = rank.Ranked
                    .Select(e => e.Score.ToString("0.00") + "  " + e.Tag + "  " + e.Source
                        + "  「" + (e.Snippet ?? "") + "」").ToList();
            }
        }
    }
}
