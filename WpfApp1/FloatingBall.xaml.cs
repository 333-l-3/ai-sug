using System.Windows;
using System.Windows.Input;

namespace WpfApp1
{
    public partial class FloatingBall : Window
    {
        private bool _dragging;
        private Point _offset;

        public FloatingBall()
        {
            InitializeComponent();
            AppBus.StateChanged += s => StateText.Text = s;
            AppBus.ModeChanged += m => ModeText.Text = m;
            AppBus.SuggestionReady += ShowSuggestion;
        }

        private void ShowSuggestion(string msg)
        {
            if (string.IsNullOrEmpty(msg)) return;

            int p = msg.IndexOf(']');
            SuggestionText.Text = p >= 0 && p + 1 < msg.Length
                ? msg.Substring(p + 1).Trim() : msg;
            SuggestionPopup.IsOpen = true;
        }

        private void Ball_Down(object sender, MouseButtonEventArgs e)
        {
            _offset = e.GetPosition(this);
            _dragging = false;
            Ball.CaptureMouse();
        }

        private void Ball_Move(object sender, MouseEventArgs e)
        {
            if (e.LeftButton != MouseButtonState.Pressed) return;
            Point p = e.GetPosition(this);
            if (System.Math.Abs(p.X - _offset.X) + System.Math.Abs(p.Y - _offset.Y) > 3)
                _dragging = true;
            if (_dragging) { Left += p.X - _offset.X; Top += p.Y - _offset.Y; }
        }

        private void Ball_Up(object sender, MouseButtonEventArgs e)
        {
            Ball.ReleaseMouseCapture();
            if (!_dragging) AppBus.RaiseRequestAi();
        }

        private void MenuAi_Click(object sender, RoutedEventArgs e) { AppBus.RaiseRequestAi(); }
        private void MenuDetail_Click(object sender, RoutedEventArgs e) { ((App)Application.Current).ShowMain(); }
        private void MenuSettings_Click(object sender, RoutedEventArgs e) { ((App)Application.Current).ShowSettings(); }
        private void MenuExit_Click(object sender, RoutedEventArgs e) { Application.Current.Shutdown(); }
    }
}
