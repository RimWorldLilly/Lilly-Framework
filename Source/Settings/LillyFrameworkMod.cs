using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace Lilly.Framework
{
    /// <summary>Persistent user preferences for Lilly Framework.</summary>
    public sealed class LillyFrameworkModSettings : ModSettings
    {
        // Missing values in older or newly created settings files default to enabled.
        internal bool CheckboxBeforeLabel = true;

        // Retained only to round-trip the old settings XML key. It no longer controls rendering.
        internal bool LegacyEnableCustomHeadAttachedApparelLayers = true;

        // Favorite shortcut IDs the user explicitly marked as favorites in the
        // in-game menu favorites panel. IDs whose owning mod is not loaded in
        // the current session are preserved and never pruned automatically.
        internal List<string> FavoriteShortcutIds = new List<string>();

        // Favorite shortcut IDs the user explicitly hid in the favorites panel
        // manage mode, overriding their registration default.
        internal List<string> HiddenFavoriteShortcutIds = new List<string>();

        public override void ExposeData()
        {
            Scribe_Values.Look(
                ref CheckboxBeforeLabel,
                "checkboxBeforeLabel",
                true);
            Scribe_Values.Look(
                ref LegacyEnableCustomHeadAttachedApparelLayers,
                "enableCustomHeadAttachedApparelLayers",
                true);
            Scribe_Values.Look(
                ref FavoriteShortcutIds,
                "favoriteShortcutIds");
            Scribe_Values.Look(
                ref HiddenFavoriteShortcutIds,
                "hiddenFavoriteShortcutIds");
        }
    }

    /// <summary>
    /// Stores the user's per-shortcut favorite choices for the in-game menu
    /// favorites panel. Explicit user choices always win over the default a
    /// consumer mod supplied at registration time.
    /// </summary>
    internal static class LillyFrameworkFavoriteSettings
    {
        private static readonly Dictionary<string, bool> Defaults =
            new Dictionary<string, bool>();
        private static readonly Dictionary<string, bool> PendingChoices =
            new Dictionary<string, bool>();

        internal static void NoteDefault(string id, bool isFavoriteByDefault)
        {
            if (!string.IsNullOrWhiteSpace(id))
                Defaults[id] = isFavoriteByDefault;
        }

        internal static bool IsFavorite(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
                return false;

            LillyFrameworkModSettings settings = LillyFrameworkMod.EnsureSettings();
            if (settings != null)
            {
                if (settings.FavoriteShortcutIds != null
                    && settings.FavoriteShortcutIds.Contains(id))
                    return true;
                if (settings.HiddenFavoriteShortcutIds != null
                    && settings.HiddenFavoriteShortcutIds.Contains(id))
                    return false;
            }

            bool pending;
            if (PendingChoices.TryGetValue(id, out pending))
                return pending;

            bool registeredDefault;
            return Defaults.TryGetValue(id, out registeredDefault) && registeredDefault;
        }

        internal static void SetFavorite(string id, bool isFavorite)
        {
            if (string.IsNullOrWhiteSpace(id))
                return;

            LillyFrameworkModSettings settings = LillyFrameworkMod.EnsureSettings();
            if (settings == null)
            {
                // The Framework mod instance has not been created yet (for
                // example a consumer registered a shortcut very early).
                // Keep the choice in memory and flush it once settings exist.
                PendingChoices[id] = isFavorite;
                return;
            }

            ApplyChoice(settings, id, isFavorite);
            LillyFrameworkMod.SaveSettings();
        }

        internal static void FlushPendingChoices()
        {
            if (PendingChoices.Count == 0)
                return;

            LillyFrameworkModSettings settings = LillyFrameworkMod.EnsureSettings();
            if (settings == null)
                return;

            var pending = new List<KeyValuePair<string, bool>>(PendingChoices);
            PendingChoices.Clear();
            foreach (KeyValuePair<string, bool> choice in pending)
                ApplyChoice(settings, choice.Key, choice.Value);
        }

        private static void ApplyChoice(LillyFrameworkModSettings settings, string id, bool isFavorite)
        {
            if (settings.FavoriteShortcutIds == null)
                settings.FavoriteShortcutIds = new List<string>();
            if (settings.HiddenFavoriteShortcutIds == null)
                settings.HiddenFavoriteShortcutIds = new List<string>();

            settings.FavoriteShortcutIds.Remove(id);
            settings.HiddenFavoriteShortcutIds.Remove(id);
            if (isFavorite)
                settings.FavoriteShortcutIds.Add(id);
            else
                settings.HiddenFavoriteShortcutIds.Add(id);
        }
    }

    /// <summary>RimWorld mod entry point and settings category for Lilly Framework.</summary>
    public sealed class LillyFrameworkMod : Mod
    {
        private static LillyFrameworkModSettings settings;

        /// <summary>
        /// True when CheckboxLabeled controls should render their checkbox before
        /// their label. The fallback keeps the requested default during startup.
        /// </summary>
        internal static bool CheckboxBeforeLabel =>
            settings == null || settings.CheckboxBeforeLabel;

        internal static LillyFrameworkModSettings EnsureSettings()
        {
            if (settings != null)
                return settings;

            LillyFrameworkMod mod = LoadedModManager.GetMod<LillyFrameworkMod>();
            if (mod != null)
                settings = mod.GetSettings<LillyFrameworkModSettings>();

            return settings;
        }

        internal static void SaveSettings()
        {
            LillyFrameworkMod mod = LoadedModManager.GetMod<LillyFrameworkMod>();
            mod?.WriteSettings();
        }

        public LillyFrameworkMod(ModContentPack content) : base(content)
        {
            settings = GetSettings<LillyFrameworkModSettings>();
            LillyFrameworkFavoriteSettings.FlushPendingChoices();
        }

        public override string SettingsCategory()
        {
            return "LillyFramework_ModSettingsCategory".Translate();
        }

        public override void DoSettingsWindowContents(Rect inRect)
        {
            if (settings == null)
                settings = GetSettings<LillyFrameworkModSettings>();

            var listing = new Listing_Standard();
            listing.Begin(inRect);
            listing.CheckboxLabeled(
                "LillyFramework_CheckboxBeforeLabel".Translate(),
                ref settings.CheckboxBeforeLabel,
                "LillyFramework_CheckboxBeforeLabelTooltip".Translate());
            listing.End();

            if (GUI.changed)
                WriteSettings();
        }
    }
}
