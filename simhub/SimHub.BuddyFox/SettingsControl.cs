using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

namespace Misfit.BuddyFox
{
    public class SettingsControl : UserControl
    {
        private readonly BuddyFoxPlugin _plugin;
        private readonly DispatcherTimer _refreshTimer;

        private Label _lblDeviceStatus;
        private Label _lblLightStatus;
        private TextBox _txtUdpPort;
        private TextBox _txtGameLightOn;
        private TextBox _txtGameLightOff;

        public SettingsControl(BuddyFoxPlugin plugin)
        {
            _plugin = plugin;
            Content = BuildUi();
            LoadFromSettings();

            _refreshTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
            _refreshTimer.Tick += (_, _) => RefreshStatus();
            _refreshTimer.Start();
        }

        private UIElement BuildUi()
        {
            var scroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            var outer = new StackPanel { Margin = new Thickness(12) };
            scroll.Content = outer;

            outer.Children.Add(MakeSection("STATUS", BuildStatusPanel()));
            outer.Children.Add(MakeSection("UDP SETTINGS", BuildUdpPanel(), "   Changes require a Lua update and DCS restart"));

            var applyBtn = new Button
            {
                Content = "Apply and Restart",
                Margin = new Thickness(0, 10, 0, 0),
                Padding = new Thickness(12, 6, 12, 6),
                HorizontalAlignment = HorizontalAlignment.Left
            };
            applyBtn.Click += Apply_Click;
            outer.Children.Add(applyBtn);

            return scroll;
        }

        private static UIElement MakeSection(string title, UIElement content, string subtitle = null)
        {
            var border = new Border
            {
                BorderBrush = new SolidColorBrush(Color.FromRgb(80, 80, 80)),
                BorderThickness = new Thickness(0, 0, 0, 1),
                Margin = new Thickness(0, 0, 0, 10),
                Padding = new Thickness(0, 0, 0, 8)
            };

            var titlePanel = new StackPanel
            {
                Orientation = Orientation.Horizontal
            };
            titlePanel.Children.Add(new TextBlock
            {
                Text = title,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(Color.FromRgb(180, 180, 180)),
                Margin = new Thickness(0, 0, 0, 6)
            });

            if (subtitle != null && !string.IsNullOrWhiteSpace(subtitle))
            {
                titlePanel.Children.Add(new TextBlock
                {
                    Text = subtitle,
                    Foreground = new SolidColorBrush(Colors.Red),
                    Margin = new Thickness(0, 0, 0, 6)
                });
            }

            var panel = new StackPanel();
            panel.Children.Add(titlePanel);
            panel.Children.Add(content);
            border.Child = panel;
            return border;
        }

        private static UIElement MakeRow(string label, UIElement control)
        {
            var grid = new Grid { Margin = new Thickness(0, 3, 0, 3) };
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(200) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            var lbl = new Label
            {
                Content = label,
                VerticalAlignment = VerticalAlignment.Center,
                Padding = new Thickness(0)
            };
            Grid.SetColumn(lbl, 0);
            Grid.SetColumn(control, 1);
            grid.Children.Add(lbl);
            grid.Children.Add(control);
            return grid;
        }

        private UIElement BuildStatusPanel()
        {
            _lblDeviceStatus = new Label { Content = "—", VerticalAlignment = VerticalAlignment.Center, Padding = new Thickness(0) };
            _lblLightStatus = new Label { Content = "—", VerticalAlignment = VerticalAlignment.Center, Padding = new Thickness(0) };

            var panel = new StackPanel();
            panel.Children.Add(MakeRow("HID device:", _lblDeviceStatus));
            panel.Children.Add(MakeRow("Warning light:", _lblLightStatus));

            var refreshBtn = new Button
            {
                Content = "Refresh",
                Margin = new Thickness(0, 6, 0, 0),
                Padding = new Thickness(8, 4, 8, 4),
                HorizontalAlignment = HorizontalAlignment.Left
            };
            refreshBtn.Click += (_, _) => RefreshStatus();
            panel.Children.Add(refreshBtn);
            return panel;
        }

        private UIElement BuildUdpPanel()
        {
            _txtUdpPort = new TextBox();
            _txtGameLightOn = new TextBox();
            _txtGameLightOff = new TextBox();

            var panel = new StackPanel();
            panel.Children.Add(MakeRow("UDP Port:", _txtUdpPort));
            panel.Children.Add(MakeRow("Light On trigger:", _txtGameLightOn));
            panel.Children.Add(MakeRow("Light Off trigger:", _txtGameLightOff));
            return panel;
        }

        private void LoadFromSettings()
        {
            var s = _plugin.Settings;
            _txtUdpPort.Text = s.UdpPort;
            _txtGameLightOn.Text = s.GameLightOn;
            _txtGameLightOff.Text = s.GameLightOff;
            RefreshStatus();
        }

        private void RefreshStatus()
        {
            _lblDeviceStatus.Content = _plugin.Bridge.IsDeviceConnected ? "Connected" : "Not found";
            _lblLightStatus.Content = _plugin.Bridge.WarningLightOn ? "ON" : "Off";
        }

        private void Apply_Click(object sender, RoutedEventArgs e)
        {
            var s = _plugin.Settings;
            s.UdpPort = _txtUdpPort.Text.Trim();
            s.GameLightOn = _txtGameLightOn.Text.Trim();
            s.GameLightOff = _txtGameLightOff.Text.Trim();
            _plugin.RestartBridge();
            RefreshStatus();
        }
    }
}
