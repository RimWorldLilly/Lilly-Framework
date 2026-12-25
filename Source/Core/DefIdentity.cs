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
        /// Resolves a saved key only when it identifies exactly one loaded Def.
        /// A legacy DefName-only value that matches multiple mods is considered ambiguous
        /// and returns null instead of selecting an arbitrary Def.
        /// </summary>
        public static TDef Resolve<TDef>(IEnumerable<TDef> loadedDefs, string savedKey)
            where TDef : Def
        {
            IReadOnlyList<TDef> matches = ResolveAll(loadedDefs, savedKey);
            return matches.Count == 1 ? matches[0] : null;
        }

        /// <summary>
        /// Resolves a canonical PackageId|DefName key to its exact loaded Def.
        /// Legacy DefName-only values return every loaded Def with that name, ordered by identity.
        /// </summary>
        public static IReadOnlyList<TDef> ResolveAll<TDef>(
            IEnumerable<TDef> loadedDefs,
            string savedKey)
            where TDef : Def
        {
            if (loadedDefs == null || string.IsNullOrWhiteSpace(savedKey))
                return new List<TDef>().AsReadOnly();

            string key = savedKey.Trim();
            bool isQualified = key.IndexOf(KeySeparator, StringComparison.Ordinal) >= 0;
            if (isQualified)
                key = NormalizeCanonicalKey(key);

            List<TDef> matches = loadedDefs
                .Where(def => def != null && (isQualified
                    ? string.Equals(GetKey(def), key, StringComparison.Ordinal)
                    : string.Equals(def.defName, key, StringComparison.Ordinal)))
                .OrderBy(GetKey, StringComparer.Ordinal)
                .ToList();

            return matches.AsReadOnly();
        }

        private static string NormalizeCanonicalKey(string key)
        {
            int separatorIndex = key.IndexOf(KeySeparator, StringComparison.Ordinal);
            if (separatorIndex < 0)
                return key;

            string packageId = key.Substring(0, separatorIndex).Trim();
            if (string.IsNullOrWhiteSpace(packageId))
                packageId = "core";

            string defName = key.Substring(separatorIndex + KeySeparator.Length);
            return packageId.ToLowerInvariant() + KeySeparator + defName;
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
