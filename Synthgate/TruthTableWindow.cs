using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Synthgate
{
    // Patiesuma tabula atsevišķā logā
    public class TruthTableWindow : Window
    {
        public TruthTableWindow(TruthTableData data, Window owner)
        {
            Owner               = owner;
            Title               = "Patiesuma tabula — Synthgate";
            Width               = 120 + data.Inputs.Count * 60 + data.Outputs.Count * 60;
            Height              = 80  + data.Rows.Count   * 26 + 50;
            MaxHeight           = 600;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            ResizeMode          = ResizeMode.CanResize;
            Background          = new SolidColorBrush(Color.FromRgb(0x0A, 0x0D, 0x18));
            FontFamily          = owner.FontFamily;

            var scroll = new ScrollViewer
            {
                HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
                VerticalScrollBarVisibility   = ScrollBarVisibility.Auto,
                Margin = new Thickness(12)
            };

            var stack = new StackPanel { Margin = new Thickness(0, 0, 0, 8) };

            // Virsraksts
            stack.Children.Add(new TextBlock
            {
                Text       = $"Shēma: {string.Join(", ", data.Inputs)} → {string.Join(", ", data.Outputs)}",
                FontSize   = 11,
                Foreground = new SolidColorBrush(Color.FromRgb(0x88, 0x88, 0xAA)),
                Margin     = new Thickness(0, 0, 0, 10)
            });

            // Tabula
            var grid = new Grid();
            int totalCols = data.Inputs.Count + data.Outputs.Count;
            for (int c = 0; c < totalCols; c++)
                grid.ColumnDefinitions.Add(new ColumnDefinition
                    { Width = new GridLength(55) });

            // Virsrakstu rinda
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            for (int c = 0; c < data.Inputs.Count; c++)
                AddCell(grid, data.Inputs[c], 0, c, header: true, isInput: true);
            for (int c = 0; c < data.Outputs.Count; c++)
                AddCell(grid, data.Outputs[c], 0, data.Inputs.Count + c,
                        header: true, isInput: false);

            // Datu rindas
            for (int r = 0; r < data.Rows.Count; r++)
            {
                grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                var row = data.Rows[r];
                bool odd = r % 2 == 0;

                for (int c = 0; c < row.InputVals.Count; c++)
                    AddCell(grid, row.InputVals[c] ? "1" : "0",
                            r + 1, c, header: false, isInput: true,
                            highlight: odd);

                for (int c = 0; c < row.OutputVals.Count; c++)
                    AddCell(grid, row.OutputVals[c] ? "1" : "0",
                            r + 1, data.Inputs.Count + c,
                            header: false, isInput: false,
                            isResult: true, val: row.OutputVals[c],
                            highlight: odd);
            }

            stack.Children.Add(grid);

            // Statistika apakšā
            int oneCount  = 0;
            int zeroCount = 0;
            foreach (var row in data.Rows)
                foreach (var v in row.OutputVals)
                    if (v) oneCount++; else zeroCount++;

            stack.Children.Add(new TextBlock
            {
                Text       = $"Kopā: {data.Rows.Count} kombinācijas  |  " +
                             $"Izeja=1: {oneCount}×  |  Izeja=0: {zeroCount}×",
                FontSize   = 9,
                Foreground = new SolidColorBrush(Color.FromRgb(0x66, 0x66, 0x88)),
                Margin     = new Thickness(0, 10, 0, 0)
            });

            scroll.Content = stack;
            Content        = scroll;
        }

        private void AddCell(Grid grid, string text, int row, int col,
                              bool header, bool isInput,
                              bool isResult = false, bool val = false,
                              bool highlight = false)
        {
            SolidColorBrush bg;
            if (header)
                bg = new SolidColorBrush(Color.FromRgb(0x1A, 0x1A, 0x35));
            else if (isResult && val)
                bg = new SolidColorBrush(Color.FromRgb(0x07, 0x22, 0x10));
            else
                bg = highlight
                    ? new SolidColorBrush(Color.FromRgb(0x12, 0x12, 0x25))
                    : new SolidColorBrush(Color.FromRgb(0x0A, 0x0D, 0x18));

            SolidColorBrush fg;
            if (header)
                fg = isInput
                    ? new SolidColorBrush(Color.FromRgb(0x22, 0x88, 0xFF))
                    : new SolidColorBrush(Color.FromRgb(0x22, 0xCC, 0x44));
            else if (isResult)
                fg = val
                    ? new SolidColorBrush(Color.FromRgb(0x00, 0xFF, 0x55))
                    : new SolidColorBrush(Color.FromRgb(0x55, 0x55, 0x55));
            else
                fg = new SolidColorBrush(Color.FromRgb(0xCC, 0xCC, 0xCC));

            var border = new Border
            {
                Background      = bg,
                BorderBrush     = new SolidColorBrush(Color.FromRgb(0x22, 0x22, 0x44)),
                BorderThickness = new Thickness(0.5),
                Padding         = new Thickness(6, 4, 6, 4),
                Child           = new TextBlock
                {
                    Text                = text,
                    Foreground          = fg,
                    FontSize            = header ? 10 : 12,
                    FontWeight          = header || (isResult && val)
                                          ? FontWeights.Bold : FontWeights.Normal,
                    HorizontalAlignment = HorizontalAlignment.Center
                }
            };

            Grid.SetRow(border, row);
            Grid.SetColumn(border, col);
            grid.Children.Add(border);
        }
    }
}
