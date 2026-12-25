using Verse;

namespace Lilly.Framework.Core
{
    /// <summary>
    /// Creates an independent ThingFilter with the same allowance configuration.
    /// </summary>
    public static class ThingFilterCloneUtility
    {
        /// <summary>
        /// Copies all allowance settings through RimWorld's native CopyAllowancesFrom API.
        /// The source settings-changed callback is intentionally not shared with the clone.
        /// </summary>
        public static ThingFilter Clone(ThingFilter source)
        {
            if (source == null)
                return null;

            ThingFilter clone = new ThingFilter();
            clone.CopyAllowancesFrom(source);
            return clone;
        }
    }
}
