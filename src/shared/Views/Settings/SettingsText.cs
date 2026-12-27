using System;
using RvtMcp.Plugin.Localization;

namespace RvtMcp.Plugin.Views.Settings
{
    /// <summary>Localized lookup with an English fallback, shared by the Settings views.</summary>
    internal static class SettingsText
    {
        public static string Text(string key, string fallback, params (string Name, object Value)[] args)
        {
            var value = L.T(key, args);
            return AsciiDashes(string.Equals(value, key, StringComparison.Ordinal) ? fallback : value);
        }

        // Typography normalization is UI-only; wire tool descriptions and stored data stay unchanged.
        public static string AsciiDashes(string text) => text?.Replace('\u2010', '-').Replace('\u2011', '-')
            .Replace('\u2012', '-').Replace('\u2013', '-').Replace('\u2014', '-').Replace('\u2212', '-');
    }

    /// <summary>
    /// The Language group is intentionally invariant English per the Settings
    /// contract; these strings never go through StringTable. Arabic is the one
    /// exception: it is the default language, so its users must be able to read them.
    /// </summary>
    internal static class InvariantLanguageText
    {
        private static string Pick(string english, string arabic) => L.Locale == "ar" ? arabic : english;

        public static string ToolsTab => Pick("Tools", "الأدوات");
        public static string SecondsFormat => Pick("{0} s", "{0} ثانية");
        public static string HourSuffix => Pick("h", " ساعة");
        public static string DaySuffix => Pick("d", " يوم");
        public static string SourceDefault => Pick("Default", "الافتراضي");
        public static string Heading => Pick("Language", "اللغة · Language");
        public static string RowLabel => Pick("Interface language", "لغة الواجهة");
        public static string AutoOption => Pick("Auto - follow Revit", "تلقائي (حسب لغة Revit)");
        public static string CurrentlyUsingPrefix => Pick("Currently using: ", "المستخدمة الآن: ");
        public static string SourcePrefix => Pick("Source: ", "المصدر: ");
        public static string SourceEnvironmentOverride => Pick("Environment override", "متغير البيئة");
        public static string SourceSavedSetting => Pick("Saved setting", "إعداد محفوظ");
        public static string RibbonCaption => Pick("Language", "اللغة");
        public static string AutomationName => Pick("Language", "اللغة");
        public static string AutomationHelp => Pick("Select a session language. An environment override disables this control.", "اختر لغة الواجهة. متغير البيئة يوقف هذا الاختيار.");
        public static string OverrideToolTip => Pick("Environment override is active; restart uses ABDULJALIL_UI_LANGUAGE.", "متغير البيئة ABDULJALIL_UI_LANGUAGE مفعّل، وستُستخدم لغته بعد إعادة التشغيل.");
        public static string SelectionToolTip => Pick("Select a language; changes apply immediately.", "اختر لغة، ويسري التغيير فورًا.");
        public static string SessionOnlyWarning => Pick("Environment override is active; this choice is session-only.", "متغير البيئة مفعّل، لذلك يسري هذا الاختيار في هذه الجلسة فقط.");
    }
}
