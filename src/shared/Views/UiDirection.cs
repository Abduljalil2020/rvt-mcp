using System;
using System.Windows;
using RvtMcp.Plugin.Localization;

namespace RvtMcp.Plugin.Views
{
    /// <summary>
    /// Layout direction of the add-in windows. Arabic lays out right to left; code, JSON,
    /// file paths and the English licence text stay left to right in every language.
    /// </summary>
    internal static class UiDirection
    {
        public static FlowDirection Current =>
            LocaleResolver.IsRightToLeft(L.Locale) ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;

        /// <summary>Keeps a window in the direction of the current language until it closes.</summary>
        public static void Follow(Window window)
        {
            Follow(window, window);
        }

        /// <summary>Same as <see cref="Follow(Window)"/> for one part of a window whose own
        /// coordinates must not be mirrored.</summary>
        public static void Follow(Window owner, FrameworkElement target)
        {
            target.FlowDirection = Current;
            // L.Changed can fire on the locale-file watcher thread.
            EventHandler changed = (s, e) => target.Dispatcher.BeginInvoke(
                new Action(() => target.FlowDirection = Current));
            L.Changed += changed;
            owner.Closed += (s, e) => L.Changed -= changed;
        }

        /// <summary>Report text can be in another language than the interface, so it follows its
        /// own first letter; text without letters follows the interface.</summary>
        public static FlowDirection ForText(string text)
        {
            foreach (var c in text ?? string.Empty)
            {
                if ((c >= '\u0590' && c <= '\u08FF') || (c >= '\uFB1D' && c <= '\uFEFC')) return FlowDirection.RightToLeft;
                if (char.IsLetter(c)) return FlowDirection.LeftToRight;
            }
            return Current;
        }

        /// <summary>For code, JSON, paths and identifiers.</summary>
        public static T LeftToRight<T>(T element) where T : FrameworkElement
        {
            element.FlowDirection = FlowDirection.LeftToRight;
            return element;
        }
    }
}
