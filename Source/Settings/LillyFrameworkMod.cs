using UnityEngine;
using Verse;

namespace Lilly.Framework
{
    /// <summary>Persistent user preferences for Lilly Framework.</summary>
    public sealed class LillyFrameworkModSettings : ModSettings
    {
        // Missing values in older or newly created settings files default to enabled.
        internal bool CheckboxBeforeLabel = true;

        // Legacy Scribe field retained so older settings files load without discarding this value.
        // Head-attached rendering is now owned by Lilly Apparel Layer Manager.

        public override void ExposeData()
        {
            Scribe_Values.Look(
                ref CheckboxBeforeLabel,
                "checkboxBeforeLabel",
                true);
            // The legacy enableCustomHeadAttachedApparelLayers key is intentionally no longer read.
            // The Manager owns the runtime setting and preserves its own settings independently.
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

        public LillyFrameworkMod(ModContentPack content) : base(content)
        {
            settings = GetSettings<LillyFrameworkModSettings>();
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
