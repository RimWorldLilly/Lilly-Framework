using System;
using System.Collections.Generic;
using RimWorld;
using Verse;

namespace Lilly.Framework.Storytellers
{
    /// <summary>
    /// Applies and edits a saved StorytellerCompProperties layout without owning host profile data.
    /// </summary>
    public static class StorytellerComponentLayoutUtility
    {
        /// <summary>
        /// Creates a default layout that refers to every component in the current definition by index.
        /// Store the returned entries in the host's profile and mark its layout as customized.
        /// </summary>
        public static List<StorytellerComponentLayoutEntry> CreateDefaultLayout(StorytellerDef def)
        {
            List<StorytellerComponentLayoutEntry> result =
                new List<StorytellerComponentLayoutEntry>();
            if (def?.comps == null)
                return result;

            for (int i = 0; i < def.comps.Count; i++)
                result.Add(new StorytellerComponentLayoutEntry(i));

            return result;
        }

        /// <summary>
        /// Rebuilds the component list from saved layout entries.
        /// Invalid or missing source entries are skipped and returned as warnings.
        /// Existing source indices always refer to the component list before this method runs.
        /// </summary>
        public static bool TryApplyLayout(
            StorytellerDef def,
            IList<StorytellerComponentLayoutEntry> layout,
            out IReadOnlyList<string> warnings)
        {
            List<string> issues = new List<string>();
            warnings = issues.AsReadOnly();

            if (def == null || layout == null)
                return false;

            List<StorytellerCompProperties> original =
                def.comps == null
                    ? new List<StorytellerCompProperties>()
                    : new List<StorytellerCompProperties>(def.comps);
            List<StorytellerCompProperties> reordered =
                new List<StorytellerCompProperties>();

            foreach (StorytellerComponentLayoutEntry entry in layout)
            {
                if (entry == null)
                    continue;

                if (entry.sourceIndex >= 0)
                {
                    if (entry.sourceIndex < original.Count)
                    {
                        reordered.Add(original[entry.sourceIndex]);
                    }
                    else
                    {
                        issues.Add("Saved storyteller component index no longer exists: "
                            + entry.sourceIndex);
                    }

                    continue;
                }

                if (!StorytellerComponentUtility.TryResolvePropertiesType(
                    entry.typeName, out Type propertiesType))
                {
                    issues.Add("Could not resolve saved storyteller component type: "
                        + (entry.typeName ?? string.Empty));
                    continue;
                }

                if (!StorytellerComponentUtility.TryCreateProperties(
                    propertiesType, out StorytellerCompProperties properties, out string error))
                {
                    issues.Add("Could not create saved storyteller component '"
                        + (entry.typeName ?? string.Empty) + "': " + error);
                    continue;
                }

                reordered.Add(properties);
            }

            def.comps = reordered;
            def.ClearCachedData();
            warnings = issues.AsReadOnly();
            return true;
        }

        /// <summary>
        /// Adds a new component and matching saved layout entry.
        /// The layout must first be initialized with CreateDefaultLayout when needed.
        /// </summary>
        public static bool TryAddComponent(
            StorytellerDef def,
            IList<StorytellerComponentLayoutEntry> layout,
            Type propertiesType,
            out string error)
        {
            error = null;
            if (def == null || layout == null)
            {
                error = "StorytellerDef and component layout are required.";
                return false;
            }

            if (def.comps == null)
                def.comps = new List<StorytellerCompProperties>();

            if (layout.Count != def.comps.Count)
            {
                error = "The saved component layout does not match the current component list. Initialize or reconcile the layout first.";
                return false;
            }

            if (!StorytellerComponentUtility.TryCreateProperties(
                propertiesType, out StorytellerCompProperties properties, out error))
                return false;

            def.comps.Add(properties);
            layout.Add(new StorytellerComponentLayoutEntry(
                -1, StorytellerComponentUtility.GetPersistentTypeName(propertiesType)));
            def.ClearCachedData();
            return true;
        }

        /// <summary>
        /// Removes a component and rebases or deletes component-index field overrides.
        /// </summary>
        public static bool TryRemoveComponent(
            StorytellerDef def,
            IList<StorytellerComponentLayoutEntry> layout,
            IList<StorytellerFieldOverride> fieldOverrides,
            int index,
            out string error)
        {
            error = null;
            if (!HasMatchingLayout(def, layout, out error))
                return false;

            if (index < 0 || index >= def.comps.Count)
            {
                error = "The component index is outside the current component list.";
                return false;
            }

            int oldCount = def.comps.Count;
            def.comps.RemoveAt(index);
            layout.RemoveAt(index);

            Dictionary<int, int> indexMap = new Dictionary<int, int>();
            for (int oldIndex = 0; oldIndex < oldCount; oldIndex++)
            {
                if (oldIndex == index)
                    continue;
                indexMap[oldIndex] = oldIndex < index ? oldIndex : oldIndex - 1;
            }

            RebaseFieldOverrides(fieldOverrides, indexMap);
            def.ClearCachedData();
            return true;
        }

        /// <summary>
        /// Moves a component and rebases its component-index field overrides.
        /// </summary>
        public static bool TryMoveComponent(
            StorytellerDef def,
            IList<StorytellerComponentLayoutEntry> layout,
            IList<StorytellerFieldOverride> fieldOverrides,
            int fromIndex,
            int toIndex,
            out string error)
        {
            error = null;
            if (!HasMatchingLayout(def, layout, out error))
                return false;

            int count = def.comps.Count;
            if (fromIndex < 0 || fromIndex >= count
                || toIndex < 0 || toIndex >= count
                || fromIndex == toIndex)
            {
                error = "The component move indices are invalid.";
                return false;
            }

            StorytellerCompProperties properties = def.comps[fromIndex];
            def.comps.RemoveAt(fromIndex);
            def.comps.Insert(toIndex, properties);

            StorytellerComponentLayoutEntry entry = layout[fromIndex];
            layout.RemoveAt(fromIndex);
            layout.Insert(toIndex, entry);

            Dictionary<int, int> indexMap = new Dictionary<int, int>();
            for (int oldIndex = 0; oldIndex < count; oldIndex++)
            {
                int newIndex = oldIndex;
                if (oldIndex == fromIndex)
                {
                    newIndex = toIndex;
                }
                else if (fromIndex < toIndex
                    && oldIndex > fromIndex
                    && oldIndex <= toIndex)
                {
                    newIndex = oldIndex - 1;
                }
                else if (fromIndex > toIndex
                    && oldIndex >= toIndex
                    && oldIndex < fromIndex)
                {
                    newIndex = oldIndex + 1;
                }

                indexMap[oldIndex] = newIndex;
            }

            RebaseFieldOverrides(fieldOverrides, indexMap);
            def.ClearCachedData();
            return true;
        }

        private static bool HasMatchingLayout(
            StorytellerDef def,
            IList<StorytellerComponentLayoutEntry> layout,
            out string error)
        {
            error = null;
            if (def == null || layout == null)
            {
                error = "StorytellerDef and component layout are required.";
                return false;
            }

            int componentCount = def.comps?.Count ?? 0;
            if (layout.Count != componentCount)
            {
                error = "The saved component layout does not match the current component list.";
                return false;
            }

            if (def.comps == null)
                def.comps = new List<StorytellerCompProperties>();

            return true;
        }

        private static void RebaseFieldOverrides(
            IList<StorytellerFieldOverride> overrides,
            IDictionary<int, int> indexMap)
        {
            if (overrides == null)
                return;

            for (int i = overrides.Count - 1; i >= 0; i--)
            {
                StorytellerFieldOverride item = overrides[i];
                if (item == null || string.IsNullOrEmpty(item.path)
                    || !item.path.StartsWith("comp:", StringComparison.Ordinal))
                {
                    continue;
                }

                string[] parts = item.path.Split(':');
                if (parts.Length != 3 || !int.TryParse(parts[1], out int oldIndex))
                    continue;

                if (!indexMap.TryGetValue(oldIndex, out int newIndex))
                {
                    overrides.RemoveAt(i);
                    continue;
                }

                item.path = "comp:" + newIndex + ":" + parts[2];
            }
        }
    }
}
