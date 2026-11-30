using System.Windows;
using System.Windows.Input;

namespace benzconfig
{
    public partial class AlertWindow : Window
    {
        public AlertWindow(string message, string title = "Внимание")
        {
            InitializeComponent();
            MessageText.Text = message;
            TitleText.Text = title;
        }

        private void Window_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ButtonState == MouseButtonState.Pressed)
                DragMove();
        }

        private void BtnClose_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}
