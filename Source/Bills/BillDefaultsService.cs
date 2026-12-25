using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Lilly.Framework.Core;
using RimWorld;
using Verse;

namespace Lilly.Framework.Bills
{
    /// <summary>
    /// Registers host-owned Bill default providers and applies their rules to newly created
    /// production Bills. UI and persistence are intentionally outside this service.
    /// </summary>
    public static class BillDefaultsService
    {
        private sealed class PendingMarker { }

        private static readonly object ProviderLock = new object();
        private static readonly List<IBillDefaultsProvider> Providers =
            new List<IBillDefaultsProvider>();
        private static readonly ConditionalWeakTable<Bill, PendingMarker> PendingBills =
            new ConditionalWeakTable<Bill, PendingMarker>();

        /// <summary>
        /// Registers a provider once. Providers are evaluated in registration order.
        /// </summary>
        public static void RegisterProvider(IBillDefaultsProvider provider)
        {
            if (provider == null)
                throw new ArgumentNullException(nameof(provider));

            lock (ProviderLock)
            {
                if (!Providers.Any(existing => ReferenceEquals(existing, provider)))
                    Providers.Add(provider);
            }
        }

        /// <summary>
        /// Removes a previously registered provider.
        /// </summary>
        public static bool UnregisterProvider(IBillDefaultsProvider provider)
        {
            if (provider == null)
                return false;

            lock (ProviderLock)
            {
                int index = Providers.FindIndex(existing => ReferenceEquals(existing, provider));
                if (index < 0)
                    return false;

                Providers.RemoveAt(index);
                return true;
            }
        }

        /// <summary>
        /// Applies recipe-specific rules first, then workbench fallback rules.
        /// Returns true only when one rule was successfully applied.
        /// </summary>
        public static bool ApplyToNewBill(ThingDef workbenchDef, Bill_Production bill)
        {
            if (bill?.recipe == null)
                return false;

            List<IBillDefaultsProvider> providers;
            lock (ProviderLock)
                providers = Providers.ToList();

            RecipeDef recipe = bill.recipe;

            // Recipe-specific rules from every provider have global priority over workbench rules.
            foreach (IBillDefaultsProvider provider in providers)
            {
                List<BillDefaultRule> rules = ReadRules(
                    provider,
                    () => provider.GetRecipeRules(recipe),
                    "Read recipe Bill defaults",
                    recipe);

                foreach (BillDefaultRule rule in rules)
                {
                    if (rule != null && rule.TryApply(bill))
                        return true;
                }
            }

            if (workbenchDef == null)
                return false;

            foreach (IBillDefaultsProvider provider in providers)
            {
                List<BillDefaultRule> rules = ReadRules(
                    provider,
                    () => provider.GetWorkbenchRules(workbenchDef),
                    "Read workbench Bill defaults",
                    workbenchDef);

                foreach (BillDefaultRule rule in rules)
                {
                    if (rule != null && rule.TryApply(bill))
                        return true;
                }
            }

            return false;
        }

        internal static void MarkPending(Bill bill)
        {
            if (bill == null)
                return;

            PendingBills.GetValue(bill, _ => new PendingMarker());
        }

        internal static void ApplyIfPending(BillStack stack, Bill bill)
        {
            if (bill == null || !PendingBills.Remove(bill))
                return;

            if (!(bill is Bill_Production production) || stack == null)
                return;

            Thing giver = stack.billGiver as Thing;
            if (giver == null)
                return;

            ApplyToNewBill(giver.def, production);
        }

        private static List<BillDefaultRule> ReadRules(
            IBillDefaultsProvider provider,
            Func<IEnumerable<BillDefaultRule>> getRules,
            string operation,
            object subject)
        {
            List<BillDefaultRule> result;
            SafeExecutionUtility.TryRun(
                operation + " from " + provider.GetType().FullName,
                () => (getRules() ?? Enumerable.Empty<BillDefaultRule>())
                    .Where(rule => rule != null)
                    .ToList(),
                out result,
                fallback: new List<BillDefaultRule>(),
                subject: subject,
                logSource: "Lilly Framework Bill Defaults");

            return result ?? new List<BillDefaultRule>();
        }
    }
}
