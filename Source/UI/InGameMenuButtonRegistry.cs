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
    /// The Framework expands the vanilla option column and grows the visible list downward
    /// up to MaximumVisibleHeight before providing scrolling for overflow. The menu also
    /// grows upward for registered buttons by default; consumers can disable this with
    /// ExpandUpwardForRegisteredButtons.
    /// Registration is process-wide and should normally happen during mod initialization.
    /// </summary>
    public static class InGameMenuButtonRegistry
    {
        internal sealed class Registration
        {
            internal InGameMenuButton Button;
            internal string TargetButtonLabel;
            internal long Sequence;
        }

        private static readonly object Sync = new object();
        private static readonly List<Registration> Registrations = new List<Registration>();
        private static readonly HashSet<string> MissingTargetWarnings =
            new HashSet<string>(StringComparer.Ordinal);
        private static long nextSequence;
        private static float columnWidth = 280f;
        private static float vanillaButtonHeightScale = 0.85f;
        private static float registeredButtonHeight = 30f;
        private static float optionSpacing = 5f;
        private static float maximumVisibleHeight = 720f;
        private static bool expandUpwardForRegisteredButtons = true;
        private static float topExpansion = 80f;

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

        /// <summary>Base height in pixels for Framework-registered buttons before VanillaButtonHeightScale is applied. Defaults to 30.</summary>
        public static float RegisteredButtonHeight
        {
            get => registeredButtonHeight;
            set => registeredButtonHeight = IsFinite(value) ? Mathf.Clamp(value, 16f, 48f) : 30f;
        }

        /// <summary>Vertical spacing in pixels between in-game menu options. Defaults to 5.</summary>
        public static float OptionSpacing
        {
            get => optionSpacing;
            set => optionSpacing = IsFinite(value) ? Mathf.Clamp(value, 0f, 24f) : 5f;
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
        /// Moves the in-game menu top edge upward by the height of visible registered
        /// buttons while preserving the original bottom edge. Enabled by default.
        /// </summary>
        public static bool ExpandUpwardForRegisteredButtons
        {
            get => expandUpwardForRegisteredButtons;
            set => expandUpwardForRegisteredButtons = value;
        }

        /// <summary>
        /// Maximum visible height in pixels for the in-game menu option list.
        /// The list grows to its content height up to this limit, then scrolls. Defaults to 720.
        /// </summary>
        public static float MaximumVisibleHeight
        {
            get => maximumVisibleHeight;
            set => maximumVisibleHeight = IsFinite(value) ? Mathf.Clamp(value, 240f, 1200f) : 720f;
        }

        /// <summary>Registers a button after the vanilla in-game menu options.</summary>
        public static void Register(InGameMenuButton button)
        {
            RegisterCore(button, null);
        }

        /// <summary>
        /// Registers a button immediately before the first in-game option whose displayed
        /// label exactly matches targetButtonLabel. Missing targets are appended safely.
        /// </summary>
        public static void RegisterBefore(string targetButtonLabel, InGameMenuButton button)
        {
            if (string.IsNullOrWhiteSpace(targetButtonLabel))
                throw new ArgumentException("A non-empty target button label is required.", nameof(targetButtonLabel));

            RegisterCore(button, targetButtonLabel);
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

        private static void RegisterCore(InGameMenuButton button, string targetButtonLabel)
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
                    return;
                }

                Registrations.Add(new Registration
                {
                    Button = button,
                    TargetButtonLabel = targetButtonLabel,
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

            var registrationsByTarget =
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

                if (!registrationsByTarget.TryGetValue(target, out List<Registration> targetList))
                    registrationsByTarget[target] = targetList = new List<Registration>();
                targetList.Add(registration);
            }

            var result = new List<ListableOption>(originalOptions.Count + registrations.Count);
            var matchedTargets = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (ListableOption option in originalOptions)
            {
                string label = option == null ? null : NormalizeLabel(option.label);
                if (label != null && registrationsByTarget.TryGetValue(label, out List<Registration> matches))
                {
                    foreach (Registration registration in matches)
                        result.Add(new RegisteredInGameMenuListableOption(registration.Button));
                    matchedTargets.Add(label);
                }

                result.Add(option);
            }

            foreach (KeyValuePair<string, List<Registration>> pair in registrationsByTarget)
            {
                if (matchedTargets.Contains(pair.Key))
                    continue;

                foreach (Registration registration in pair.Value)
                {
                    result.Add(new RegisteredInGameMenuListableOption(registration.Button));
                    WarnMissingTarget(registration);
                }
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

        internal static float GetRegisteredButtonHeight(string label, float width)
        {
            float minimumHeight = RegisteredButtonHeight * VanillaButtonHeightScale;
            float textWidth = Mathf.Max(40f, width - 16f);
            float wrappedTextHeight = Text.CalcHeight(label ?? string.Empty, textWidth);
            return Mathf.Max(minimumHeight, wrappedTextHeight + 10f);
        }

        internal static float GetVisibleRegisteredButtonsHeight(float width)
        {
            float total = 0f;
            foreach (Registration registration in GetVisibleButtons())
            {
                total += GetRegisteredButtonHeight(registration.Button.Label, width);
                total += OptionSpacing;
            }
            return total;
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
