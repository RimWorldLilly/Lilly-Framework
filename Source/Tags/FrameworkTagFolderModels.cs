using System;
using System.Collections.Generic;
using System.Linq;
using Verse;

namespace Lilly.Framework.Tags
{
    public sealed class FrameworkTagFolderDefinition : IExposable
    {
        public const string DefaultFolderId = "uncategorized";
        public const string DefaultFolderName = "Uncategorized";

        public string Id;
        public string Name;
        public int Order;
        public bool Collapsed;

        public FrameworkTagFolderDefinition()
        {
            Id = Guid.NewGuid().ToString("N");
            Name = DefaultFolderName;
        }

        public FrameworkTagFolderDefinition(string id, string name)
        {
            Id = string.IsNullOrWhiteSpace(id) ? Guid.NewGuid().ToString("N") : id;
            Name = string.IsNullOrWhiteSpace(name) ? DefaultFolderName : name.Trim();
        }

        public void ExposeData()
        {
            Scribe_Values.Look(ref Id, "id");
            Scribe_Values.Look(ref Name, "name", DefaultFolderName);
            Scribe_Values.Look(ref Order, "order", 0);
            Scribe_Values.Look(ref Collapsed, "collapsed", false);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
                EnsureDefaults();
        }

        public void EnsureDefaults()
        {
            if (string.IsNullOrWhiteSpace(Id))
                Id = Guid.NewGuid().ToString("N");
            Name = string.IsNullOrWhiteSpace(Name) ? DefaultFolderName : Name.Trim();
        }
    }

    public static class FrameworkTagFolderUtility
    {
        public static IReadOnlyList<FrameworkTagFolderDefinition> GetOrderedFolders(
            FrameworkTagDefinition tag)
        {
            if (tag == null)
                return Array.Empty<FrameworkTagFolderDefinition>();
            EnsureDefaults(tag);
            return tag.Folders.OrderBy(folder => folder.Order)
                .ThenBy(folder => folder.Name, StringComparer.OrdinalIgnoreCase).ToList();
        }

        public static FrameworkTagFolderDefinition GetDefaultFolder(FrameworkTagDefinition tag)
        {
            if (tag == null || tag.IsSystem)
                return null;
            EnsureDefaults(tag);
            return tag.Folders.FirstOrDefault(folder =>
                string.Equals(folder.Id, FrameworkTagFolderDefinition.DefaultFolderId, StringComparison.Ordinal));
        }

        public static bool TryCreate(
            FrameworkTagDefinition tag,
            string name,
            out FrameworkTagFolderDefinition created)
        {
            created = null;
            if (tag == null || tag.IsSystem)
                return false;
            EnsureDefaults(tag);
            string normalized = string.IsNullOrWhiteSpace(name) ? string.Empty : name.Trim();
            if (normalized.Length == 0 || tag.Folders.Any(folder =>
                string.Equals(folder.Name, normalized, StringComparison.OrdinalIgnoreCase)))
                return false;

            created = new FrameworkTagFolderDefinition(Guid.NewGuid().ToString("N"), normalized)
            {
                Order = tag.Folders.Count
            };
            tag.Folders.Add(created);
            return true;
        }

        public static bool TryRename(
            FrameworkTagDefinition tag,
            string folderId,
            string newName)
        {
            if (tag == null || tag.IsSystem || string.IsNullOrWhiteSpace(folderId))
                return false;
            EnsureDefaults(tag);
            FrameworkTagFolderDefinition folder = tag.Folders.FirstOrDefault(item =>
                string.Equals(item.Id, folderId, StringComparison.Ordinal));
            string normalized = string.IsNullOrWhiteSpace(newName) ? string.Empty : newName.Trim();
            if (folder == null || normalized.Length == 0 || tag.Folders.Any(item =>
                !string.Equals(item.Id, folderId, StringComparison.Ordinal)
                && string.Equals(item.Name, normalized, StringComparison.OrdinalIgnoreCase)))
                return false;
            folder.Name = normalized;
            return true;
        }

        public static bool Move(FrameworkTagDefinition tag, string folderId, int targetIndex)
        {
            if (tag == null || tag.IsSystem)
                return false;
            EnsureDefaults(tag);
            if (string.Equals(folderId, FrameworkTagFolderDefinition.DefaultFolderId, StringComparison.Ordinal))
                return false;

            int current = tag.Folders.FindIndex(folder =>
                string.Equals(folder.Id, folderId, StringComparison.Ordinal));
            if (current < 0)
                return false;
            int bounded = Math.Max(1, Math.Min(tag.Folders.Count - 1, targetIndex));
            if (current == bounded)
                return false;

            FrameworkTagFolderDefinition moving = tag.Folders[current];
            tag.Folders.RemoveAt(current);
            tag.Folders.Insert(bounded, moving);
            NormalizeOrder(tag);
            return true;
        }

        public static bool Remove(
            FrameworkTagDefinition tag,
            string folderId,
            FrameworkTagFolderAssignments assignments)
        {
            if (tag == null || tag.IsSystem
                || string.IsNullOrWhiteSpace(folderId)
                || string.Equals(folderId, FrameworkTagFolderDefinition.DefaultFolderId, StringComparison.Ordinal))
                return false;
            EnsureDefaults(tag);
            FrameworkTagFolderDefinition folder = tag.Folders.FirstOrDefault(item =>
                string.Equals(item.Id, folderId, StringComparison.Ordinal));
            if (folder == null)
                return false;

            string defaultFolderId = GetDefaultFolder(tag)?.Id;
            assignments?.MoveFolderToDefault(tag.Id, folderId, defaultFolderId);
            tag.Folders.Remove(folder);
            NormalizeOrder(tag);
            return true;
        }

        public static void EnsureDefaults(FrameworkTagDefinition tag)
        {
            if (tag == null)
                return;
            tag.Folders ??= new List<FrameworkTagFolderDefinition>();
            if (tag.IsSystem)
            {
                tag.Folders.Clear();
                return;
            }

            tag.Folders.RemoveAll(folder => folder == null);
            foreach (FrameworkTagFolderDefinition folder in tag.Folders)
                folder.EnsureDefaults();

            var seen = new HashSet<string>(StringComparer.Ordinal);
            tag.Folders.RemoveAll(folder => !seen.Add(folder.Id));
            int defaultIndex = tag.Folders.FindIndex(folder => string.Equals(
                folder.Id, FrameworkTagFolderDefinition.DefaultFolderId, StringComparison.Ordinal));
            if (defaultIndex < 0)
            {
                tag.Folders.Insert(0, new FrameworkTagFolderDefinition(
                    FrameworkTagFolderDefinition.DefaultFolderId,
                    FrameworkTagFolderDefinition.DefaultFolderName));
            }
            else if (defaultIndex > 0)
            {
                FrameworkTagFolderDefinition defaultFolder = tag.Folders[defaultIndex];
                tag.Folders.RemoveAt(defaultIndex);
                tag.Folders.Insert(0, defaultFolder);
            }
            NormalizeOrder(tag);
        }

        private static void NormalizeOrder(FrameworkTagDefinition tag)
        {
            for (int i = 0; i < tag.Folders.Count; i++)
                tag.Folders[i].Order = i;
        }
    }

    public sealed class FrameworkTagFolderAssignment : IExposable
    {
        public string TargetKey;
        public string TagId;
        public string FolderId;

        public FrameworkTagFolderAssignment() { }

        public FrameworkTagFolderAssignment(string targetKey, string tagId, string folderId)
        {
            TargetKey = targetKey ?? string.Empty;
            TagId = tagId ?? string.Empty;
            FolderId = folderId ?? string.Empty;
        }

        public void ExposeData()
        {
            Scribe_Values.Look(ref TargetKey, "targetKey", string.Empty);
            Scribe_Values.Look(ref TagId, "tagId", string.Empty);
            Scribe_Values.Look(ref FolderId, "folderId", string.Empty);
        }
    }

    /// <summary>
    /// Stores a folder for each (target, tag) pair. Missing entries are interpreted
    /// as membership in that tag's default folder.
    /// </summary>
    public sealed class FrameworkTagFolderAssignments : IExposable
    {
        public List<FrameworkTagFolderAssignment> Items = new List<FrameworkTagFolderAssignment>();

        public string GetFolderId(string targetKey, string tagId)
        {
            if (string.IsNullOrWhiteSpace(targetKey) || string.IsNullOrWhiteSpace(tagId) || Items == null)
                return null;
            return Items.FirstOrDefault(item =>
                string.Equals(item.TargetKey, targetKey, StringComparison.OrdinalIgnoreCase)
                && string.Equals(item.TagId, tagId, StringComparison.Ordinal))?.FolderId;
        }

        public string GetFolderIdOrDefault(string targetKey, FrameworkTagDefinition tag)
        {
            if (tag == null || tag.IsSystem)
                return null;
            string folderId = GetFolderId(targetKey, tag.Id);
            if (!string.IsNullOrWhiteSpace(folderId) && tag.Folders != null
                && tag.Folders.Any(folder => string.Equals(folder.Id, folderId, StringComparison.Ordinal)))
                return folderId;
            return FrameworkTagFolderUtility.GetDefaultFolder(tag)?.Id;
        }

        public bool SetFolder(
            string targetKey,
            FrameworkTagLibrary library,
            FrameworkTagAssignments assignments,
            string tagId,
            string folderId)
        {
            return SetFolder(new[] { targetKey }, library, assignments, tagId, folderId) > 0;
        }

        public int SetFolder(
            IEnumerable<string> targetKeys,
            FrameworkTagLibrary library,
            FrameworkTagAssignments assignments,
            string tagId,
            string folderId)
        {
            if (targetKeys == null || library == null || assignments == null
                || string.IsNullOrWhiteSpace(tagId) || string.IsNullOrWhiteSpace(folderId))
                return 0;
            FrameworkTagDefinition tag = library.Find(tagId);
            if (tag == null || tag.IsSystem)
                return 0;
            FrameworkTagFolderUtility.EnsureDefaults(tag);
            if (!tag.Folders.Any(folder => string.Equals(folder.Id, folderId, StringComparison.Ordinal)))
                return 0;

            EnsureDefaults();
            int changed = 0;
            foreach (string key in targetKeys.Where(key => !string.IsNullOrWhiteSpace(key))
                .Distinct(StringComparer.OrdinalIgnoreCase))
            {
                bool targetChanged = assignments.SetAssigned(key, tagId, true);
                FrameworkTagFolderAssignment existing = Find(key, tagId);
                if (existing == null)
                {
                    Items.Add(new FrameworkTagFolderAssignment(key, tagId, folderId));
                    targetChanged = true;
                }
                else if (!string.Equals(existing.FolderId, folderId, StringComparison.Ordinal))
                {
                    existing.FolderId = folderId;
                    targetChanged = true;
                }
                if (targetChanged)
                    changed++;
            }
            return changed;
        }

        /// <summary>
        /// Returns explicitly mapped targets. Use the overload with assignments to
        /// include older tag assignments that have no stored folder record yet.
        /// </summary>
        public IReadOnlyList<string> GetTargetKeys(string tagId, string folderId)
        {
            if (string.IsNullOrWhiteSpace(tagId) || string.IsNullOrWhiteSpace(folderId) || Items == null)
                return Array.Empty<string>();
            return Items.Where(item => string.Equals(item.TagId, tagId, StringComparison.Ordinal)
                    && string.Equals(item.FolderId, folderId, StringComparison.Ordinal))
                .Select(item => item.TargetKey)
                .Where(key => !string.IsNullOrWhiteSpace(key))
                .Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        }

        /// <summary>
        /// Returns all targets in a folder, including legacy/default-folder members
        /// whose folder assignment record was never explicitly saved.
        /// </summary>
        public IReadOnlyList<string> GetTargetKeys(
            string tagId,
            string folderId,
            FrameworkTagAssignments assignments)
        {
            if (string.IsNullOrWhiteSpace(tagId) || string.IsNullOrWhiteSpace(folderId)
                || assignments == null)
                return Array.Empty<string>();

            return assignments.GetTargetKeys(tagId)
                .Where(key =>
                {
                    string currentFolder = GetFolderId(key, tagId);
                    if (string.IsNullOrWhiteSpace(currentFolder))
                        currentFolder = FrameworkTagFolderDefinition.DefaultFolderId;
                    return string.Equals(currentFolder, folderId, StringComparison.Ordinal);
                })
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        public int CountAssigned(
            IEnumerable<string> targetKeys,
            FrameworkTagAssignments assignments,
            string tagId,
            string folderId,
            string defaultFolderId)
        {
            if (targetKeys == null || assignments == null
                || string.IsNullOrWhiteSpace(tagId) || string.IsNullOrWhiteSpace(folderId))
                return 0;
            return targetKeys.Where(key => !string.IsNullOrWhiteSpace(key))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Count(key =>
                {
                    if (!assignments.IsAssigned(key, tagId))
                        return false;
                    string current = GetFolderId(key, tagId);
                    if (string.IsNullOrWhiteSpace(current))
                        current = defaultFolderId;
                    return string.Equals(current, folderId, StringComparison.Ordinal);
                });
        }

        public bool RemoveAssignment(string targetKey, string tagId)
        {
            if (string.IsNullOrWhiteSpace(targetKey) || string.IsNullOrWhiteSpace(tagId) || Items == null)
                return false;
            return Items.RemoveAll(item =>
                string.Equals(item.TargetKey, targetKey, StringComparison.OrdinalIgnoreCase)
                && string.Equals(item.TagId, tagId, StringComparison.Ordinal)) > 0;
        }

        public int RemoveTarget(string targetKey)
        {
            if (string.IsNullOrWhiteSpace(targetKey) || Items == null)
                return 0;
            return Items.RemoveAll(item =>
                string.Equals(item.TargetKey, targetKey, StringComparison.OrdinalIgnoreCase));
        }

        public int ClearTargets(IEnumerable<string> targetKeys)
        {
            if (targetKeys == null || Items == null)
                return 0;
            var keys = new HashSet<string>(targetKeys.Where(key => !string.IsNullOrWhiteSpace(key)),
                StringComparer.OrdinalIgnoreCase);
            return Items.RemoveAll(item => keys.Contains(item.TargetKey));
        }

        public int RemoveTag(string tagId)
        {
            if (string.IsNullOrWhiteSpace(tagId) || Items == null)
                return 0;
            return Items.RemoveAll(item => string.Equals(item.TagId, tagId, StringComparison.Ordinal));
        }

        public int MoveFolderToDefault(string tagId, string oldFolderId, string defaultFolderId)
        {
            if (string.IsNullOrWhiteSpace(tagId) || string.IsNullOrWhiteSpace(oldFolderId)
                || string.IsNullOrWhiteSpace(defaultFolderId) || Items == null)
                return 0;
            int changed = 0;
            foreach (FrameworkTagFolderAssignment item in Items)
            {
                if (string.Equals(item.TagId, tagId, StringComparison.Ordinal)
                    && string.Equals(item.FolderId, oldFolderId, StringComparison.Ordinal))
                {
                    item.FolderId = defaultFolderId;
                    changed++;
                }
            }
            return changed;
        }

        public void EnsureDefaults()
        {
            Items ??= new List<FrameworkTagFolderAssignment>();
            Items.RemoveAll(item => item == null || string.IsNullOrWhiteSpace(item.TargetKey)
                || string.IsNullOrWhiteSpace(item.TagId) || string.IsNullOrWhiteSpace(item.FolderId));
            var unique = new List<FrameworkTagFolderAssignment>();
            foreach (FrameworkTagFolderAssignment item in Items)
            {
                if (unique.Any(existing =>
                    string.Equals(existing.TargetKey, item.TargetKey, StringComparison.OrdinalIgnoreCase)
                    && string.Equals(existing.TagId, item.TagId, StringComparison.Ordinal)))
                    continue;
                unique.Add(item);
            }
            Items = unique;
        }

        public void ExposeData()
        {
            Scribe_Collections.Look(ref Items, "items", LookMode.Deep);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
                EnsureDefaults();
        }

        private FrameworkTagFolderAssignment Find(string targetKey, string tagId)
        {
            return Items.FirstOrDefault(item =>
                string.Equals(item.TargetKey, targetKey, StringComparison.OrdinalIgnoreCase)
                && string.Equals(item.TagId, tagId, StringComparison.Ordinal));
        }
    }

    public static class FrameworkTagManagementUtility
    {
        public static int SetAssigned(
            IEnumerable<string> targetKeys,
            string tagId,
            bool assigned,
            FrameworkTagLibrary library,
            FrameworkTagAssignments assignments,
            FrameworkTagFolderAssignments folderAssignments = null)
        {
            if (targetKeys == null || assignments == null || string.IsNullOrWhiteSpace(tagId))
                return 0;
            List<string> keys = targetKeys.Where(key => !string.IsNullOrWhiteSpace(key))
                .Distinct(StringComparer.OrdinalIgnoreCase).ToList();

            if (string.Equals(tagId, FrameworkTagLibrary.UntaggedTagId, StringComparison.Ordinal))
            {
                if (!assigned)
                    return 0;
                int changedTargets = keys.Count(key => assignments.GetTagIds(key).Count > 0);
                assignments.ClearTags(keys);
                folderAssignments?.ClearTargets(keys);
                return changedTargets;
            }

            FrameworkTagDefinition tag = library?.Find(tagId);
            if (tag == null || tag.IsSystem)
                return 0;

            int changed = 0;
            foreach (string key in keys)
            {
                bool targetChanged;
                if (assigned)
                {
                    targetChanged = assignments.SetAssigned(key, tagId, true);
                    if (folderAssignments != null
                        && string.IsNullOrWhiteSpace(folderAssignments.GetFolderId(key, tagId)))
                    {
                        string defaultId = FrameworkTagFolderUtility.GetDefaultFolder(tag)?.Id;
                        if (!string.IsNullOrWhiteSpace(defaultId))
                            targetChanged |= folderAssignments.SetFolder(
                                key, library, assignments, tagId, defaultId);
                    }
                }
                else
                {
                    targetChanged = assignments.SetAssigned(key, tagId, false);
                    if (folderAssignments != null)
                        targetChanged |= folderAssignments.RemoveAssignment(key, tagId);
                }
                if (targetChanged)
                    changed++;
            }
            return changed;
        }

        public static bool RemoveTag(
            FrameworkTagLibrary library,
            FrameworkTagAssignments assignments,
            FrameworkTagFolderAssignments folderAssignments,
            string tagId)
        {
            if (library == null || !library.Remove(tagId))
                return false;
            assignments?.RemoveTag(tagId);
            folderAssignments?.RemoveTag(tagId);
            return true;
        }
    }
}
