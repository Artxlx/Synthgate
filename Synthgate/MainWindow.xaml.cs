using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace Synthgate
{
    public partial class MainWindow : Window
    {
        private bool _leftExpanded   = true;
        private bool _rightExpanded  = true;
        private bool _bottomExpanded = true;

        private CanvasController _controller;

        public MainWindow()
        {
            InitializeComponent();
            _controller = new CanvasController(MainCanvas);
            InitCanvasEvents();
            SwitchBottomPane(0);
            AddLogEntry("Synthgate palaists", LogLevel.Ok);
        }

        // Canvas
        private void InitCanvasEvents()
        {
            MainCanvas.MouseMove += (s, e) =>
            {
                var pos = e.GetPosition(MainCanvas);
                string t = $"X: {(int)pos.X}  ·  Y: {(int)pos.Y}";
                if (TbCoords       != null) TbCoords.Text       = t;
                if (TbStatusCoords != null) TbStatusCoords.Text = t;
            };
        }

        private double _zoom = 1.0;

        private void Canvas_MouseWheel(object sender, MouseWheelEventArgs e)
        {
            _zoom = Math.Max(0.25, Math.Min(4.0, _zoom + (e.Delta > 0 ? 0.1 : -0.1)));
            CanvasScale.ScaleX = _zoom;
            CanvasScale.ScaleY = _zoom;
            if (TbZoom != null) TbZoom.Text = $"Zoom: {(int)(_zoom * 100)}%";
            e.Handled = true;
        }

        // Drag & drop
        private void GateChip_Click(object sender, MouseButtonEventArgs e)
        {
            var tag = (sender as Border)?.Tag?.ToString();
            if (tag == null) return;
            DragDrop.DoDragDrop((Border)sender, tag, DragDropEffects.Copy);
        }

        private void Canvas_Drop(object sender, DragEventArgs e)
        {
            string? tag = e.Data.GetData(typeof(string)) as string;
            if (tag == null) return;
            var pos = e.GetPosition(MainCanvas);
            _controller.PlaceGate(tag, pos.X, pos.Y);
            AddLogEntry($"{tag.ToUpper()} pievienots", LogLevel.Ok);
        }

        // Klaviatūra
        private void MainWindow_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Delete)
            {
                _controller.DeleteSelected();
                AddLogEntry("Elements dzēsts", LogLevel.Warning);
            }
            if (e.Key == Key.Escape)
                _controller.CancelWire();
        }

        // Rīkjosla
        private void NewFile_Click(object sender, RoutedEventArgs e)
        {
            var r = MessageBox.Show("Notīrīt Canvas?",
                "Jauna shēma", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (r != MessageBoxResult.Yes) return;
            _controller.ClearAll();
            AddLogEntry("Canvas notīrīts", LogLevel.Warning);
            ShowCanvasNotification("🗑 Canvas notīrīts");
        }

        private void Undo_Click(object sender, RoutedEventArgs e)
            => AddLogEntry("Undo nav implementēts", LogLevel.Warning);
        private void Redo_Click(object sender, RoutedEventArgs e)
            => AddLogEntry("Redo nav implementēts", LogLevel.Warning);

        // Poga "Dzēst elementu" labajā panelī
        private void DeleteElement_Click(object sender, RoutedEventArgs e)
        {
            _controller.DeleteSelected();
            AddLogEntry("Elements dzēsts", LogLevel.Warning);
        }

        // Patiesuma tabula
        private void ShowTruthTable_Click(object sender, RoutedEventArgs e)
        {
            var data = _controller.GenerateTruthTable();

            if (data == null || data.Inputs.Count == 0)
            {
                MessageBox.Show(
                    "Pievienojiet vismaz vienu Ievade un Izvade uz Canvas\n" +
                    "un savienojiet tos ar vadiem.",
                    "Patiesuma tabula",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
                return;
            }

            // Atver atsevišķu logu: var atstāt atvērtu un turpināt darbu
            var win = new TruthTableWindow(data, this);
            win.Show();
            AddLogEntry($"Patiesuma tabula: {data.Rows.Count} rindas", LogLevel.Ok);
        }

        // Formulas dialogs
        private void OpenFormulaDialog_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new FormulaDialog { Owner = this };
            if (dialog.ShowDialog() == true && !string.IsNullOrWhiteSpace(dialog.Formula))
            {
                string formula = dialog.Formula;
                _controller.PlaceGatesFromFormula(formula);
                AddLogEntry($"Shēma ģenerēta: {formula}", LogLevel.Ok);
                ShowCanvasNotification($"⚡ {formula}");
            }
        }

        // Paneļu pārslēgšana
        private void ToggleLeftPanel_Click(object sender, RoutedEventArgs e)
        {
            _leftExpanded = !_leftExpanded;
            var anim = new GridLengthAnimation
            {
                From     = LeftPanelCol.Width,
                To       = _leftExpanded ? new GridLength(150) : new GridLength(0),
                Duration = TimeSpan.FromMilliseconds(200)
            };
            LeftPanelCol.BeginAnimation(ColumnDefinition.WidthProperty, anim);
            BtnToggleLeft.Content = _leftExpanded ? "◀" : "▶";
        }

        private void ToggleRightPanel_Click(object sender, RoutedEventArgs e)
        {
            _rightExpanded = !_rightExpanded;
            var anim = new GridLengthAnimation
            {
                From     = RightPanelCol.Width,
                To       = _rightExpanded ? new GridLength(200) : new GridLength(0),
                Duration = TimeSpan.FromMilliseconds(200)
            };
            RightPanelCol.BeginAnimation(ColumnDefinition.WidthProperty, anim);
            BtnToggleRight.Content = _rightExpanded ? "▶" : "◀";
        }

        private void ToggleBottomZone_Click(object sender, RoutedEventArgs e)
        {
            _bottomExpanded = !_bottomExpanded;
            var row = (BottomZone.Child as Grid)?.RowDefinitions[1];
            if (row != null)
                row.Height = _bottomExpanded ? new GridLength(180) : new GridLength(0);
            BtnToggleBottom.Content = _bottomExpanded ? "▼" : "▲";
        }

        private void BottomTab_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (BottomTabControl == null) return;
            SwitchBottomPane(BottomTabControl.SelectedIndex);
        }

        private void SwitchBottomPane(int index)
        {
            if (PaneTruth       != null) PaneTruth.Visibility      = index == 0 ? Visibility.Visible : Visibility.Collapsed;
            if (PaneConversion  != null) PaneConversion.Visibility  = index == 1 ? Visibility.Visible : Visibility.Collapsed;
            if (LogScrollViewer != null) LogScrollViewer.Visibility = index == 2 ? Visibility.Visible : Visibility.Collapsed;
        }

        // Skaitīšanas sistēmu konvertācija
        private bool _convSyncing = false;

        private void ConvBin_TextChanged(object sender, TextChangedEventArgs e)
            => SyncConversion(ConvBin, NumberBase.Binary);

        private void ConvOct_TextChanged(object sender, TextChangedEventArgs e)
            => SyncConversion(ConvOct, NumberBase.Octal);

        private void ConvHex_TextChanged(object sender, TextChangedEventArgs e)
            => SyncConversion(ConvHex, NumberBase.Hexadecimal);

        // Viena metode visiem laukiem: aprēķins notiek NumberConverter, šeit tikai UI
        private void SyncConversion(TextBox source, NumberBase fromBase)
        {
            if (ConvBin == null || ConvOct == null || ConvHex == null || ConvDec == null) return;
            if (_convSyncing) return;
            _convSyncing = true;
            try
            {
                if (NumberConverter.TryConvert(source.Text, fromBase, out var r))
                {
                    if (source != ConvBin) ConvBin.Text = r.Binary;
                    if (source != ConvOct) ConvOct.Text = r.Octal;
                    if (source != ConvHex) ConvHex.Text = r.Hex;
                    ConvDec.Text = r.Decimal;
                    source.Foreground = Application.Current.Resources["AccentBrush"] as SolidColorBrush;
                }
                else
                {
                    source.Foreground = Application.Current.Resources["RedBrush"] as SolidColorBrush;
                }
            }
            finally { _convSyncing = false; }
        }

        // Žurnāls
        public enum LogLevel { Info, Ok, Warning, Error }

        public void AddLogEntry(string message, LogLevel level = LogLevel.Ok)
        {
            if (LogPanel == null) return;
            var g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(65) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.Margin = new Thickness(0, 1, 0, 1);

            var time = new TextBlock
            {
                Text       = DateTime.Now.ToString("HH:mm:ss"),
                FontSize   = 9,
                Foreground = Application.Current.Resources["Text3Brush"] as SolidColorBrush,
                FontFamily = Application.Current.Resources["MonoFont"] as FontFamily
            };
            Grid.SetColumn(time, 0);

            SolidColorBrush brush = level switch
            {
                LogLevel.Ok      => Application.Current.Resources["GreenBrush"]   as SolidColorBrush ?? Brushes.LimeGreen,
                LogLevel.Warning => Application.Current.Resources["AmberBrush"]   as SolidColorBrush ?? Brushes.Orange,
                LogLevel.Error   => Application.Current.Resources["RedBrush"]     as SolidColorBrush ?? Brushes.Red,
                _                => Application.Current.Resources["Accent2Brush"] as SolidColorBrush ?? Brushes.Cyan,
            };
            var msg = new TextBlock
            {
                Text         = message,
                FontSize     = 9,
                Foreground   = brush,
                FontFamily   = Application.Current.Resources["MonoFont"] as FontFamily,
                TextWrapping = TextWrapping.Wrap
            };
            Grid.SetColumn(msg, 1);
            g.Children.Add(time);
            g.Children.Add(msg);
            LogPanel.Children.Add(g);
            LogScrollViewer?.ScrollToBottom();
        }

        // Paziņojums uz canvas
        private void ShowCanvasNotification(string text)
        {
            var tb = new TextBlock
            {
                Text       = text,
                FontSize   = 11,
                Foreground = Application.Current.Resources["GreenBrush"] as SolidColorBrush,
                FontFamily = Application.Current.Resources["MonoFont"] as FontFamily,
                Background = new SolidColorBrush(Color.FromArgb(200, 10, 13, 24)),
                Padding    = new Thickness(10, 5, 10, 5)
            };
            Canvas.SetLeft(tb, 20); Canvas.SetTop(tb, 20);
            MainCanvas.Children.Add(tb);
            var t = new System.Windows.Threading.DispatcherTimer
                { Interval = TimeSpan.FromSeconds(3) };
            t.Tick += (s, e) => { MainCanvas.Children.Remove(tb); t.Stop(); };
            t.Start();
        }
    }

    public class GridLengthAnimation : AnimationTimeline
    {
        public GridLength From { get; set; }
        public GridLength To   { get; set; }
        public override Type TargetPropertyType => typeof(GridLength);
        protected override Freezable CreateInstanceCore() => new GridLengthAnimation();
        public override object GetCurrentValue(object defaultOriginValue,
                                               object defaultDestinationValue,
                                               AnimationClock animationClock)
        {
            double p = animationClock.CurrentProgress ?? 0;
            return new GridLength(From.Value + (To.Value - From.Value) * p);
        }
    }
}
