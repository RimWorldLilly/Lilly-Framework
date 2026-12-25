using HarmonyLib;
using Lilly.Framework.Defs;
using RimWorld;
using Verse;

namespace Lilly.Framework.Patches
{
    [HarmonyPatch(typeof(PawnRenderNodeWorker_Body), nameof(PawnRenderNodeWorker_Body.CanDrawNow))]
    internal static class PawnRenderNodeWorkerBodyPatch
    {
        private static void Postfix(PawnDrawParms parms, ref bool __result)
        {
            if (!__result)
                return;

            Pawn pawn = parms.pawn;
            if (pawn?.apparel?.WornApparel == null)
                return;

            foreach (Apparel apparel in pawn.apparel.WornApparel)
            {
                ThingDef def = apparel?.def;
                if (def?.apparel?.layers == null)
                    continue;

                EquipmentApparelAppearanceExtension policy =
                    def.GetModExtension<EquipmentApparelAppearanceExtension>();
                if (policy?.HideBaseBodyWhenWorn != true)
                    continue;

                foreach (ApparelLayerDef layer in def.apparel.layers)
                {
                    if (layer != ApparelLayerDefOf.Overhead && layer != ApparelLayerDefOf.EyeCover)
                    {
                        __result = false;
                        return;
                    }
                }
            }
        }
    }
}
