using UnityEngine;
using Verse;

namespace Lilly.Framework
{
    /// <summary>Persistent user preferences for Lilly Framework.</summary>
    public sealed class LillyFrameworkModSettings : ModSettings
    {
        // Missing values in older or newly created settings files default to enabled.
        internal bool CheckboxBeforeLabel = true;
        internal bool EnableCustomHeadAttachedApparelLayers = true;

        public override void ExposeData()
        {
            Scribe_Values.Look(
                ref CheckboxBeforeLabel,
                "checkboxBeforeLabel",
                true);
            Scribe_Values.Look(
                ref EnableCustomHeadAttachedApparelLayers,
                "enableCustomHeadAttachedApparelLayers",
                true);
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

        /// <summary>Controls custom *_Overhead / *_EyeCover rendering redirection.</summary>
        internal static bool CustomHeadAttachedApparelLayersEnabled =>
            settings == null || settings.EnableCustomHeadAttachedApparelLayers;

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
            listing.CheckboxLabeled(
                "LillyFramework_EnableCustomHeadAttachedApparelLayers".Translate(),
                ref settings.EnableCustomHeadAttachedApparelLayers,
                "LillyFramework_EnableCustomHeadAttachedApparelLayersTooltip".Translate());
            listing.End();

            if (GUI.changed)
                WriteSettings();
        }
    }
}
