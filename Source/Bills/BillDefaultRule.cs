using System;
using RimWorld;

namespace Lilly.Framework.Bills
{
    /// <summary>Repeat mode to apply to a newly created production Bill.</summary>
    public enum BillDefaultMode
    {
        RepeatCount,
        TargetCount,
        Forever
    }

    /// <summary>
    /// An immutable repeat-mode rule. The host owns matching and ordering;
    /// the framework owns applying the selected repeat behavior.
    /// </summary>
    public sealed class BillDefaultRule
    {
        public BillDefaultMode Mode { get; }
        public int Amount { get; }

        public BillDefaultRule(BillDefaultMode mode, int amount = 1)
        {
            if (mode != BillDefaultMode.RepeatCount
                && mode != BillDefaultMode.TargetCount
                && mode != BillDefaultMode.Forever)
            {
                throw new ArgumentOutOfRangeException(nameof(mode), mode,
                    "Unknown Bill default mode.");
            }

            Mode = mode;
            Amount = Math.Min(999999, Math.Max(1, amount));
        }

        /// <summary>
        /// Applies this rule when supported. TargetCount returns false when the recipe
        /// cannot count products, leaving the Bill unchanged so a later rule can be tried.
        /// </summary>
        public bool TryApply(Bill_Production bill)
        {
            if (bill?.recipe == null)
                return false;

            switch (Mode)
            {
                case BillDefaultMode.RepeatCount:
                    bill.repeatMode = BillRepeatModeDefOf.RepeatCount;
                    bill.repeatCount = Amount;
                    return true;

                case BillDefaultMode.TargetCount:
                    if (bill.recipe.WorkerCounter == null
                        || !bill.recipe.WorkerCounter.CanCountProducts(bill))
                    {
                        return false;
                    }

                    bill.repeatMode = BillRepeatModeDefOf.TargetCount;
                    bill.targetCount = Amount;
                    bill.unpauseWhenYouHave = Math.Min(
                        bill.unpauseWhenYouHave,
                        bill.targetCount - 1);
                    return true;

                case BillDefaultMode.Forever:
                    bill.repeatMode = BillRepeatModeDefOf.Forever;
                    return true;

                default:
                    return false;
            }
        }
    }
}
