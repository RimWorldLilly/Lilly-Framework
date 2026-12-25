using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace Lilly.Framework.Transport
{
    /// <summary>
    /// Which transferables are affected by a bulk selection operation.
    /// Items means all non-pawn transferables.
    /// </summary>
    public enum TransferableSelectionKind
    {
        All,
        Pawns,
        Items
    }

    /// <summary>
    /// Reusable selection operations for transport and cargo TransferableOneWay lists.
    /// The caller owns UI, sorting, dialog integration, and capacity measurement.
    /// </summary>
    public static class TransferableSelectionUtility
    {
        /// <summary>
        /// Adjusts matching transferables to their maximum transferable count.
        /// </summary>
        public static void SelectMaximum(
            IEnumerable<TransferableOneWay> transferables,
            TransferableSelectionKind kind = TransferableSelectionKind.All)
        {
            if (kind != TransferableSelectionKind.All
                && kind != TransferableSelectionKind.Pawns
                && kind != TransferableSelectionKind.Items)
            {
                throw new ArgumentOutOfRangeException(nameof(kind), kind,
                    "Unknown transferable selection kind.");
            }

            foreach (TransferableOneWay transferable in
                transferables ?? Enumerable.Empty<TransferableOneWay>())
            {
                if (transferable?.ThingDef == null)
                    continue;

                bool isPawn = IsPawn(transferable);
                if (kind == TransferableSelectionKind.Pawns && !isPawn)
                    continue;
                if (kind == TransferableSelectionKind.Items && isPawn)
                    continue;

                AdjustIfChanged(transferable, Math.Max(0, transferable.GetMaximumToTransfer()));
            }
        }

        /// <summary>
        /// Selects up to the requested number of pawns in the supplied sequence order.
        /// Non-pawn transferables are left unchanged; all pawn rows after the limit are set to zero.
        /// Sort the sequence before calling when a specific pawn priority is required.
        /// </summary>
        public static void SelectPawnCount(
            IEnumerable<TransferableOneWay> transferables,
            int requestedPawnCount)
        {
            int remaining = Math.Max(0, requestedPawnCount);

            foreach (TransferableOneWay transferable in
                transferables ?? Enumerable.Empty<TransferableOneWay>())
            {
                if (!IsPawn(transferable))
                    continue;

                int maximum = Math.Max(0, transferable.GetMaximumToTransfer());
                int selected = Math.Min(remaining, maximum);
                AdjustIfChanged(transferable, selected);
                remaining -= selected;
            }
        }

        /// <summary>
        /// Increases non-pawn selections, in the supplied sequence order, up to the available mass
        /// capacity using binary search. Existing selections are never reduced.
        /// </summary>
        /// <param name="transferables">The caller-sorted transferables to process.</param>
        /// <param name="maxMass">Maximum allowed total mass.</param>
        /// <param name="reserveMass">Mass margin to keep unused.</param>
        /// <param name="massUsage">Returns total cargo mass for the current selections.</param>
        public static void FillItemsToMassCapacity(
            IEnumerable<TransferableOneWay> transferables,
            float maxMass,
            float reserveMass,
            Func<float> massUsage)
        {
            if (massUsage == null)
                throw new ArgumentNullException(nameof(massUsage));
            if (float.IsNaN(maxMass) || maxMass <= 0f)
                return;

            float safeReserve = float.IsNaN(reserveMass) || reserveMass < 0f
                ? 0f
                : reserveMass;
            float usableMass = maxMass - safeReserve;
            if (float.IsNaN(usableMass) || usableMass <= 0f)
                return;

            foreach (TransferableOneWay transferable in
                transferables ?? Enumerable.Empty<TransferableOneWay>())
            {
                if (transferable?.ThingDef == null || IsPawn(transferable))
                    continue;

                int originalCount = Math.Max(0, transferable.CountToTransfer);
                int maximumCount = Math.Max(originalCount, transferable.GetMaximumToTransfer());
                if (maximumCount <= originalCount)
                    continue;

                int low = originalCount;
                int high = maximumCount;
                int best = originalCount;

                try
                {
                    while (low <= high)
                    {
                        int middle = low + (high - low) / 2;
                        transferable.AdjustTo(middle);

                        float currentMass = massUsage();
                        if (!float.IsNaN(currentMass) && currentMass <= usableMass)
                        {
                            best = middle;
                            low = middle + 1;
                        }
                        else
                        {
                            high = middle - 1;
                        }
                    }
                }
                catch
                {
                    // Do not leave the currently tested row at an arbitrary midpoint.
                    transferable.AdjustTo(originalCount);
                    throw;
                }

                AdjustIfChanged(transferable, best);
            }
        }

        private static bool IsPawn(TransferableOneWay transferable)
        {
            return transferable?.ThingDef?.category == ThingCategory.Pawn;
        }

        private static void AdjustIfChanged(TransferableOneWay transferable, int count)
        {
            if (transferable != null && transferable.CountToTransfer != count)
                transferable.AdjustTo(count);
        }
    }
}
