using System;
using System.Collections.Generic;
using System.Linq;
using Verse;

namespace Lilly.Framework.Core
{
    /// <summary>
    /// Creates stable keys for RimWorld Def references and migrates older defName-only selections.
    /// </summary>
    public static class DefIdentity
    {
        /// <summary>
        /// Separator used by canonical keys: normalized PackageId, followed by DefName.
        /// </summary>
        public const string KeySeparator = "|";

        /// <summary>
        /// Gets a stable identity in the form "packageid|DefName".
        /// Defs without a content-pack PackageId use "core".
        /// </summary>
        public static string GetKey(Def def)
        {
            if (def == null)
                return string.Empty;

            string packageId = def.modContentPack?.PackageId;
            if (string.IsNullOrWhiteSpace(packageId))
                packageId = "core";

            return packageId.Trim().ToLowerInvariant() + KeySeparator + (def.defName ?? string.Empty);
        }

        /// <summary>
        /// Checks both the canonical PackageId|DefName key and a legacy DefName-only value.
        /// </summary>
        public static bool Matches(IEnumerable<string> savedKeys, Def def)
        {
            if (savedKeys == null || def == null)
                return false;

            string key = GetKey(def);
            string legacyName = def.defName;
            return savedKeys.Any(value =>
                string.Equals(value, key, StringComparison.Ordinal)
                || string.Equals(value, legacyName, StringComparison.Ordinal));
        }

        /// <summary>
        /// Replaces legacy DefName-only values with canonical keys for every currently loaded
        /// Def sharing that name. Unmatched legacy values are retained so temporarily unavailable
        /// Defs are not silently discarded.
        /// </summary>
        /// <returns>The number of legacy values migrated.</returns>
        public static int MigrateLegacyKeys(ISet<string> selectedKeys, IEnumerable<Def> loadedDefs)
        {
            if (selectedKeys == null || loadedDefs == null)
                return 0;

            List<Def> defs = loadedDefs.Where(def => def != null).ToList();
            List<string> legacyKeys = selectedKeys
                .Where(key => !string.IsNullOrWhiteSpace(key) && !key.Contains(KeySeparator))
                .ToList();

            int migratedCount = 0;
            foreach (string legacyKey in legacyKeys)
            {
                List<Def> matches = defs
                    .Where(def => string.Equals(def.defName, legacyKey, StringComparison.Ordinal))
                    .ToList();

                if (matches.Count == 0)
                    continue;

                selectedKeys.Remove(legacyKey);
                foreach (Def def in matches)
                    selectedKeys.Add(GetKey(def));

                migratedCount++;
            }

            return migratedCount;
        }
    }
}
