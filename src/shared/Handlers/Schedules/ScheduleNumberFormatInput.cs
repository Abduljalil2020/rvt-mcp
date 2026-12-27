using System;
using System.Globalization;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace RvtMcp.Plugin.Handlers
{
    /// <summary>The "format" change of update_schedule_field, checked before Revit is touched. API-free, shared with unit tests.</summary>
    public sealed class ScheduleNumberFormatInput
    {
        public const int MaxDecimals = 12;
        private static readonly string[] Keys = { "useDefault", "unit", "decimals", "accuracy", "symbol", "suppressTrailingZeros", "digitGrouping" };

        public bool UseDefault { get; private set; }
        public string Unit { get; private set; }
        /// <summary>Rounding step in the display unit (0.01 = two decimals); null keeps the current step.</summary>
        public double? Accuracy { get; private set; }
        /// <summary>Unit symbol such as "m²"; empty means no symbol; null keeps the current one.</summary>
        public string Symbol { get; private set; }
        public bool? SuppressTrailingZeros { get; private set; }
        public bool? DigitGrouping { get; private set; }

        /// <summary>Returns an error, or null with the parsed format.</summary>
        public static string Parse(JToken value, out ScheduleNumberFormatInput format)
        {
            format = null;
            if (!(value is JObject json) || !json.HasValues)
                return "format must be an object such as {\"unit\":\"cubicMeters\",\"decimals\":2} or {\"useDefault\":true}.";
            var unknown = json.Properties().Select(p => p.Name).Where(k => !Keys.Contains(k)).ToList();
            if (unknown.Count > 0)
                return "format has unknown keys (" + string.Join(", ", unknown) + "); use " + string.Join(", ", Keys) + ".";

            var result = new ScheduleNumberFormatInput();
            foreach (var key in new[] { "useDefault", "suppressTrailingZeros", "digitGrouping" })
                if (json[key] != null && json[key].Type != JTokenType.Boolean)
                    return "format." + key + " must be true or false.";
            foreach (var key in new[] { "unit", "symbol" })
                if (json[key] != null && json[key].Type != JTokenType.String)
                    return "format." + key + " must be text.";

            result.UseDefault = json.Value<bool?>("useDefault") ?? false;
            if (result.UseDefault)
            {
                if (json.Count > 1)
                    return "format.useDefault=true uses the project units, so it cannot be combined with other format keys.";
                format = result;
                return null;
            }

            result.Unit = json.Value<string>("unit")?.Trim();
            if (result.Unit != null && result.Unit.Length == 0)
                return "format.unit is empty.";
            result.Symbol = json.Value<string>("symbol")?.Trim();
            if (string.Equals(result.Symbol, "none", StringComparison.OrdinalIgnoreCase))
                result.Symbol = "";
            result.SuppressTrailingZeros = json.Value<bool?>("suppressTrailingZeros");
            result.DigitGrouping = json.Value<bool?>("digitGrouping");

            var decimals = json["decimals"];
            var accuracy = json["accuracy"];
            if (decimals != null && accuracy != null)
                return "Give format.decimals or format.accuracy, not both.";
            if (decimals != null)
            {
                if (decimals.Type != JTokenType.Integer || decimals.Value<long>() < 0 || decimals.Value<long>() > MaxDecimals)
                    return "format.decimals must be a whole number from 0 to " + MaxDecimals.ToString(CultureInfo.InvariantCulture) + ".";
                // Parsed rather than computed, so that 2 decimals is exactly the double 0.01.
                result.Accuracy = double.Parse("1e-" + decimals.Value<int>().ToString(CultureInfo.InvariantCulture), CultureInfo.InvariantCulture);
            }
            else if (accuracy != null)
            {
                var step = accuracy.Type == JTokenType.Integer || accuracy.Type == JTokenType.Float ? accuracy.Value<double>() : double.NaN;
                if (double.IsNaN(step) || double.IsInfinity(step) || step <= 0)
                    return "format.accuracy must be a number greater than zero, in the display unit (0.01 = two decimals).";
                result.Accuracy = step;
            }

            format = result;
            return null;
        }

        /// <summary>
        /// Compares a unit or symbol name with a Forge id: "cubicMeters", "cubic meters" and the full id
        /// "autodesk.unit.unit:cubicMeters-1.0.1" all name the same unit.
        /// </summary>
        public static bool NamesForgeId(string name, string forgeTypeId)
            => !string.IsNullOrEmpty(forgeTypeId)
               && (string.Equals(name, forgeTypeId, StringComparison.OrdinalIgnoreCase)
                   || string.Equals(Compact(name), Compact(ShortName(forgeTypeId)), StringComparison.OrdinalIgnoreCase));

        /// <summary>"autodesk.unit.unit:cubicMeters-1.0.1" to "cubicMeters".</summary>
        public static string ShortName(string forgeTypeId)
        {
            if (string.IsNullOrEmpty(forgeTypeId)) return forgeTypeId;
            var start = forgeTypeId.LastIndexOf(':') + 1;
            var end = forgeTypeId.IndexOf('-', start);
            return end < 0 ? forgeTypeId.Substring(start) : forgeTypeId.Substring(start, end - start);
        }

        private static string Compact(string text)
            => new string((text ?? "").Where(c => c != ' ' && c != '_' && c != '-').ToArray());
    }
}
