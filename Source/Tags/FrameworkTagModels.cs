using System;
using System.Collections.Generic;
using System.Linq;
using Verse;

namespace Lilly.Framework.Tags
{
    /// <summary>
    /// A user-defined tag. Assignments must store Id, never Name.
    /// </summary>
    public sealed class FrameworkTagDefinition : IExposable
    {
        public string Id;
        public string Name;
        public string ColorHex;
        public int Order;
        public bool IsSystem;
        public List<FrameworkTagFolderDefinition> Folders = new List<FrameworkTagFolderDefinition>();

        public FrameworkTagDefinition()
        {
            Id = Guid.NewGuid().ToString("N");
            Name = string.Empty;
            ColorHex = FrameworkTagColorUtility.DefaultColorHex;
        }

        public FrameworkTagDefinition(string name, string colorHex = null)
            : this()
        {
            Name = string.IsNullOrWhiteSpace(name) ? string.Empty : name.Trim();
            if (FrameworkTagColorUtility.TryNormalizeHex(colorHex, out string normalized))
                ColorHex = normalized;
        }

        public void ExposeData()
        {
            Scribe_Values.Look(ref Id, "id");
            Scribe_Values.Look(ref Name, "name", string.Empty);
            Scribe_Values.Look(ref ColorHex, "colorHex", FrameworkTagColorUtility.DefaultColorHex);
            Scribe_Values.Look(ref Order, "order", 0);
            Scribe_Values.Look(ref IsSystem, "isSystem", false);
            Scribe_Collections.Look(ref Folders, "folders", LookMode.Deep);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
                EnsureDefaults();
        }

        public void EnsureDefaults()
        {
            if (string.IsNullOrWhiteSpace(Id))
                Id = Guid.NewGuid().ToString("N");
            Name = string.IsNullOrWhiteSpace(Name) ? "Tag" : Name.Trim();
            if (!FrameworkTagColorUtility.TryNormalizeHex(ColorHex, out string normalized))
                normalized = FrameworkTagColorUtility.DefaultColorHex;
            ColorHex = normalized;
            if (string.Equals(Id, FrameworkTagLibrary.UntaggedTagId, StringComparison.Ordinal))
                IsSystem = true;
            FrameworkTagFolderUtility.EnsureDefaults(this);
        }
    }

    /// <summary>
    /// Consumer-owned tag definitions. Store this object in the consumer's own
    /// ModSettings or GameComponent; the Framework does not choose a storage scope.
    /// </summary>
    public sealed class FrameworkTagLibrary : IExposable
    {
        public const string UntaggedTagId = "untagged";

        public List<FrameworkTagDefinition> Tags = new List<FrameworkTagDefinition>();

        [NonSerialized]
        private Dictionary<string, FrameworkTagDefinition> tagsById;

        public FrameworkTagDefinition Find(string tagId)
        {
            if (string.IsNullOrWhiteSpace(tagId) || Tags == null)
                return null;

            EnsureTagLookup();
            return tagsById.TryGetValue(tagId, out FrameworkTagDefinition tag) ? tag : null;
        }

        private void EnsureTagLookup()
        {
            if (tagsById != null)
                return;

            tagsById = new Dictionary<string, FrameworkTagDefinition>(StringComparer.Ordinal);
            if (Tags == null)
                return;

            foreach (FrameworkTagDefinition tag in Tags)
            {
                if (tag != null && !string.IsNullOrWhiteSpace(tag.Id)
                    && !tagsById.ContainsKey(tag.Id))
                    tagsById.Add(tag.Id, tag);
            }
        }

        private void RebuildTagLookup()
        {
            tagsById = null;
            EnsureTagLookup();
        }

        public IReadOnlyList<FrameworkTagDefinition> GetOrderedTags()
        {
            return GetOrderedTags(true);
        }

        public IReadOnlyList<FrameworkTagDefinition> GetOrderedTags(bool includeSystemTags)
        {
            if (Tags == null)
                return Array.Empty<FrameworkTagDefinition>();
            return Tags.Where(tag => tag != null && (includeSystemTags || !tag.IsSystem))
                .OrderBy(tag => tag.Order)
                .ThenBy(tag => tag.Name, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        public bool TryCreateOrGet(
            string name,
            out FrameworkTagDefinition tag,
            out bool created,
            string colorHex = null)
        {
            tag = null;
            created = false;
            string normalizedName = string.IsNullOrWhiteSpace(name) ? string.Empty : name.Trim();
            if (normalizedName.Length == 0)
                return false;

            EnsureDefaults();
            tag = Tags.FirstOrDefault(item =>
                !item.IsSystem && string.Equals(
                    item.Name, normalizedName, StringComparison.OrdinalIgnoreCase));
            if (tag != null)
                return true;

            if (!TryCreate(normalizedName, out tag, colorHex))
                return false;
            created = true;
            return true;
        }

        public FrameworkTagDefinition EnsureUntaggedTag(string displayName)
        {
            EnsureDefaults();
            FrameworkTagDefinition tag = Find(UntaggedTagId);
            if (tag == null)
            {
                tag = new FrameworkTagDefinition(
                    string.IsNullOrWhiteSpace(displayName) ? "Untagged" : displayName.Trim())
                {
                    Id = UntaggedTagId,
                    IsSystem = true,
                    Order = 0
                };
                tag.Folders.Clear();
                Tags.Insert(0, tag);
            }
            else
            {
                tag.IsSystem = true;
                if (!string.IsNullOrWhiteSpace(displayName))
                    tag.Name = displayName.Trim();
                tag.Folders.Clear();
                Tags.Remove(tag);
                Tags.Insert(0, tag);
            }
            NormalizeOrder();
            RebuildTagLookup();
            return tag;
        }

        public bool TryCreate(string name, out FrameworkTagDefinition created, string colorHex = null)
        {
            created = null;
            EnsureDefaults();
            string normalizedName = string.IsNullOrWhiteSpace(name) ? string.Empty : name.Trim();
            if (normalizedName.Length == 0 || ContainsName(normalizedName, null))
                return false;

            string normalizedColor = FrameworkTagColorUtility.TryNormalizeHex(colorHex, out string parsed)
                ? parsed
                : FrameworkTagColorUtility.DefaultColorHex;
            created = new FrameworkTagDefinition(normalizedName, normalizedColor)
            {
                Order = Tags.Count
            };
            created.EnsureDefaults();
            Tags.Add(created);
            EnsureTagLookup();
            tagsById[created.Id] = created;
            return true;
        }

        public bool TryRename(string tagId, string newName)
        {
            EnsureDefaults();
            FrameworkTagDefinition tag = Find(tagId);
            string normalizedName = string.IsNullOrWhiteSpace(newName) ? string.Empty : newName.Trim();
            if (tag == null || tag.IsSystem || normalizedName.Length == 0
                || ContainsName(normalizedName, tagId))
                return false;

            tag.Name = normalizedName;
            return true;
        }

        public bool TrySetColor(string tagId, string colorHex)
        {
            EnsureDefaults();
            FrameworkTagDefinition tag = Find(tagId);
            if (tag == null || tag.IsSystem
                || !FrameworkTagColorUtility.TryNormalizeHex(colorHex, out string normalized))
                return false;

            tag.ColorHex = normalized;
            return true;
        }

        public bool Move(string tagId, int targetIndex)
        {
            EnsureDefaults();
            int currentIndex = Tags.FindIndex(tag =>
                string.Equals(tag.Id, tagId, StringComparison.Ordinal));
            if (currentIndex < 0 || Tags[currentIndex].IsSystem)
                return false;

            int minimumIndex = Tags.Any(item => item.IsSystem) ? 1 : 0;
            int boundedIndex = Math.Max(minimumIndex, Math.Min(Tags.Count - 1, targetIndex));
            if (currentIndex == boundedIndex)
                return false;

            FrameworkTagDefinition tag = Tags[currentIndex];
            Tags.RemoveAt(currentIndex);
            Tags.Insert(boundedIndex, tag);
            NormalizeOrder();
            return true;
        }

        public bool Remove(string tagId)
        {
            EnsureDefaults();
            if (Find(tagId)?.IsSystem == true)
                return false;

            int removed = Tags.RemoveAll(tag =>
                string.Equals(tag.Id, tagId, StringComparison.Ordinal));
            NormalizeOrder();
            if (removed > 0)
                RebuildTagLookup();
            return removed > 0;
        }

        public void EnsureDefaults()
        {
            Tags ??= new List<FrameworkTagDefinition>();
            Tags.RemoveAll(tag => tag == null);
            foreach (FrameworkTagDefinition tag in Tags)
                tag.EnsureDefaults();

            var seenIds = new HashSet<string>(StringComparer.Ordinal);
            // Preserve the first definition for a duplicate ID. Reassigning a duplicate
            // ID could make existing target associations ambiguous or detach them.
            Tags.RemoveAll(tag => !seenIds.Add(tag.Id));
            NormalizeOrder();
            RebuildTagLookup();
        }

        public void ExposeData()
        {
            Scribe_Collections.Look(ref Tags, "tags", LookMode.Deep);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
                EnsureDefaults();
        }

        private bool ContainsName(string name, string exceptTagId)
        {
            return Tags.Any(tag =>
                !string.Equals(tag.Id, exceptTagId, StringComparison.Ordinal)
                && string.Equals(tag.Name, name, StringComparison.OrdinalIgnoreCase));
        }

        private void NormalizeOrder()
        {
            for (int i = 0; i < Tags.Count; i++)
                Tags[i].Order = i;
        }
    }

    /// <summary>
    /// Tag IDs attached to one consumer-defined target key.
    /// </summary>
    public sealed class FrameworkTagAssignment : IExposable
    {
        public string TargetKey;
        public List<string> TagIds = new List<string>();

        public FrameworkTagAssignment() { }

        public FrameworkTagAssignment(string targetKey)
        {
            TargetKey = targetKey ?? string.Empty;
        }

        public void ExposeData()
        {
            Scribe_Values.Look(ref TargetKey, "targetKey", string.Empty);
            Scribe_Collections.Look(ref TagIds, "tagIds", LookMode.Value);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
                EnsureDefaults();
        }

        public void EnsureDefaults()
        {
            TargetKey ??= string.Empty;
            TagIds ??= new List<string>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            TagIds.RemoveAll(id => string.IsNullOrWhiteSpace(id) || !seen.Add(id));
        }
    }

    /// <summary>
    /// Consumer-owned target-to-tag associations. Unknown tag IDs are retained so a
    /// temporarily unavailable tag definition does not erase saved associations.
    /// Target keys are compared case-insensitively; tag IDs are ordinal.
    /// </summary>
    public sealed class FrameworkTagAssignments : IExposable
    {
        public List<FrameworkTagAssignment> Items = new List<FrameworkTagAssignment>();

        [NonSerialized]
        private Dictionary<string, FrameworkTagAssignment> assignmentsByTarget;

        private void EnsureTargetLookup()
        {
            if (assignmentsByTarget != null)
                return;

            assignmentsByTarget = new Dictionary<string, FrameworkTagAssignment>(
                StringComparer.OrdinalIgnoreCase);
            if (Items == null)
                return;

            foreach (FrameworkTagAssignment assignment in Items)
            {
                if (assignment != null && !string.IsNullOrWhiteSpace(assignment.TargetKey)
                    && !assignmentsByTarget.ContainsKey(assignment.TargetKey))
                    assignmentsByTarget.Add(assignment.TargetKey, assignment);
            }
        }

        private void RebuildTargetLookup()
        {
            assignmentsByTarget = null;
            EnsureTargetLookup();
        }

        public bool IsAssigned(string targetKey, string tagId)
        {
            if (string.IsNullOrWhiteSpace(targetKey) || string.IsNullOrWhiteSpace(tagId))
                return false;
            if (string.Equals(tagId, FrameworkTagLibrary.UntaggedTagId, StringComparison.Ordinal))
                return GetTagIds(targetKey).Count == 0;

            FrameworkTagAssignment assignment = FindTargetWithoutEnsure(targetKey);
            return assignment != null
                && assignment.TagIds != null
                && assignment.TagIds.Contains(tagId, StringComparer.Ordinal);
        }

        public IReadOnlyList<string> GetTagIds(string targetKey)
        {
            if (string.IsNullOrWhiteSpace(targetKey))
                return Array.Empty<string>();

            FrameworkTagAssignment assignment = FindTargetWithoutEnsure(targetKey);
            return assignment == null || assignment.TagIds == null
                ? (IReadOnlyList<string>)Array.Empty<string>()
                : assignment.TagIds.ToArray();
        }

        public IReadOnlyList<string> GetTargetKeys(string tagId)
        {
            if (string.IsNullOrWhiteSpace(tagId) || Items == null)
                return Array.Empty<string>();

            return Items.Where(item => item != null && item.TagIds != null
                    && item.TagIds.Contains(tagId, StringComparer.Ordinal))
                .Select(item => item.TargetKey)
                .Where(key => !string.IsNullOrWhiteSpace(key))
                .ToList();
        }

        public int CountAssigned(IEnumerable<string> targetKeys, string tagId)
        {
            if (string.IsNullOrWhiteSpace(tagId) || targetKeys == null)
                return 0;

            List<string> targets = targetKeys
                .Where(key => !string.IsNullOrWhiteSpace(key))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
            if (targets.Count == 0)
                return 0;

            if (string.Equals(tagId, FrameworkTagLibrary.UntaggedTagId, StringComparison.Ordinal))
                return targets.Count(key => GetTagIds(key).Count == 0);
            if (Items == null)
                return 0;

            var targetSet = new HashSet<string>(targets, StringComparer.OrdinalIgnoreCase);
            return Items.Count(item => item != null
                && targetSet.Contains(item.TargetKey)
                && item.TagIds != null
                && item.TagIds.Contains(tagId, StringComparer.Ordinal));
        }

        public FrameworkTagAssignmentState GetAssignmentState(
            IEnumerable<string> targetKeys,
            string tagId)
        {
            List<string> targets = (targetKeys ?? Enumerable.Empty<string>())
                .Where(key => !string.IsNullOrWhiteSpace(key))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
            if (targets.Count == 0)
                return FrameworkTagAssignmentState.None;

            int count = CountAssigned(targets, tagId);
            if (count == 0)
                return FrameworkTagAssignmentState.None;
            return count == targets.Count
                ? FrameworkTagAssignmentState.All
                : FrameworkTagAssignmentState.Partial;
        }

        public IReadOnlyList<string> GetUnassignedTargetKeys(IEnumerable<string> targetKeys)
        {
            return (targetKeys ?? Enumerable.Empty<string>())
                .Where(key => !string.IsNullOrWhiteSpace(key))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Where(key => GetTagIds(key).Count == 0)
                .ToList();
        }

        public bool SetAssigned(string targetKey, string tagId, bool assigned)
        {
            if (string.IsNullOrWhiteSpace(targetKey) || string.IsNullOrWhiteSpace(tagId))
                return false;
            if (string.Equals(tagId, FrameworkTagLibrary.UntaggedTagId, StringComparison.Ordinal))
                return assigned && ClearTags(new[] { targetKey }) > 0;

            EnsureDefaults();
            FrameworkTagAssignment assignment = FindTargetWithoutEnsure(targetKey);
            if (assigned)
            {
                if (assignment == null)
                {
                    assignment = new FrameworkTagAssignment(targetKey);
                    Items.Add(assignment);
                    EnsureTargetLookup();
                    assignmentsByTarget[targetKey] = assignment;
                }

                if (assignment.TagIds.Contains(tagId, StringComparer.Ordinal))
                    return false;

                assignment.TagIds.Add(tagId);
                return true;
            }

            if (assignment == null || !assignment.TagIds.Remove(tagId))
                return false;

            if (assignment.TagIds.Count == 0)
            {
                Items.Remove(assignment);
                EnsureTargetLookup();
                assignmentsByTarget.Remove(targetKey);
            }
            return true;
        }

        /// <summary>Applies one tag to many targets and returns the number of changed targets.</summary>
        public int SetAssigned(IEnumerable<string> targetKeys, string tagId, bool assigned)
        {
            if (targetKeys == null || string.IsNullOrWhiteSpace(tagId))
                return 0;
            if (string.Equals(tagId, FrameworkTagLibrary.UntaggedTagId, StringComparison.Ordinal))
                return assigned ? ClearTags(targetKeys) : 0;

            EnsureDefaults();
            EnsureTargetLookup();
            int changed = 0;
            foreach (string targetKey in targetKeys
                .Where(key => !string.IsNullOrWhiteSpace(key))
                .Distinct(StringComparer.OrdinalIgnoreCase))
            {
                FrameworkTagAssignment assignment = FindTargetWithoutEnsure(targetKey);
                if (assigned)
                {
                    if (assignment == null)
                    {
                        assignment = new FrameworkTagAssignment(targetKey);
                        Items.Add(assignment);
                        assignmentsByTarget[targetKey] = assignment;
                    }

                    if (assignment.TagIds.Contains(tagId, StringComparer.Ordinal))
                        continue;

                    assignment.TagIds.Add(tagId);
                    changed++;
                }
                else
                {
                    if (assignment == null || !assignment.TagIds.Remove(tagId))
                        continue;

                    changed++;
                    if (assignment.TagIds.Count == 0)
                    {
                        Items.Remove(assignment);
                        assignmentsByTarget.Remove(targetKey);
                    }
                }
            }

            return changed;
        }

        public int SetAssigned(
            IEnumerable<string> targetKeys,
            IEnumerable<string> tagIds,
            bool assigned)
        {
            List<string> targets = (targetKeys ?? Enumerable.Empty<string>())
                .Where(key => !string.IsNullOrWhiteSpace(key))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
            List<string> ids = (tagIds ?? Enumerable.Empty<string>())
                .Where(id => !string.IsNullOrWhiteSpace(id)
                    && !string.Equals(id, FrameworkTagLibrary.UntaggedTagId, StringComparison.Ordinal))
                .Distinct(StringComparer.Ordinal)
                .ToList();
            int changed = 0;
            foreach (string tagId in ids)
                changed += SetAssigned(targets, tagId, assigned);
            return changed;
        }

        public int ClearTags(IEnumerable<string> targetKeys)
        {
            if (targetKeys == null || Items == null || Items.Count == 0)
                return 0;
            var targets = new HashSet<string>(
                targetKeys.Where(key => !string.IsNullOrWhiteSpace(key)),
                StringComparer.OrdinalIgnoreCase);
            if (targets.Count == 0)
                return 0;

            int changed = 0;
            for (int i = Items.Count - 1; i >= 0; i--)
            {
                FrameworkTagAssignment item = Items[i];
                if (item == null || !targets.Contains(item.TargetKey)
                    || item.TagIds == null || item.TagIds.Count == 0)
                    continue;
                Items.RemoveAt(i);
                changed++;
            }
            if (changed > 0)
                RebuildTargetLookup();
            return changed;
        }

        public int ReplaceAssignedTags(
            IEnumerable<string> targetKeys,
            IEnumerable<string> tagIds)
        {
            if (targetKeys == null)
                return 0;
            List<string> ids = (tagIds ?? Enumerable.Empty<string>())
                .Where(id => !string.IsNullOrWhiteSpace(id)
                    && !string.Equals(id, FrameworkTagLibrary.UntaggedTagId, StringComparison.Ordinal))
                .Distinct(StringComparer.Ordinal)
                .ToList();
            var next = new HashSet<string>(ids, StringComparer.Ordinal);
            EnsureDefaults();
            EnsureTargetLookup();

            int changed = 0;
            foreach (string key in targetKeys
                .Where(value => !string.IsNullOrWhiteSpace(value))
                .Distinct(StringComparer.OrdinalIgnoreCase))
            {
                FrameworkTagAssignment current = FindTargetWithoutEnsure(key);
                var existing = new HashSet<string>(
                    current?.TagIds ?? new List<string>(), StringComparer.Ordinal);
                if (existing.SetEquals(next))
                    continue;

                if (current == null && ids.Count > 0)
                {
                    current = new FrameworkTagAssignment(key);
                    Items.Add(current);
                    assignmentsByTarget[key] = current;
                }
                if (current != null)
                    current.TagIds = new List<string>(ids);
                changed++;
            }

            Items.RemoveAll(item => item == null || item.TagIds == null || item.TagIds.Count == 0);
            if (changed > 0)
                RebuildTargetLookup();
            return changed;
        }

        public bool RemoveTarget(string targetKey)
        {
            if (string.IsNullOrWhiteSpace(targetKey))
                return false;

            EnsureDefaults();
            int removed = Items.RemoveAll(item =>
                string.Equals(item.TargetKey, targetKey, StringComparison.OrdinalIgnoreCase));
            if (removed > 0)
                RebuildTargetLookup();
            return removed > 0;
        }

        /// <summary>Removes a tag from every target and returns the number of changed targets.</summary>
        public int RemoveTag(string tagId)
        {
            if (string.IsNullOrWhiteSpace(tagId))
                return 0;

            EnsureDefaults();
            int changedTargets = 0;
            for (int i = Items.Count - 1; i >= 0; i--)
            {
                FrameworkTagAssignment assignment = Items[i];
                if (!assignment.TagIds.Remove(tagId))
                    continue;

                changedTargets++;
                if (assignment.TagIds.Count == 0)
                    Items.RemoveAt(i);
            }

            if (changedTargets > 0)
                RebuildTargetLookup();
            return changedTargets;
        }

        public void EnsureDefaults()
        {
            Items ??= new List<FrameworkTagAssignment>();
            Items.RemoveAll(item => item == null || string.IsNullOrWhiteSpace(item.TargetKey));

            // Merge duplicate target records instead of dropping assigned tag IDs.
            var merged = new List<FrameworkTagAssignment>();
            var byTarget = new Dictionary<string, FrameworkTagAssignment>(StringComparer.OrdinalIgnoreCase);
            foreach (FrameworkTagAssignment item in Items)
            {
                item.EnsureDefaults();
                if (!byTarget.TryGetValue(item.TargetKey, out FrameworkTagAssignment existing))
                {
                    byTarget.Add(item.TargetKey, item);
                    merged.Add(item);
                    continue;
                }

                foreach (string tagId in item.TagIds)
                {
                    if (!existing.TagIds.Contains(tagId, StringComparer.Ordinal))
                        existing.TagIds.Add(tagId);
                }
            }

            Items = merged;
            Items.RemoveAll(item => item.TagIds.Count == 0);
            RebuildTargetLookup();
        }

        public void ExposeData()
        {
            Scribe_Collections.Look(ref Items, "items", LookMode.Deep);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
                EnsureDefaults();
        }

        private FrameworkTagAssignment FindTargetWithoutEnsure(string targetKey)
        {
            if (Items == null || string.IsNullOrWhiteSpace(targetKey))
                return null;

            EnsureTargetLookup();
            return assignmentsByTarget.TryGetValue(targetKey, out FrameworkTagAssignment assignment)
                ? assignment
                : null;
        }
    }

    public enum FrameworkTagFilterMode
    {
        Any = 0,
        All = 1,
        Unassigned = 2
    }

    public enum FrameworkTagAssignmentState
    {
        None = 0,
        Partial = 1,
        All = 2
    }

    /// <summary>
    /// Stateless tag filtering. Empty filter selections always match every item.
    /// Any requires at least one selected tag; All requires every selected tag.
    /// </summary>
    public static class FrameworkTagFilter
    {
        public static bool Matches(
            IEnumerable<string> itemTagIds,
            IEnumerable<string> selectedTagIds,
            FrameworkTagFilterMode mode = FrameworkTagFilterMode.Any)
        {
            HashSet<string> itemTags = new HashSet<string>(
                (itemTagIds ?? Enumerable.Empty<string>())
                    .Where(id => !string.IsNullOrWhiteSpace(id)),
                StringComparer.Ordinal);
            if (mode == FrameworkTagFilterMode.Unassigned)
                return itemTags.Count == 0;

            HashSet<string> selected = new HashSet<string>(
                (selectedTagIds ?? Enumerable.Empty<string>())
                    .Where(id => !string.IsNullOrWhiteSpace(id)),
                StringComparer.Ordinal);
            if (selected.Count == 0)
                return true;

            return mode == FrameworkTagFilterMode.All
                ? selected.All(itemTags.Contains)
                : selected.Any(itemTags.Contains);
        }
    }
}