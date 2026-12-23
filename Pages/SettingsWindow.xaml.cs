using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace benzconfig
{
    public partial class Settings : Window
    {
        public SeasonSettings Summer { get; private set; }
        public SeasonSettings Winter { get; private set; }

        private bool _lockSync;

        public Settings(SeasonSettings summer, SeasonSettings winter)
        {
            InitializeComponent();

            Summer = summer;
            Winter = winter;

            PropCitySummer.Text = (summer.PropCity * 100).ToString("F0");
            PropHighwaySummer.Text = (summer.PropHighway * 100).ToString("F0");
            RatesCitySummer.Text = summer.RateCity.ToString(CultureInfo.InvariantCulture);
            RatesHighwaySummer.Text = summer.RateHighway.ToString(CultureInfo.InvariantCulture);

            PropCityWinter.Text = (winter.PropCity * 100).ToString("F0");
            PropHighwayWinter.Text = (winter.PropHighway * 100).ToString("F0");
            RatesCityWinter.Text = winter.RateCity.ToString(CultureInfo.InvariantCulture);
            RatesHighwayWinter.Text = winter.RateHighway.ToString(CultureInfo.InvariantCulture);

            HookSync();
        }

        private void HookSync()
        {
            PropCitySummer.TextChanged += (s, e) => Sync(PropCitySummer, PropHighwaySummer);
            PropHighwaySummer.TextChanged += (s, e) => Sync(PropHighwaySummer, PropCitySummer);

            PropCityWinter.TextChanged += (s, e) => Sync(PropCityWinter, PropHighwayWinter);
            PropHighwayWinter.TextChanged += (s, e) => Sync(PropHighwayWinter, PropCityWinter);
        }

        private void Sync(TextBox source, TextBox target)
        {
            if (_lockSync) return;

            if (!TryParsePercent(source.Text, out double v))
                return;

            _lockSync = true;

            if (v > 100)
            {
                v = 100;
                source.Text = "100";
                source.CaretIndex = source.Text.Length;
            }
            else if (v < 0)
            {
                v = 0;
                source.Text = "0";
                source.CaretIndex = source.Text.Length;
            }

            target.Text = (100 - v).ToString("F0", CultureInfo.InvariantCulture);
            _lockSync = false;
        }

        private double P(TextBox t) => D(t) / 100.0;

        private double D(TextBox t)
        {
            double.TryParse(t.Text.Replace(',', '.'), NumberStyles.Any,
                CultureInfo.InvariantCulture, out double v);
            return v;
        }

        private void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            Summer = new SeasonSettings
            {
                PropCity = P(PropCitySummer),
                PropHighway = P(PropHighwaySummer),
                RateCity = D(RatesCitySummer),
                RateHighway = D(RatesHighwaySummer)
            };

            Winter = new SeasonSettings
            {
                PropCity = P(PropCityWinter),
                PropHighway = P(PropHighwayWinter),
                RateCity = D(RatesCityWinter),
                RateHighway = D(RatesHighwayWinter)
            };

            DialogResult = true;
            Close();
        }

        private void BtnClose_Click(object sender, RoutedEventArgs e) => Close();

        private void Window_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ButtonState == MouseButtonState.Pressed)
                DragMove();
        }

        private bool TryParsePercent(string text, out double value)
        {
            return double.TryParse(
                text.Replace(',', '.'),
                NumberStyles.Any,
                CultureInfo.InvariantCulture,
                out value);
        }

        private void NumberOnly(object sender, TextCompositionEventArgs e)
        {
            if (string.IsNullOrEmpty(e.Text)) return;

            char c = e.Text[0];
            TextBox tb = (TextBox)sender;

            if (char.IsDigit(c))
                return;

            if (c == '.' || c == ',')
            {
                e.Handled = tb.Text.Contains('.') || tb.Text.Contains(',');
                return;
            }

            e.Handled = true;
        }
    }
}
