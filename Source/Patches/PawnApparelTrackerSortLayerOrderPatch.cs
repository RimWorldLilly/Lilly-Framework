using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Lilly.Framework.Defs;
using RimWorld;
using Verse;

namespace Lilly.Framework.Patches
{
    /// <summary>Applies per-ThingDef overrides after RimWorld's normal worn-apparel sort.</summary>
    [HarmonyPatch(typeof(Pawn_ApparelTracker), "SortWornApparelIntoDrawOrder")]
    internal static class PawnApparelTrackerSortLayerOrderPatch
    {
        [HarmonyPostfix]
        private static void Postfix(Pawn_ApparelTracker __instance)
        {
            List<Apparel> wornApparel = __instance?.WornApparel;
            if (wornApparel == null || wornApparel.Count < 2)
                return;

            List<Apparel> sorted = wornApparel.OrderBy(GetEffectiveDrawOrder).ToList();
            if (wornApparel.SequenceEqual(sorted))
                return;

            wornApparel.Clear();
            wornApparel.AddRange(sorted);
        }

        private static int GetEffectiveDrawOrder(Apparel apparel)
        {
            ApparelLayerDef lastLayer = apparel?.def?.apparel?.LastLayer;
            if (lastLayer == null)
                return 0;

            EquipmentApparelLayerDrawOrderExtension extension =
                apparel.def.GetModExtension<EquipmentApparelLayerDrawOrderExtension>();
            EquipmentApparelLayerDrawOrderOverride item = extension?.Overrides?.FirstOrDefault(entry =>
                entry != null && string.Equals(entry.ApparelLayerDefName, lastLayer.defName,
                    StringComparison.Ordinal));
            return item?.DrawOrder ?? lastLayer.drawOrder;
        }
    }
}