using System;
using System.Text.RegularExpressions;

namespace Synthgate
{
    public enum NumberBase
    {
        Binary = 2,
        Octal = 8,
        Decimal = 10,
        Hexadecimal = 16
    }

    public readonly record struct ConversionResult(string Binary, string Octal, string Decimal, string Hex);

    // Skaitīšanas sistēmu konvertācija bez UI atkarībām (var testēt atsevišķi)
    public static class NumberConverter
    {
        public static bool IsValid(string input, NumberBase fromBase)
        {
            if (string.IsNullOrWhiteSpace(input)) return false;

            string pattern = fromBase switch
            {
                NumberBase.Binary      => "^[01]+$",
                NumberBase.Octal       => "^[0-7]+$",
                NumberBase.Decimal     => "^[0-9]+$",
                NumberBase.Hexadecimal => "^[0-9a-fA-F]+$",
                _ => throw new ArgumentOutOfRangeException(nameof(fromBase))
            };
            return Regex.IsMatch(input.Trim(), pattern);
        }

        public static bool TryConvert(string input, NumberBase fromBase, out ConversionResult result)
        {
            result = default;
            if (!IsValid(input, fromBase)) return false;

            long value;
            try
            {
                value = Convert.ToInt64(input.Trim(), (int)fromBase);
            }
            catch (OverflowException)
            {
                return false;
            }

            // 64 bitu skaitlis ar augstāko bitu 1 tiek nolasīts kā negatīvs
            if (value < 0) return false;

            result = new ConversionResult(
                Convert.ToString(value, 2),
                Convert.ToString(value, 8),
                value.ToString(),
                Convert.ToString(value, 16).ToUpperInvariant());
            return true;
        }
    }
}
