using System.Collections.Generic;
using RimWorld;
using Verse;

namespace Lilly.Framework.Bills
{
    /// <summary>
    /// Supplies ordered Bill repeat defaults. Implementations own Def matching and rule priority.
    /// Return recipe-specific rules first; the framework always evaluates all providers' recipe
    /// rules before evaluating any provider's workbench fallback rules.
    /// </summary>
    public interface IBillDefaultsProvider
    {
        IEnumerable<BillDefaultRule> GetRecipeRules(RecipeDef recipe);

        IEnumerable<BillDefaultRule> GetWorkbenchRules(ThingDef workbenchDef);
    }
}
