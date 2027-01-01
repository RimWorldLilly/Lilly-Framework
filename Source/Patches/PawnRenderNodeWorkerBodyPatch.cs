using HarmonyLib;
using Lilly.Framework.Application;
using Lilly.Framework.Defs;
using RimWorld;
using Verse;

namespace Lilly.Framework.Patches
{
    [HarmonyPatch(typeof(PawnRenderNodeWorker_Body), nameof(PawnRenderNodeWorker_Body.CanDrawNow))]
    internal static class PawnRenderNodeWorkerBodyPatch
    {
        private static void Postfix(
            PawnRenderNode node,
            PawnDrawParms parms,
            ref bool __result)
        {
            // Apparel body workers inherit PawnRenderNodeWorker_Body. The policy is
            // intended to hide only the pawn's base-body node, never worn apparel.
            if (!__result || node is PawnRenderNode_Apparel)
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
                    if (!EquipmentApparelLayerUtility.IsHeadAttachedLayer(layer))
                    {
                        __result = false;
                        return;
                    }
                }
            }
        }
    }
}
