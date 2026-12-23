using System;
using System.Globalization;
using System.IO;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

using benzconfig;

namespace benzconfig.View
{
    public partial class MainWindow : Window
    {
        private const string SettingsFile = "settings.json";
        private SeasonSettings _summer = new();
        private SeasonSettings _winter = new();
        private CancellationTokenSource? _typingCtsSummer;
        private CancellationTokenSource? _typingCtsWinter;
        private enum ActiveSection
        {
            Summer, Winter
        }
        private ActiveSection _lastActiveSection = ActiveSection.Summer;

        public MainWindow()
        {
            InitializeComponent();
            LoadSettings();
        }

        private async Task CalculateSeasonAsync(
            TextBox input,
            TextBox output,
            SeasonSettings season,
            CancellationTokenSource? cts,
            Action<CancellationTokenSource> setCts)
        {
            if (!TryGetDistance(input, output, out double distance))
                return;

            double roadCity = Math.Round(season.PropCity * distance, 2);
            double roadHighway = Math.Round(season.PropHighway * distance, 2);

            double resultCity = Math.Round(roadCity / 100 * season.RateCity, 2);
            double resultHighway = Math.Round(roadHighway / 100 * season.RateHighway, 2);

            double total = Math.Round(resultCity + resultHighway, 2);

            string resultText =
                $"Общий расход: {total} л\n\n" +
                $"Детализация\n" +
                $"Пробег по городу: {roadCity} км\n" +
                $"Пробег по трассе: {roadHighway} км\n\n" +
                $"Нормы расхода\n" +
                $"Город: {season.RateCity:F2} л на 100 км\n" +
                $"Трасса: {season.RateHighway:F2} л на 100 км\n\n" +
                $"Пропорции\n" +
                $"Городской режим: {season.PropCity * 100:F0}%\n" +
                $"Трассовый режим: {season.PropHighway * 100:F0}%";

            cts?.Cancel();
            var newCts = new CancellationTokenSource();
            setCts(newCts);

            await TypeTextAsync(output, resultText, 1, newCts.Token);
        }

        private async void BtnSummer_Click(object? sender, RoutedEventArgs? e) =>
            await CalculateSeasonAsync(InputSummer, OutSummer, _summer, _typingCtsSummer, cts => _typingCtsSummer = cts);

        private async void BtnWinter_Click(object? sender, RoutedEventArgs? e) =>
            await CalculateSeasonAsync(InputWinter, OutWinter, _winter, _typingCtsWinter, cts => _typingCtsWinter = cts);

        private void AboutButton_Click(object sender, RoutedEventArgs e)
        {
            var aboutWindow = new AboutWindow { Owner = this };
            aboutWindow.ShowDialog();
        }

        private void SettingButton_Click(object sender, RoutedEventArgs e)
        {
            var win = new Settings(_summer, _winter) { Owner = this };

            if (win.ShowDialog() == true)
            {
                _summer = win.Summer;
                _winter = win.Winter;

                RecalculateSummer();
                RecalculateWinter();
            }
        }

        private void RecalculateSummer()
        {
            BtnSummer_Click(this, new RoutedEventArgs());
        }

        private void RecalculateWinter()
        {
            BtnWinter_Click(this, new RoutedEventArgs());
        }

        private void NumberOnly(object sender, TextCompositionEventArgs e)
        {
            e.Handled = !Regex.IsMatch(e.Text, @"^[\d.,]+$");
        }

        private void Window_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ButtonState == MouseButtonState.Pressed)
                this.DragMove();
        }

        private void BtnMinimize_Click(object sender, RoutedEventArgs e)
        {
            this.WindowState = WindowState.Minimized;
        }

        private void Summer_GotFocus(object sender, RoutedEventArgs e)
        {
            _lastActiveSection = ActiveSection.Summer;
        }

        private void Winter_GotFocus(object sender, RoutedEventArgs e)
        {
            _lastActiveSection = ActiveSection.Winter;
        }

        private void Window_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key != Key.Enter)
                return;

            switch (_lastActiveSection)
            {
                case ActiveSection.Summer:
                    BtnSummer_Click(BtnSummer, new RoutedEventArgs());
                    break;

                case ActiveSection.Winter:
                    BtnWinter_Click(BtnWinter, new RoutedEventArgs());
                    break;
            }

            e.Handled = true;
        }

        private void BtnClose_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }

        private async Task TypeTextAsync(TextBox textBox, string text, int delayMs, CancellationToken token)
        {
            textBox.Clear();

            try
            {
                foreach (char c in text)
                {
                    token.ThrowIfCancellationRequested();
                    textBox.AppendText(c.ToString());
                    textBox.ScrollToEnd();
                    await Task.Delay(delayMs, token);
                }
            }
            catch (OperationCanceledException)
            {
            }
        }

        private bool TryGetDistance(TextBox input, TextBox output, out double distance)
        {
            distance = 0;

            string text = input.Text.Trim();

            if (string.IsNullOrWhiteSpace(text))
            {
                output.Text = "Введите корректные данные";
                input.Focus();
                return false;
            }

            if (!double.TryParse(
                text.Replace(',', '.'),
                NumberStyles.Float,
                CultureInfo.InvariantCulture,
                out distance))
            {
                output.Text = "Некорректные данные\nВведите корректные данные";
                input.Focus();
                return false;
            }

            if (distance <= 0)
            {
                output.Text = "Данные должены быть больше нуля";
                input.Focus();
                return false;
            }

            return true;
        }

        private void LoadSettings()
        {
            if (!File.Exists(SettingsFile))
            {
                _summer = new SeasonSettings { PropCity = 0.3, PropHighway = 0.7, RateCity = 11.5, RateHighway = 8.5 };
                _winter = new SeasonSettings { PropCity = 0.3, PropHighway = 0.7, RateCity = 13.8, RateHighway = 10.2 };
                return;
            }

            try
            {
                var json = File.ReadAllText(SettingsFile);
                var settings = JsonSerializer.Deserialize<AppSettings>(json);

                if (settings != null)
                {
                    _summer = settings.Summer;
                    _winter = settings.Winter;
                }
            }
            catch
            {
                MessageBox.Show("Ошибка загрузки настроек", "Ошибка");
            }
        }

        private void SaveSettings()
        {
            var settings = new AppSettings
            {
                Summer = _summer,
                Winter = _winter
            };

            File.WriteAllText(SettingsFile,
                JsonSerializer.Serialize(settings, new JsonSerializerOptions { WriteIndented = true }));
        }

        protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
        {
            SaveSettings();
            base.OnClosing(e);
        }

    }
}