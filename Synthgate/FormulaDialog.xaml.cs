using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Synthgate
{
    // Dialogs Būla formulas ievadei. Pārbauda formulu un atgriež to caur Formula.
    public partial class FormulaDialog : Window
    {
        // Atslēgvārdi vienkāršai pārbaudei
        private static readonly string[] ValidOps =
            { "AND", "OR", "NOT", "NAND", "NOR", "XOR", "XNOR" };

        // Pārbaudīta formula, ir tikai ja ShowDialog() == true
        public string? Formula { get; private set; }

        public FormulaDialog()
        {
            InitializeComponent();
            FormulaInput.Focus();
        }

        // Loga vilkšana aiz virsraksta
        private void TitleBar_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Pressed)
                DragMove();
        }

        // Ātrie piemēri
        private void Example_Click(object sender, MouseButtonEventArgs e)
        {
            if (sender is Border b && b.Child is TextBlock tb)
            {
                FormulaInput.Text = tb.Text;
                FormulaInput.Focus();
                FormulaInput.CaretIndex = FormulaInput.Text.Length;
                HideError();
            }
        }

        // Enter = OK
        private void FormulaInput_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
                TryGenerate();
            else if (e.Key == Key.Escape)
                Cancel_Click(sender, e);
        }

        private void Generate_Click(object sender, RoutedEventArgs e)
            => TryGenerate();

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }

        // Pārbaude
        private void TryGenerate()
        {
            string raw = FormulaInput.Text.Trim();

            // Tukša formula
            if (string.IsNullOrEmpty(raw))
            {
                ShowError("Lūdzu ievadīt izteiksmi.");
                return;
            }

            // Jābūt vismaz vienam operatoram
            bool hasOp = ValidOps.Any(op =>
                raw.IndexOf(op, StringComparison.OrdinalIgnoreCase) >= 0);

            if (!hasOp)
            {
                ShowError("Izteiksme jāsatur vismaz vienu operatoru: AND, OR, NOT, XOR, NAND, NOR, XNOR.");
                return;
            }

            // Iekavu pārbaude
            int depth = 0;
            foreach (char c in raw)
            {
                if (c == '(') depth++;
                else if (c == ')') depth--;
                if (depth < 0) { ShowError("Nesakrīt iekavu skaits."); return; }
            }
            if (depth != 0) { ShowError("Nesakrīt iekavu skaits."); return; }

            Formula      = raw;
            DialogResult = true;
            Close();
        }

        private void ShowError(string message)
        {
            TbError.Text       = "⚠  " + message;
            TbError.Visibility = Visibility.Visible;
        }

        private void HideError()
            => TbError.Visibility = Visibility.Collapsed;
    }
}
