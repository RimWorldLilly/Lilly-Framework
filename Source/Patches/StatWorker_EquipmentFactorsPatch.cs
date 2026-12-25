using HarmonyLib;
using Lilly.Framework.Defs;
using RimWorld;
using Verse;

namespace Lilly.Framework.Patches
{
    /// <summary>Applies framework stat factors to worn apparel and a pawn's primary weapon.</summary>
    [HarmonyPatch(typeof(StatWorker), nameof(StatWorker.GetValueUnfinalized))]
    internal static class StatWorker_EquipmentFactorsPatch
    {
        [HarmonyPostfix]
        private static void Postfix(StatRequest req, StatDef ___stat, ref float __result)
        {
            Pawn pawn = req.Pawn;
            if (pawn == null || ___stat == null)
                return;
            if (__result < 0f && !___stat.applyFactorsIfNegative)
                return;

            if (pawn.apparel?.WornApparel != null)
            {
                foreach (Apparel apparel in pawn.apparel.WornApparel)
                    ApplyFactor(apparel?.def, ___stat, ref __result);
            }

            ApplyFactor(pawn.equipment?.Primary?.def, ___stat, ref __result);
        }

        private static void ApplyFactor(ThingDef def, StatDef stat, ref float value)
        {
            EquipmentStatFactorsExtension extension =
                def?.GetModExtension<EquipmentStatFactorsExtension>();
            if (extension?.StatFactors == null)
                return;

            foreach (StatModifier modifier in extension.StatFactors)
            {
                if (modifier != null && modifier.stat == stat)
                    value *= modifier.value;
            }
        }
    }
}