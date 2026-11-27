using System;
using System.Globalization;

namespace Game.Core
{
    /// <summary>Formatage des grands nombres (1.5K, 2.3M…) et des chronos.</summary>
    public static class NumberFormat
    {
        static readonly string[] Suffixes = { "", "K", "M", "B", "T", "Qa", "Qi", "Sx", "Sp", "Oc", "No", "Dc" };
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        public static string Format(double value)
        {
            if (double.IsNaN(value) || double.IsInfinity(value)) return "∞";
            if (value < 0) return "-" + Format(-value);
            if (value < 1000) return value.ToString(value < 10 ? "0.##" : "0.#", Inv);

            int tier = (int)Math.Floor(Math.Log10(value) / 3);
            if (tier >= Suffixes.Length) return value.ToString("0.00e0", Inv);
            double scaled = value / Math.Pow(1000, tier);
            // Évite "1000K" à cause de l'arrondi.
            if (Math.Round(scaled, 2) >= 1000 && tier + 1 < Suffixes.Length)
            {
                tier++;
                scaled /= 1000;
            }
            return scaled.ToString(scaled < 100 ? "0.##" : "0.#", Inv) + Suffixes[tier];
        }

        /// <summary>Format m:ss.cc ; "--:--.--" si le temps est négatif (aucun temps).</summary>
        public static string FormatTime(float seconds)
        {
            if (seconds < 0f) return "--:--.--";
            int totalCs = (int)Math.Round(seconds * 100.0);
            int m = totalCs / 6000;
            int s = totalCs / 100 % 60;
            int cs = totalCs % 100;
            return $"{m}:{s:00}.{cs:00}";
        }
    }
}
