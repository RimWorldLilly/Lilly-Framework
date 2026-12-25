using HarmonyLib;
using Lilly.Framework.Bills;
using RimWorld;

namespace Lilly.Framework.Patches
{
    /// <summary>Marks only Bills created through RimWorld's standard new-Bill factory.</summary>
    [HarmonyPatch(typeof(BillUtility), nameof(BillUtility.MakeNewBill))]
    internal static class BillUtility_MakeNewBill_BillDefaultsPatch
    {
        [HarmonyPostfix]
        private static void Postfix(Bill __result)
        {
            BillDefaultsService.MarkPending(__result);
        }
    }

    /// <summary>Applies registered defaults once when a marked Bill enters a BillStack.</summary>
    [HarmonyPatch(typeof(BillStack), nameof(BillStack.AddBill))]
    internal static class BillStack_AddBill_BillDefaultsPatch
    {
        [HarmonyPrefix]
        private static void Prefix(BillStack __instance, Bill bill)
        {
            BillDefaultsService.ApplyIfPending(__instance, bill);
        }
    }
}
