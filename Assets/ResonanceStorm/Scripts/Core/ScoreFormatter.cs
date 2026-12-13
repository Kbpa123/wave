using System;
using System.Globalization;

namespace ResonanceStorm
{
    /// <summary>
    /// Formats standard and Endless-mode large scores cleanly:
    /// - Under 1,000,000: crisp integer formatting (e.g. "350,000" or "12,450")
    /// - >= 1,000,000: Balatro-style scientific notation (e.g. "1.42e6", "3.85e12")
    /// </summary>
    public static class ScoreFormatter
    {
        public static string Format(double value)
        {
            if (double.IsNaN(value) || double.IsInfinity(value)) return "MAX";
            double abs = Math.Abs(value);
            if (abs < 1000000.0)
            {
                long rounded = (long)Math.Round(value);
                return rounded.ToString("N0", CultureInfo.InvariantCulture);
            }

            int exp = (int)Math.Floor(Math.Log10(abs));
            double mantissa = value / Math.Pow(10.0, exp);
            return $"{mantissa.ToString("0.00", CultureInfo.InvariantCulture)}e{exp}";
        }

        public static string FormatCompact(double value)
        {
            if (double.IsNaN(value) || double.IsInfinity(value)) return "MAX";
            double abs = Math.Abs(value);
            if (abs < 1000000.0)
            {
                long rounded = (long)Math.Round(value);
                return rounded.ToString(CultureInfo.InvariantCulture);
            }

            int exp = (int)Math.Floor(Math.Log10(abs));
            double mantissa = value / Math.Pow(10.0, exp);
            return $"{mantissa.ToString("0.00", CultureInfo.InvariantCulture)}e{exp}";
        }
    }
}
