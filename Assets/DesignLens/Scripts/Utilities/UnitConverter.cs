using System;
using System.Globalization;
using DesignLens.Data;

namespace DesignLens.Utilities
{
    /// <summary>
    /// Converts between Unity internal metres (1 world unit = 1 metre) and user-facing
    /// measurement units (cm, m, feet &amp; inches). Ensures consistent scale across the app.
    /// </summary>
    public static class UnitConverter
    {
        public const float MetresPerCentimetre = 0.01f;
        public const float CentimetresPerMetre = 100f;
        public const float MetresPerInch = 0.0254f;
        public const float InchesPerFoot = 12f;
        public const float MetresPerFoot = MetresPerInch * InchesPerFoot; // 0.3048 m

        public static float ToMetres(float value, MeasurementUnit unit)
        {
            switch (unit)
            {
                case MeasurementUnit.Centimetres:
                    return value * MetresPerCentimetre;
                case MeasurementUnit.FeetInches:
                    return value * MetresPerFoot;
                case MeasurementUnit.Metres:
                default:
                    return value;
            }
        }

        public static float FromMetres(float metres, MeasurementUnit unit)
        {
            switch (unit)
            {
                case MeasurementUnit.Centimetres:
                    return metres * CentimetresPerMetre;
                case MeasurementUnit.FeetInches:
                    return metres / MetresPerFoot;
                case MeasurementUnit.Metres:
                default:
                    return metres;
            }
        }

        public static float FeetInchesToMetres(float feet, float inches)
        {
            return (feet * MetresPerFoot) + (inches * MetresPerInch);
        }

        public static void MetresToFeetInches(float metres, out int feet, out float inches)
        {
            float totalInches = metres / MetresPerInch;
            feet = (int)(totalInches / InchesPerFoot);
            inches = totalInches - (feet * InchesPerFoot);
            if (inches >= 11.95f)
            {
                feet += 1;
                inches = 0f;
            }
        }

        public static string UnitSuffix(MeasurementUnit unit)
        {
            switch (unit)
            {
                case MeasurementUnit.Centimetres: return "cm";
                case MeasurementUnit.FeetInches: return "ft";
                case MeasurementUnit.Metres:
                default: return "m";
            }
        }

        public static string FormatLength(float metres, MeasurementUnit unit)
        {
            switch (unit)
            {
                case MeasurementUnit.Centimetres:
                    return string.Format(CultureInfo.InvariantCulture, "{0:0.#} cm", metres * CentimetresPerMetre);
                case MeasurementUnit.FeetInches:
                    MetresToFeetInches(metres, out int ft, out float inch);
                    return string.Format(CultureInfo.InvariantCulture, "{0}' {1:0.#}\"", ft, inch);
                case MeasurementUnit.Metres:
                default:
                    return string.Format(CultureInfo.InvariantCulture, "{0:0.00} m", metres);
            }
        }

        public static string FormatDimensions(float widthM, float depthM, float heightM, MeasurementUnit unit)
        {
            switch (unit)
            {
                case MeasurementUnit.Centimetres:
                    return string.Format(
                        CultureInfo.InvariantCulture,
                        "{0:0} × {1:0} × {2:0} cm",
                        widthM * CentimetresPerMetre,
                        depthM * CentimetresPerMetre,
                        heightM * CentimetresPerMetre);
                case MeasurementUnit.FeetInches:
                    return string.Format(
                        "{0} × {1} × {2}",
                        FormatLength(widthM, unit),
                        FormatLength(depthM, unit),
                        FormatLength(heightM, unit));
                case MeasurementUnit.Metres:
                default:
                    return string.Format(
                        CultureInfo.InvariantCulture,
                        "{0:0.00} × {1:0.00} × {2:0.00} m",
                        widthM, depthM, heightM);
            }
        }

        public static string FormatArea(float squareMetres, MeasurementUnit unit)
        {
            if (unit == MeasurementUnit.FeetInches)
            {
                float sqFt = squareMetres / (MetresPerFoot * MetresPerFoot);
                return string.Format(CultureInfo.InvariantCulture, "{0:0.0} sq ft", sqFt);
            }
            return string.Format(CultureInfo.InvariantCulture, "{0:0.00} m²", squareMetres);
        }

        /// <summary>
        /// Parses either a decimal number ("3.5", "240") or feet-inches notation ("12'6\"" or "12 6").
        /// </summary>
        public static bool TryParseLengthToMetres(string input, MeasurementUnit unit, out float metres)
        {
            metres = 0f;
            if (string.IsNullOrWhiteSpace(input)) return false;

            string cleaned = input.Trim().Replace("cm", "").Replace("m", "").Trim();

            if (unit == MeasurementUnit.FeetInches && (cleaned.Contains("'") || cleaned.Contains(" ")))
            {
                string[] parts = cleaned.Replace("\"", "").Split(new[] { '\'', ' ' }, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length >= 1 && float.TryParse(parts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out float ft))
                {
                    float inch = 0f;
                    if (parts.Length >= 2)
                    {
                        float.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out inch);
                    }
                    metres = FeetInchesToMetres(ft, inch);
                    return !float.IsNaN(metres) && !float.IsInfinity(metres);
                }
                return false;
            }

            if (float.TryParse(cleaned, NumberStyles.Float, CultureInfo.InvariantCulture, out float val))
            {
                metres = ToMetres(val, unit);
                return !float.IsNaN(metres) && !float.IsInfinity(metres);
            }

            return false;
        }
    }
}
