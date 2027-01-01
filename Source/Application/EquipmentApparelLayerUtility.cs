using System;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;

namespace Lilly.Framework.Application
{
    /// <summary>
    /// Legacy compatibility classifier. Runtime head-node assignment and configurable
    /// patterns are owned by Lilly Apparel Layer Manager.
    /// </summary>
    public static class EquipmentApparelLayerUtility
    {
        private const string ManagerUtilityTypeName =
            "Lilly.ApparelLayerManager.ApparelLayerRenderUtility";
        private static Func<ApparelLayerDef, bool> managerClassifier;
        private static bool managerClassifierResolved;

        /// <summary>
        /// Compatibility API retained for existing Framework consumers.
        /// When the Manager is loaded, classification is delegated to its public API.
        /// Without the Manager, the historical vanilla/suffix convention remains as fallback.
        /// New integrations should use ApparelLayerRenderUtility from Lilly Apparel Layer Manager.
        /// </summary>
        public static bool IsHeadAttachedLayer(ApparelLayerDef layer)
        {
            if (layer == null)
                return false;

            EnsureManagerClassifier();
            if (managerClassifier != null)
            {
                try
                {
                    return managerClassifier(layer);
                }
                catch (Exception)
                {
                    // Preserve the historical fallback if an optional Manager API cannot be invoked.
                }
            }

            return IsVanillaHeadAttachedLayer(layer)
                || IsLegacyCustomHeadAttachedLayerName(layer.defName);
        }

        private static void EnsureManagerClassifier()
        {
            if (managerClassifierResolved)
                return;

            managerClassifierResolved = true;
            try
            {
                Type managerType = AccessTools.TypeByName(ManagerUtilityTypeName);
                MethodInfo managerMethod = managerType == null
                    ? null
                    : AccessTools.Method(managerType, "IsHeadAttachedLayer", new[] { typeof(ApparelLayerDef) });
                if (managerMethod != null)
                    managerClassifier = (Func<ApparelLayerDef, bool>)managerMethod.CreateDelegate(
                        typeof(Func<ApparelLayerDef, bool>));
            }
            catch (Exception)
            {
                // The Manager remains optional to Framework-only installations.
                managerClassifier = null;
            }
        }

        private static bool IsVanillaHeadAttachedLayer(ApparelLayerDef layer)
        {
            return layer == ApparelLayerDefOf.Overhead
                || layer == ApparelLayerDefOf.EyeCover;
        }

        private static bool IsLegacyCustomHeadAttachedLayerName(string defName)
        {
            return !string.IsNullOrEmpty(defName)
                && (defName.EndsWith("_Overhead", StringComparison.OrdinalIgnoreCase)
                    || defName.EndsWith("_EyeCover", StringComparison.OrdinalIgnoreCase));
        }
    }
}
