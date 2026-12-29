using System.Reflection;
using HarmonyLib;
using Lilly.Framework.UI;
using RimWorld;
using Verse;

namespace Lilly.Framework
{
    [StaticConstructorOnStartup]
    internal static class FrameworkBootstrap
    {
        internal const string HarmonyId = "Lilly.Framework";

        static FrameworkBootstrap()
        {
            new Harmony(HarmonyId).PatchAll(Assembly.GetExecutingAssembly());
            RegisterVanillaModSettingsButton();
        }

        private static void RegisterVanillaModSettingsButton()
        {
            InGameMenuButtonRegistry.RegisterAfter(
                "Options".Translate().ToString(),
                id: "Lilly.Framework.OpenVanillaModSettings",
                label: "ModSettings".Translate().ToString(),
                action: () => Find.WindowStack.Add(new Dialog_Options(OptionCategoryDefOf.Mods)),
                tooltip: "LillyFramework_OpenModOptionsTooltip".Translate().ToString(),
                order: -1000);
        }
    }
}