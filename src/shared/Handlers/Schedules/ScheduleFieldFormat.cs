using System;
using System.Collections.Generic;
using System.Linq;
using Autodesk.Revit.DB;
using Newtonsoft.Json.Linq;

namespace RvtMcp.Plugin.Handlers
{
    /// <summary>Reads and sets a schedule field's number format (the Field Format dialog in Revit).</summary>
    internal static class ScheduleFieldFormat
    {
        /// <summary>Applies the format inside the caller's transaction. Returns why it was not applied, or null.</summary>
        internal static string Apply(ScheduleField field, JToken value)
        {
            var error = ScheduleNumberFormatInput.Parse(value, out var input);
            if (error != null) return error;

            var spec = MeasurableSpec(field);
            if (spec == null)
                return "This field is not a number with units (text, yes/no, integer or combined), so it has no number format.";

            if (input.UseDefault)
            {
                field.SetFormatOptions(new FormatOptions());
                return field.GetFormatOptions().UseDefault ? null : "Revit did not keep the project-units format.";
            }

            // Changing one part of a default format starts from what the project units show now.
            var current = field.GetFormatOptions();
            var options = current.UseDefault
                ? new FormatOptions(field.Schedule.Document.GetUnits().GetFormatOptions(spec))
                : new FormatOptions(current);

            if (input.Unit != null)
            {
                var units = UnitUtils.GetValidUnits(spec);
                var unit = units.FirstOrDefault(u => ScheduleNumberFormatInput.NamesForgeId(input.Unit, u.TypeId));
                if (unit == null)
                    return "Unit '" + input.Unit + "' is not valid for this field. Valid units: "
                        + string.Join(", ", units.Select(u => ScheduleNumberFormatInput.ShortName(u.TypeId)).OrderBy(n => n, StringComparer.Ordinal)) + ".";
                if (options.GetUnitTypeId() != unit)
                {
                    // A new object drops the old unit's symbol and rounding, which may not exist in the new unit.
                    options = new FormatOptions(unit) { UseDigitGrouping = options.UseDigitGrouping };
                }
            }

            if (input.Accuracy.HasValue)
            {
                if (!options.IsValidAccuracy(input.Accuracy.Value))
                    return "Revit does not allow this rounding for the unit " + ScheduleNumberFormatInput.ShortName(options.GetUnitTypeId().TypeId) + ".";
                options.Accuracy = input.Accuracy.Value;
            }

            if (input.Symbol != null)
            {
                var symbolError = SetSymbol(options, input.Symbol);
                if (symbolError != null) return symbolError;
            }

            if (input.SuppressTrailingZeros.HasValue)
            {
                if (input.SuppressTrailingZeros.Value && !options.CanSuppressTrailingZeros())
                    return "Trailing zeros cannot be hidden for the unit " + ScheduleNumberFormatInput.ShortName(options.GetUnitTypeId().TypeId) + ".";
                options.SuppressTrailingZeros = input.SuppressTrailingZeros.Value;
            }
            if (input.DigitGrouping.HasValue)
                options.UseDigitGrouping = input.DigitGrouping.Value;

            field.SetFormatOptions(options);
            var kept = field.GetFormatOptions();
            return !kept.UseDefault && kept.GetUnitTypeId() == options.GetUnitTypeId()
                ? null : "Revit did not keep the requested number format.";
        }

        /// <summary>Null for a field without a number format.</summary>
        internal static object Read(ScheduleField field)
        {
            try
            {
                if (MeasurableSpec(field) == null) return null;
                var options = field.GetFormatOptions();
                if (options.UseDefault) return new { useDefault = true };
                return new
                {
                    useDefault = false,
                    unit = ScheduleNumberFormatInput.ShortName(options.GetUnitTypeId().TypeId),
                    accuracy = options.Accuracy,
                    symbol = SymbolText(options.GetSymbolTypeId()),
                    suppressTrailingZeros = options.SuppressTrailingZeros,
                    digitGrouping = options.UseDigitGrouping
                };
            }
            catch (Exception)
            {
                // Reading a schedule must not fail because one field's format is unreadable.
                return null;
            }
        }

        private static ForgeTypeId MeasurableSpec(ScheduleField field)
        {
            var spec = field.GetSpecTypeId();
            return spec != null && !string.IsNullOrEmpty(spec.TypeId) && UnitUtils.IsMeasurableSpec(spec) ? spec : null;
        }

        private static string SetSymbol(FormatOptions options, string text)
        {
            if (text.Length == 0)
            {
                options.SetSymbolTypeId(new ForgeTypeId());
                return null;
            }
            var symbols = options.CanHaveSymbol()
                ? options.GetValidSymbols().Where(s => !string.IsNullOrEmpty(s.TypeId)).ToList()
                : new List<ForgeTypeId>();
            var match = symbols.FirstOrDefault(s => string.Equals(SymbolText(s), text, StringComparison.OrdinalIgnoreCase)
                || ScheduleNumberFormatInput.NamesForgeId(text, s.TypeId));
            if (match == null)
                return "Symbol '" + text + "' is not available for this unit. Use \"none\""
                    + (symbols.Count == 0 ? "." : " or one of: " + string.Join(", ", symbols.Select(SymbolText)) + ".");
            options.SetSymbolTypeId(match);
            return null;
        }

        private static string SymbolText(ForgeTypeId symbol)
        {
            if (symbol == null || string.IsNullOrEmpty(symbol.TypeId)) return "none";
            try { return LabelUtils.GetLabelForSymbol(symbol).Trim(); }
            catch (Exception) { return ScheduleNumberFormatInput.ShortName(symbol.TypeId); }
        }
    }
}
