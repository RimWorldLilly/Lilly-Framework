using System;
using System.Collections.Generic;
using System.Linq;
using Lilly.Framework.Patches;
using UnityEngine;
using Verse;

namespace Lilly.Framework.UI
{
    /// <summary>
    /// Describes an action button contributed to the in-game pause/menu option list.
    /// Register buttons through <see cref="InGameMenuButtonRegistry"/>.
    /// </summary>
    public sealed class InGameMenuButton
    {
        public string Id { get; }
        public string Label { get; }
        public Action Action { get; }
        public string Tooltip { get; }
        public int Order { get; }
        public Func<bool> IsVisible { get; }
        public Func<bool> IsEnabled { get; }

        public InGameMenuButton(
            string id,
            string label,
            Action action,
            string tooltip = null,
            int order = 0,
            Func<bool> isVisible = null,
            Func<bool> isEnabled = null)
        {
            if (string.IsNullOrWhiteSpace(id))
                throw new ArgumentException("A non-empty in-game menu button ID is required.", nameof(id));
            if (string.IsNullOrWhiteSpace(label))
                throw new ArgumentException("A non-empty in-game menu button label is required.", nameof(label));
            if (action == null)
                throw new ArgumentNullException(nameof(action));

            Id = id;
            Label = label;
            Action = action;
            Tooltip = tooltip;
            Order = order;
            IsVisible = isVisible;
            IsEnabled = isEnabled;
        }
    }

    /// <summary>
    /// Registers additional actions in the in-game menu opened from the main menu button.
    /// The Framework resizes the actual right-anchored MainTabWindow_Menu window to
    /// provide additional vertical room and enough horizontal space for the option column.
    /// The window grows upward/left while preserving its bottom/right edges. The visible
    /// option list uses the available parent-window area up to MaximumVisibleHeight, then
    /// scrolls. ExpandUpwardForRegisteredButtons allocates extra parent-window height for
    /// buttons inserted relative to vanilla entries.
    /// Registration is process-wide and should normally happen during mod initialization.
    /// </summary>
    public static class InGameMenuButtonRegistry
    {
        internal sealed class Registration
        {
            internal InGameMenuButton Button;
            internal string TargetButtonLabel;
            internal bool InsertAfterTarget;
            internal long Sequence;
        }

        private static readonly object Sync = new object();
        private static readonly List<Registration> Registrations = new List<Registration>();
        private static readonly HashSet<string> MissingTargetWarnings =
            new HashSet<string>(StringComparer.Ordinal);
        private static long nextSequence;
        private static float columnWidth = 280f;
        private static float vanillaButtonHeightScale = 0.85f;
        private static float registeredButtonHeight = 45f;
        private static float optionSpacing = 7f;
        private static float maximumVisibleHeight = 720f;
        private static bool expandUpwardForRegisteredButtons = true;
        private static float topExpansion = 80f;
        private const float ScrollbarWidth = 16f;
        private const float AutomaticWidthPadding = 32f;
        private const float MaximumAutoExpandedColumnWidth = 640f;

        /// <summary>Width in pixels of the in-game menu column. Defaults to 280; the column expands left while preserving its right edge.</summary>
        public static float ColumnWidth
        {
            get => columnWidth;
            set => columnWidth = IsFinite(value) ? Mathf.Clamp(value, 170f, 420f) : 280f;
        }

        /// <summary>
        /// Height multiplier for vanilla options in the in-game menu.
        /// The default 0.85 value keeps vanilla and Framework buttons compact and consistent.
        /// </summary>
        public static float VanillaButtonHeightScale
        {
            get => vanillaButtonHeightScale;
            set => vanillaButtonHeightScale = IsFinite(value) ? Mathf.Clamp(value, 0.6f, 1f) : 0.85f;
        }

        /// <summary>Minimum base height in pixels for Framework-registered buttons before VanillaButtonHeightScale is applied. Defaults to 45 to match vanilla ListableOption.minHeight.</summary>
        public static float RegisteredButtonHeight
        {
            get => registeredButtonHeight;
            set => registeredButtonHeight = IsFinite(value) ? Mathf.Clamp(value, 16f, 60f) : 45f;
        }

        /// <summary>Vertical spacing in pixels between in-game menu options. Defaults to the vanilla 7px spacing.</summary>
        public static float OptionSpacing
        {
            get => optionSpacing;
            set => optionSpacing = IsFinite(value) ? Mathf.Clamp(value, 0f, 24f) : 7f;
        }

        /// <summary>
        /// Legacy compatibility setting. The in-game menu now expands downward into
        /// available screen space and uses vertical scrolling when content does not fit.
        /// This property is retained for existing consumers but no longer changes layout.
        /// </summary>
        [Obsolete("The in-game menu now grows downward and scrolls; TopExpansion has no layout effect.")]
        public static float TopExpansion
        {
            get => topExpansion;
            set => topExpansion = IsFinite(value) ? Mathf.Clamp(value, 0f, 200f) : 80f;
        }

        /// <summary>
        /// Reserves additional height in the actual right-anchored menu window for visible
        /// registered buttons, preserving the window's bottom edge. Enabled by default.
        /// </summary>
        public static bool ExpandUpwardForRegisteredButtons
        {
            get => expandUpwardForRegisteredButtons;
            set => expandUpwardForRegisteredButtons = value;
        }

        /// <summary>
        /// Maximum visible height in pixels for the in-game menu option list.
        /// The actual parent window grows to provide room up to the screen limit; the list
        /// uses at most this height and scrolls when its content exceeds it. Defaults to 720.
        /// </summary>
        public static float MaximumVisibleHeight
        {
            get => maximumVisibleHeight;
            set => maximumVisibleHeight = IsFinite(value) ? Mathf.Clamp(value, 240f, 1200f) : 720f;
        }

        /// <summary>Registers a button after the vanilla in-game menu options.</summary>
        public static void Register(InGameMenuButton button)
        {
            RegisterCore(button, null, false);
        }

        /// <summary>
        /// Registers a button immediately before the first in-game option whose displayed
        /// label exactly matches targetButtonLabel. Missing targets are appended safely.
        /// </summary>
        public static void RegisterBefore(string targetButtonLabel, InGameMenuButton button)
        {
            if (string.IsNullOrWhiteSpace(targetButtonLabel))
                throw new ArgumentException("A non-empty target button label is required.", nameof(targetButtonLabel));

            RegisterCore(button, targetButtonLabel, false);
        }

        /// <summary>
        /// Registers a button immediately after the first in-game option whose displayed
        /// label exactly matches targetButtonLabel. Missing targets are appended safely.
        /// </summary>
        public static void RegisterAfter(string targetButtonLabel, InGameMenuButton button)
        {
            if (string.IsNullOrWhiteSpace(targetButtonLabel))
                throw new ArgumentException("A non-empty target button label is required.", nameof(targetButtonLabel));

            RegisterCore(button, targetButtonLabel, true);
        }

        /// <summary>Convenience overload for registering a button after vanilla options.</summary>
        public static void Register(
            string id,
            string label,
            Action action,
            string tooltip = null,
            int order = 0,
            Func<bool> isVisible = null,
            Func<bool> isEnabled = null)
        {
            Register(new InGameMenuButton(id, label, action, tooltip, order, isVisible, isEnabled));
        }

        /// <summary>Convenience overload for registering a button before a localized in-game option label.</summary>
        public static void RegisterBefore(
            string targetButtonLabel,
            string id,
            string label,
            Action action,
            string tooltip = null,
            int order = 0,
            Func<bool> isVisible = null,
            Func<bool> isEnabled = null)
        {
            RegisterBefore(
                targetButtonLabel,
                new InGameMenuButton(id, label, action, tooltip, order, isVisible, isEnabled));
        }

        /// <summary>Convenience overload for registering a button immediately after a localized in-game option label.</summary>
        public static void RegisterAfter(
            string targetButtonLabel,
            string id,
            string label,
            Action action,
            string tooltip = null,
            int order = 0,
            Func<bool> isVisible = null,
            Func<bool> isEnabled = null)
        {
            RegisterAfter(
                targetButtonLabel,
                new InGameMenuButton(id, label, action, tooltip, order, isVisible, isEnabled));
        }

        private static void RegisterCore(InGameMenuButton button, string targetButtonLabel, bool insertAfterTarget)
        {
            if (button == null)
                throw new ArgumentNullException(nameof(button));

            lock (Sync)
            {
                Registration existing = Registrations.FirstOrDefault(registration =>
                    string.Equals(registration.Button.Id, button.Id, StringComparison.Ordinal));
                if (existing != null)
                {
                    existing.Button = button;
                    existing.TargetButtonLabel = targetButtonLabel;
                    existing.InsertAfterTarget = insertAfterTarget;
                    return;
                }

                Registrations.Add(new Registration
                {
                    Button = button,
                    TargetButtonLabel = targetButtonLabel,
                    InsertAfterTarget = insertAfterTarget,
                    Sequence = nextSequence++
                });
            }
        }

        /// <summary>Removes the registration with the supplied ID.</summary>
        public static bool Unregister(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
                return false;

            lock (Sync)
            {
                int index = Registrations.FindIndex(registration =>
                    string.Equals(registration.Button.Id, id, StringComparison.Ordinal));
                if (index < 0)
                    return false;

                Registrations.RemoveAt(index);
                return true;
            }
        }

        /// <summary>
        /// Merges visible Framework buttons into a custom in-game menu option list.
        /// Call immediately before drawing the actual in-game menu list, not other
        /// option lists such as settings or title-screen options.
        /// </summary>
        public static int InsertRegisteredButtons(List<ListableOption> options)
        {
            if (options == null)
                return 0;

            List<Registration> registrations = GetVisibleButtons();

            // Remove stale Framework entries even when every registration is currently
            // hidden or has been unregistered. Custom renderers may reuse the same list.
            var originalOptions = new List<ListableOption>(options.Count);
            foreach (ListableOption option in options)
            {
                if (!(option is RegisteredInGameMenuListableOption))
                    originalOptions.Add(option);
            }

            if (registrations.Count == 0)
            {
                options.Clear();
                options.AddRange(originalOptions);
                return 0;
            }

            var registrationsBeforeTargets =
                new Dictionary<string, List<Registration>>(StringComparer.OrdinalIgnoreCase);
            var registrationsAfterTargets =
                new Dictionary<string, List<Registration>>(StringComparer.OrdinalIgnoreCase);
            var appendRegistrations = new List<Registration>();

            foreach (Registration registration in registrations)
            {
                string target = NormalizeLabel(registration.TargetButtonLabel);
                if (target == null)
                {
                    appendRegistrations.Add(registration);
                    continue;
                }

                Dictionary<string, List<Registration>> targetMap = registration.InsertAfterTarget
                    ? registrationsAfterTargets
                    : registrationsBeforeTargets;
                if (!targetMap.TryGetValue(target, out List<Registration> targetList))
                    targetMap[target] = targetList = new List<Registration>();
                targetList.Add(registration);
            }

            var result = new List<ListableOption>(originalOptions.Count + registrations.Count);
            var matchedBeforeTargets = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var matchedAfterTargets = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (ListableOption option in originalOptions)
            {
                string label = option == null ? null : NormalizeLabel(option.label);
                if (label != null
                    && registrationsBeforeTargets.TryGetValue(label, out List<Registration> beforeMatches)
                    && matchedBeforeTargets.Add(label))
                {
                    foreach (Registration registration in beforeMatches)
                        result.Add(new RegisteredInGameMenuListableOption(registration.Button));
                }

                result.Add(option);

                if (label != null
                    && registrationsAfterTargets.TryGetValue(label, out List<Registration> afterMatches)
                    && matchedAfterTargets.Add(label))
                {
                    foreach (Registration registration in afterMatches)
                        result.Add(new RegisteredInGameMenuListableOption(registration.Button));
                }
            }

            // Keep missing-target actions available and preserve Order / registration sequence.
            foreach (Registration registration in registrations)
            {
                string target = NormalizeLabel(registration.TargetButtonLabel);
                if (target == null)
                    continue;

                bool targetFound = registration.InsertAfterTarget
                    ? matchedAfterTargets.Contains(target)
                    : matchedBeforeTargets.Contains(target);
                if (targetFound)
                    continue;

                result.Add(new RegisteredInGameMenuListableOption(registration.Button));
                WarnMissingTarget(registration);
            }

            foreach (Registration registration in appendRegistrations)
                result.Add(new RegisteredInGameMenuListableOption(registration.Button));

            options.Clear();
            options.AddRange(result);
            return registrations.Count;
        }

        internal static bool HasVisibleButtons()
        {
            return GetVisibleButtons().Count > 0;
        }

        internal static List<Registration> GetVisibleButtons()
        {
            List<Registration> snapshot;
            lock (Sync)
            {
                snapshot = Registrations
                    .OrderBy(registration => registration.Button.Order)
                    .ThenBy(registration => registration.Sequence)
                    .ToList();
            }

            var visible = new List<Registration>(snapshot.Count);
            foreach (Registration registration in snapshot)
            {
                if (Evaluate(registration.Button.IsVisible, true,
                    registration.Button.Id, "visibility"))
                    visible.Add(registration);
            }

            return visible;
        }

        /// <summary>
        /// Applies the exact height scale used by both the vanilla button Rect and its
        /// ListableOption row advance.
        /// </summary>
        internal static float ScaleVanillaButtonHeight(float naturalHeight)
        {
            return Mathf.Max(0f, naturalHeight) * VanillaButtonHeightScale;
        }

        /// <summary>
        /// Measures a registered row with the same minimum-height and wrapped-label
        /// calculation used by vanilla ListableOption.DrawOption, then applies the
        /// shared scale once. The same method is used for drawing, scroll content
        /// measurement, and parent-window height reservation.
        /// </summary>
        internal static float GetRegisteredButtonHeight(string label, float width)
        {
            float labelHeight = Text.CalcHeight(label ?? string.Empty, width);
            float naturalHeight = Mathf.Max(RegisteredButtonHeight, labelHeight);
            return ScaleVanillaButtonHeight(naturalHeight);
        }

        internal static float GetVisibleRegisteredButtonsHeight(float columnWidth)
        {
            float rowWidth = Mathf.Max(0f, columnWidth - ScrollbarWidth);
            float total = 0f;
            foreach (Registration registration in GetVisibleButtons())
            {
                total += GetRegisteredButtonHeight(registration.Button.Label, rowWidth);
                total += OptionSpacing;
            }
            return total;
        }

        /// <summary>
        /// Calculates the shared column width required by all currently visible
        /// Framework buttons. It is capped to a practical width and the current
        /// screen, with the menu's right edge kept fixed by the layout patch.
        /// </summary>
        internal static float GetEffectiveColumnWidth(IList<Registration> visibleButtons)
        {
            if (visibleButtons == null || visibleButtons.Count == 0)
                return ColumnWidth;

            float widestLabel = 0f;
            GameFont previousFont = Text.Font;
            bool previousWordWrap = Text.WordWrap;
            try
            {
                Text.Font = GameFont.Small;
                Text.WordWrap = false;

                foreach (Registration registration in visibleButtons)
                {
                    string label = registration?.Button?.Label;
                    if (string.IsNullOrEmpty(label))
                        continue;

                    widestLabel = Mathf.Max(widestLabel, Text.CalcSize(label).x);
                }
            }
            finally
            {
                Text.Font = previousFont;
                Text.WordWrap = previousWordWrap;
            }

            float requiredWidth = widestLabel + AutomaticWidthPadding + ScrollbarWidth;
            // Reserve 198 px for the vanilla web-links column, its gap, and the
            // parent Window's 18 px margins on both sides. This keeps the complete
            // menu content inside the actual right-anchored tab window.
            float screenWidthLimit = Mathf.Max(
                170f,
                Verse.UI.screenWidth - 198f);
            float maximumWidth = Mathf.Max(
                Mathf.Min(ColumnWidth, screenWidthLimit),
                Mathf.Min(MaximumAutoExpandedColumnWidth, screenWidthLimit));
            float minimumWidth = Mathf.Min(ColumnWidth, maximumWidth);

            return Mathf.Clamp(
                Mathf.Max(ColumnWidth, requiredWidth),
                minimumWidth,
                maximumWidth);
        }

        internal static bool IsButtonEnabled(InGameMenuButton button)
        {
            return button != null
                && Evaluate(button.IsEnabled, true, button.Id, "enabled state");
        }

        internal static void Invoke(InGameMenuButton button)
        {
            if (button == null || !IsButtonEnabled(button))
                return;

            try
            {
                button.Action();
            }
            catch (Exception exception)
            {
                Log.Error("[Lilly Framework] In-game menu button '" + button.Id
                    + "' failed: " + exception);
            }
        }

        private static string NormalizeLabel(string label)
        {
            return string.IsNullOrWhiteSpace(label) ? null : label.Trim();
        }

        private static void WarnMissingTarget(Registration registration)
        {
            lock (MissingTargetWarnings)
            {
                if (!MissingTargetWarnings.Add(registration.Button.Id))
                    return;
            }

            Log.Warning("[Lilly Framework] In-game menu target label '"
                + registration.TargetButtonLabel + "' was not found for button '"
                + registration.Button.Id + "'. The button was appended to the in-game menu list.");
        }

        private static bool Evaluate(
            Func<bool> callback,
            bool fallback,
            string buttonId,
            string callbackName)
        {
            if (callback == null)
                return fallback;

            try
            {
                return callback();
            }
            catch (Exception exception)
            {
                Log.Warning("[Lilly Framework] In-game menu button '" + buttonId
                    + "' " + callbackName + " callback failed: " + exception);
                return false;
            }
        }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }
    }
}
