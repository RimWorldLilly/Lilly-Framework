using System;
using RimWorld;
using Verse;

namespace Lilly.Framework.Application
{
    /// <summary>
    /// Classifies vanilla and convention-based apparel layers that attach to a pawn's head render node.
    /// </summary>
    public static class EquipmentApparelLayerUtility
    {
        /// <summary>
        /// Returns true for vanilla Overhead/EyeCover layers and custom layers whose DefName
        /// ends with "_Overhead" or "_EyeCover". This classification is independent of the
        /// Framework rendering toggle so consumer mods can use it for stable UI/domain rules.
        /// </summary>
        public static bool IsHeadAttachedLayer(ApparelLayerDef layer)
        {
            if (layer == null)
                return false;

            return IsVanillaHeadAttachedLayer(layer)
                || IsCustomHeadAttachedLayerName(layer.defName);
        }

        /// <summary>
        /// Runtime predicate used by the Framework render patch. Vanilla behavior is always
        /// preserved; custom suffix handling follows the user-facing Framework setting.
        /// </summary>
        internal static bool IsHeadAttachedLayerForRendering(ApparelLayerDef layer)
        {
            if (layer == null)
                return false;

            return IsVanillaHeadAttachedLayer(layer)
                || (LillyFrameworkMod.CustomHeadAttachedApparelLayersEnabled
                    && IsCustomHeadAttachedLayerName(layer.defName));
        }

        private static bool IsVanillaHeadAttachedLayer(ApparelLayerDef layer)
        {
            return layer == ApparelLayerDefOf.Overhead
                || layer == ApparelLayerDefOf.EyeCover;
        }

        private static bool IsCustomHeadAttachedLayerName(string defName)
        {
            return !string.IsNullOrEmpty(defName)
                && (defName.EndsWith("_Overhead", StringComparison.OrdinalIgnoreCase)
                    || defName.EndsWith("_EyeCover", StringComparison.OrdinalIgnoreCase));
        }
    }
}
