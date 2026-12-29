using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;

namespace Lilly.Framework.UI
{
    /// <summary>
    /// A consumer-contributed button displayed directly below RimWorld's vanilla
    /// Mod Options button in the main Options dialog.
    /// </summary>
    public sealed class ModOptionsMenuEntry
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

        public ModOptionsMenuEntry(
            string id,
            string label,
            Action action,
            string tooltip = null,
            int order = 0,
            Func<bool> isVisible = null,
            Func<bool> isEnabled = null)
        {
            if (string.IsNullOrWhiteSpace(id))
                throw new ArgumentException("A non-empty Mod Options entry ID is required.", nameof(id));
            if (string.IsNullOrWhiteSpace(label))
                throw new ArgumentException("A non-empty Mod Options entry label is required.", nameof(label));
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
    /// Registers extra actions immediately below the vanilla Mod Options button.
    /// The Framework preserves the vanilla button and its original action.
    /// </summary>
    public static class ModOptionsMenuEntryRegistry
    {
        private sealed class Registration
        {
            internal ModOptionsMenuEntry Entry;
            internal long Sequence;
        }

        private static readonly object Sync = new object();
        private static readonly List<Registration> Registrations = new List<Registration>();
        private static readonly HashSet<string> CallbackWarnings =
            new HashSet<string>(StringComparer.Ordinal);
        private static long nextSequence;
        private static bool drawingOptionsDialog;

        /// <summary>
        /// Registers an entry. Registering an existing ID replaces its data without
        /// creating a duplicate row. Lower Order values are drawn first.
        /// </summary>
        public static void Register(ModOptionsMenuEntry entry)
        {
            if (entry == null)
                throw new ArgumentNullException(nameof(entry));

            lock (Sync)
            {
                Registration existing = Registrations.FirstOrDefault(registration =>
                    string.Equals(registration.Entry.Id, entry.Id, StringComparison.Ordinal));
                if (existing != null)
                {
                    existing.Entry = entry;
                    return;
                }

                Registrations.Add(new Registration
                {
                    Entry = entry,
                    Sequence = nextSequence++
                });
            }
        }

        /// <summary>Convenience overload for registering a Mod Options entry.</summary>
        public static void Register(
            string id,
            string label,
            Action action,
            string tooltip = null,
            int order = 0,
            Func<bool> isVisible = null,
            Func<bool> isEnabled = null)
        {
            Register(new ModOptionsMenuEntry(
                id, label, action, tooltip, order, isVisible, isEnabled));
        }

        /// <summary>Removes the registered entry with the supplied ID.</summary>
        public static bool Unregister(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
                return false;

            lock (Sync)
            {
                int index = Registrations.FindIndex(registration =>
                    string.Equals(registration.Entry.Id, id, StringComparison.Ordinal));
                if (index < 0)
                    return false;

                Registrations.RemoveAt(index);
                return true;
            }
        }

        internal static void BeginOptionsDialogDraw()
        {
            drawingOptionsDialog = true;
        }

        internal static void EndOptionsDialogDraw()
        {
            drawingOptionsDialog = false;
        }

        internal static bool IsDrawingOptionsDialog => drawingOptionsDialog;

        internal static bool IsVanillaModOptionsLabel(string label)
        {
            if (string.IsNullOrWhiteSpace(label))
                return false;

            try
            {
                return string.Equals(
                    label,
                    "ModSettings".Translate().ToString(),
                    StringComparison.Ordinal);
            }
            catch (Exception exception)
            {
                Log.Warning("[Lilly Framework] Could not resolve the vanilla Mod Options label: " + exception);
                return false;
            }
        }

        internal static void DrawEntries(Listing_Standard listing)
        {
            if (listing == null || !drawingOptionsDialog)
                return;

            List<Registration> snapshot;
            lock (Sync)
            {
                snapshot = Registrations
                    .OrderBy(registration => registration.Entry.Order)
                    .ThenBy(registration => registration.Sequence)
                    .ToList();
            }

            foreach (Registration registration in snapshot)
            {
                ModOptionsMenuEntry entry = registration.Entry;
                if (!Evaluate(entry.IsVisible, true, entry.Id, "visibility"))
                    continue;

                bool enabled = Evaluate(entry.IsEnabled, true, entry.Id, "enabled state");
                Rect rect = listing.GetRect(30f);
                bool clicked = Widgets.ButtonText(rect, entry.DisplayLabel, true, false, enabled);
                if (!string.IsNullOrWhiteSpace(entry.DisplayTooltip))
                    TooltipHandler.TipRegion(rect, entry.DisplayTooltip);
                listing.Gap(listing.verticalSpacing);

                if (clicked && enabled)
                    Invoke(entry);
            }
        }

        private static void Invoke(ModOptionsMenuEntry entry)
        {
            try
            {
                entry.Action();
            }
            catch (Exception exception)
            {
                Log.Error("[Lilly Framework] Mod Options entry '" + entry.Id
                    + "' failed: " + exception);
            }
        }

        private static bool Evaluate(
            Func<bool> callback,
            bool fallback,
            string entryId,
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
                string warningKey = entryId + "|" + callbackName;
                bool shouldLog;
                lock (Sync)
                    shouldLog = CallbackWarnings.Add(warningKey);

                if (shouldLog)
                    Log.Warning("[Lilly Framework] Mod Options entry '" + entryId
                        + "' " + callbackName + " callback failed: " + exception);
                return false;
            }
        }
    }
}