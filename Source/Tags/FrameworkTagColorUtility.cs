using System;
using System.Collections.Generic;
using UnityEngine;

namespace Lilly.Framework.Tags
{
    /// <summary>
    /// Shared tag color validation, palette, and readable foreground selection.
    /// Stored colors use six hexadecimal RGB digits without a leading '#'.
    /// </summary>
    public static class FrameworkTagColorUtility
    {
        public const string DefaultColorHex = "607D8B";

        private static readonly string[] PaletteValues =
        {
            "EF5350", "E57373", "C62828", "FF8A80",
            "F06292", "EC407A", "AD1457", "F8BBD0",
            "AB47BC", "BA68C8", "8E24AA", "E1BEE7",
            "7E57C2", "9575CD", "5E35B1", "D1C4E9",
            "5C6BC0", "7986CB", "3949AB", "C5CAE9",
            "42A5F5", "64B5F6", "1565C0", "BBDEFB",
            "26C6DA", "4FC3F7", "00838F", "B2EBF2",
            "26A69A", "4DB6AC", "00796B", "B2DFDB",
            "66BB6A", "81C784", "2E7D32", "C8E6C9",
            "D4E157", "AED581", "827717", "F0F4C3",
            "FFCA28", "FFD54F", "F9A825", "FFF9C4",
            "FFA726", "FFB74D", "EF6C00", "FFE0B2",
            "8D6E63", "A1887F", "5D4037", "D7CCC8",
            "78909C", "90A4AE", "455A64", "CFD8DC"
        };

        private static readonly IReadOnlyList<string> ReadOnlyPalette =
            Array.AsReadOnly(PaletteValues);

        public static IReadOnlyList<string> Palette => ReadOnlyPalette;

        public static bool TryNormalizeHex(string value, out string normalized)
        {
            normalized = null;
            if (string.IsNullOrWhiteSpace(value))
                return false;

            string candidate = value.Trim();
            if (candidate.StartsWith("#", StringComparison.Ordinal))
                candidate = candidate.Substring(1);
            if (candidate.Length != 6)
                return false;

            for (int i = 0; i < candidate.Length; i++)
            {
                if (!Uri.IsHexDigit(candidate[i]))
                    return false;
            }

            normalized = candidate.ToUpperInvariant();
            return true;
        }

        public static bool IsValidHex(string value)
        {
            return TryNormalizeHex(value, out _);
        }

        public static string GetRandomHex()
        {
            return PaletteValues[UnityEngine.Random.Range(0, PaletteValues.Length)];
        }

        public static Color GetBackgroundColor(string value)
        {
            Color color;
            if (!TryNormalizeHex(value, out string normalized)
                || !ColorUtility.TryParseHtmlString("#" + normalized, out color))
            {
                ColorUtility.TryParseHtmlString("#" + DefaultColorHex, out color);
            }

            return color;
        }

        public static Color GetForegroundColor(string value)
        {
            return GetForegroundColor(GetBackgroundColor(value));
        }

        public static Color GetForegroundColor(Color background)
        {
            return RelativeLuminance(background) > 0.179f
                ? Color.black
                : Color.white;
        }

        public static float RelativeLuminance(Color color)
        {
            return 0.2126f * Linear(color.r)
                + 0.7152f * Linear(color.g)
                + 0.0722f * Linear(color.b);
        }

        private static float Linear(float channel)
        {
            return channel <= 0.04045f
                ? channel / 12.92f
                : Mathf.Pow((channel + 0.055f) / 1.055f, 2.4f);
        }
    }
}