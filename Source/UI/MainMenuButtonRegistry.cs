using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;
using Lilly.Framework.Patches;

namespace Lilly.Framework.UI
{
    /// <summary>
    /// Describes a button contributed to the vanilla main-menu button column.
    /// Register buttons through <see cref="MainMenuButtonRegistry"/>.
    /// </summary>
    public sealed class MainMenuButton
    {
        public string Id { get; }
        public string Label { get; }
        /// <summary>Resolves a translation key using the language active when the button is drawn.</summary>
        public string DisplayLabel => Label.Translate().ToString();
        public Action Action { get; }
        public string Tooltip { get; }
        /// <summary>Resolves a tooltip translation key using the language active when the button is drawn.</summary>
        public string DisplayTooltip => string.IsNullOrWhiteSpace(Tooltip) ? Tooltip : Tooltip.Translate().ToString();
        public int Order { get; }
        public Func<bool> IsVisible { get; }
        public Func<bool> IsEnabled { get; }

        public MainMenuButton(
            string id,
            string label,
            Action action,
            string tooltip = null,
            int order = 0,
            Func<bool> isVisible = null,
            Func<bool> isEnabled = null)
        {
            if (string.IsNullOrWhiteSpace(id))
                throw new ArgumentException("A non-empty main-menu button ID is required.", nameof(id));
            if (string.IsNullOrWhiteSpace(label))
                throw new ArgumentException("A non-empty main-menu button label is required.", nameof(label));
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
    /// Registers additional buttons in RimWorld's main-menu button column.
    /// Registration is process-wide and should normally happen during mod initialization.
    /// Registering an existing ID replaces that registration instead of creating duplicates.
    /// </summary>
    public static class MainMenuButtonRegistry
    {
        internal sealed class MainMenuButtonRegistration
        {
            internal MainMenuButton Button;
            internal string TargetButtonLabel;
            internal bool InsertAfterTarget;
            internal long Sequence;
        }

        private static readonly object Sync = new object();
        private static readonly List<MainMenuButtonRegistration> Registrations =
            new List<MainMenuButtonRegistration>();
        private static long nextSequence;
        private static float columnWidth = 230f;
        private static float vanillaButtonHeightScale = 0.85f;
        private static float registeredButtonHeight = 45f;
        private static float optionSpacing = 7f;
        private static float bottomExpansion = 110f;

        /// <summary>Width in pixels of the main-menu button column. Defaults to 230; vanilla width is 170.</summary>
        public static float ColumnWidth
        {
            get => columnWidth;
            set => columnWidth = IsFinite(value) ? Mathf.Clamp(value, 170f, 420f) : 230f;
        }

        /// <summary>
        /// Height multiplier applied to vanilla ListableOption buttons in the title-menu column.
        /// The default 0.85 value gives a modest reduction without making buttons unusually small.
        /// Registered buttons use a matching fixed height.
        /// </summary>
        public static float VanillaButtonHeightScale
        {
            get => vanillaButtonHeightScale;
            set => vanillaButtonHeightScale = IsFinite(value) ? Mathf.Clamp(value, 0.6f, 1f) : 0.85f;
        }

        /// <summary>Minimum base height in pixels for registered buttons before VanillaButtonHeightScale is applied. Matches ListableOption.minHeight by default (45).</summary>
        public static float RegisteredButtonHeight
        {
            get => registeredButtonHeight;
            set => registeredButtonHeight = IsFinite(value) ? Mathf.Clamp(value, 16f, 60f) : 45f;
        }

        /// <summary>Vertical spacing in pixels between title-menu options. Defaults to the vanilla 7px spacing.</summary>
        public static float OptionSpacing
        {
            get => optionSpacing;
            set => optionSpacing = IsFinite(value) ? Mathf.Clamp(value, 0f, 24f) : 7f;
        }

        /// <summary>
        /// Maximum additional height added below the title-menu controls. Defaults to 110 px.
        /// The actual expansion is clamped to the space available above the screen bottom.
        /// </summary>
        public static float BottomExpansion
        {
            get => bottomExpansion;
            set => bottomExpansion = IsFinite(value) ? Mathf.Clamp(value, 0f, 300f) : 110f;
        }

        /// <summary>
        /// Legacy property retained for source and binary compatibility.
        /// Its value now controls downward expansion; the title menu no longer grows upward.
        /// </summary>
        [Obsolete("Use BottomExpansion. The title-menu layout now expands downward.")]
        public static float TopExpansion
        {
            get => BottomExpansion;
            set => BottomExpansion = value;
        }

        /// <summary>
        /// Registers a button. A registration with the same ID is replaced in place.
        /// Lower Order values are displayed first among registered buttons.
        /// </summary>
        public static void Register(MainMenuButton button)
        {
            RegisterCore(button, null, false);
        }

        /// <summary>
        /// Registers a button immediately before the first primary-menu option matching
        /// targetButtonLabel. The value may be a translation key (preferred) or an already
        /// localized display label. Translation keys are resolved when the list is inserted,
        /// using the language active at that time. If no match is present, the button is
        /// appended after the primary-menu options.
        /// </summary>
        public static void RegisterBefore(
            string targetButtonLabel,
            MainMenuButton button)
        {
            if (string.IsNullOrWhiteSpace(targetButtonLabel))
                throw new ArgumentException(
                    "A non-empty target button label is required.",
                    nameof(targetButtonLabel));

            RegisterCore(button, targetButtonLabel, false);
        }

        /// <summary>
        /// Registers a button immediately after the first primary-menu option matching
        /// targetButtonLabel. Translation keys are resolved when the list is inserted.
        /// If no match is present, the button is appended after the primary-menu options.
        /// </summary>
        public static void RegisterAfter(
            string targetButtonLabel,
            MainMenuButton button)
        {
            if (string.IsNullOrWhiteSpace(targetButtonLabel))
                throw new ArgumentException(
                    "A non-empty target button label is required.",
                    nameof(targetButtonLabel));

            RegisterCore(button, targetButtonLabel, true);
        }

        /// <summary>
        /// Convenience overload for registering a button before a primary-menu option.
        /// </summary>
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
                new MainMenuButton(
                    id,
                    label,
                    action,
                    tooltip,
                    order,
                    isVisible,
                    isEnabled));
        }

        /// <summary>
        /// Convenience overload for registering a button after a primary-menu option.
        /// </summary>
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
                new MainMenuButton(
                    id,
                    label,
                    action,
                    tooltip,
                    order,
                    isVisible,
                    isEnabled));
        }

        private static void RegisterCore(
            MainMenuButton button,
            string targetButtonLabel,
            bool insertAfterTarget)
        {
            if (button == null)
                throw new ArgumentNullException(nameof(button));

            lock (Sync)
            {
                MainMenuButtonRegistration existing = Registrations.FirstOrDefault(
                    registration => string.Equals(
                        registration.Button.Id, button.Id, StringComparison.Ordinal));

                if (existing != null)
                {
                    existing.Button = button;
                    existing.TargetButtonLabel = targetButtonLabel;
                    existing.InsertAfterTarget = insertAfterTarget;
                    return;
                }

                Registrations.Add(new MainMenuButtonRegistration
                {
                    Button = button,
                    TargetButtonLabel = targetButtonLabel,
                    InsertAfterTarget = insertAfterTarget,
                    Sequence = nextSequence++
                });
            }
        }

        /// <summary>
        /// Convenience overload for registering a button without constructing MainMenuButton.
        /// </summary>
        public static void Register(
            string id,
            string label,
            Action action,
            string tooltip = null,
            int order = 0,
            Func<bool> isVisible = null,
            Func<bool> isEnabled = null)
        {
            Register(new MainMenuButton(id, label, action, tooltip, order, isVisible, isEnabled));
        }

        /// <summary>
        /// Inserts all currently visible registered buttons into a title-menu option list.
        /// Call this before drawing a custom title-menu list if the host mod replaces
        /// OptionListingUtility.DrawOptionListing instead of allowing the Framework patch
        /// and vanilla renderer to run. The operation is idempotent for a reused list.
        /// </summary>
        /// <param name="options">The title-menu options to augment.</param>
        /// <returns>The number of registered buttons inserted.</returns>
        public static int InsertRegisteredButtons(List<ListableOption> options)
        {
            return MainMenuOptionListingPatch.InsertRegisteredButtons(options);
        }

        /// <summary>Removes the registration with the supplied ID.</summary>
        public static bool Unregister(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
                return false;

            lock (Sync)
            {
                int index = Registrations.FindIndex(
                    registration => string.Equals(
                        registration.Button.Id, id, StringComparison.Ordinal));
                if (index < 0)
                    return false;

                Registrations.RemoveAt(index);
                return true;
            }
        }

        internal static List<MainMenuButtonRegistration> GetVisibleButtons()
        {
            List<MainMenuButtonRegistration> snapshot;
            lock (Sync)
                snapshot = Registrations
                    .OrderBy(registration => registration.Button.Order)
                    .ThenBy(registration => registration.Sequence)
                    .ToList();

            var visible = new List<MainMenuButtonRegistration>(snapshot.Count);
            foreach (MainMenuButtonRegistration registration in snapshot)
            {
                MainMenuButton button = registration.Button;
                if (Evaluate(button.IsVisible, true, button.Id, "visibility"))
                    visible.Add(registration);
            }

            return visible;
        }

        internal static bool IsButtonEnabled(MainMenuButton button)
        {
            return button != null
                && Evaluate(button.IsEnabled, true, button.Id, "enabled state");
        }

        internal static void Invoke(MainMenuButton button)
        {
            if (button == null || !IsButtonEnabled(button))
                return;

            try
            {
                button.Action();
            }
            catch (Exception exception)
            {
                Log.Error("[Lilly Framework] Main-menu button '" + button.Id
                    + "' failed: " + exception);
            }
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
                Log.Warning("[Lilly Framework] Main-menu button '" + buttonId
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
