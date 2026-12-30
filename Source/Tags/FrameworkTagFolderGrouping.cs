using System;
using System.Collections.Generic;
using System.Linq;

namespace Lilly.Framework.Tags
{
    public sealed class FrameworkTagFolderGroup<T>
    {
        public string TagId { get; }
        public string FolderId { get; }
        public string Label { get; }
        public bool IsDefault { get; }
        public IReadOnlyList<T> Items { get; }

        public FrameworkTagFolderGroup(
            string tagId,
            string folderId,
            string label,
            bool isDefault,
            IReadOnlyList<T> items)
        {
            TagId = tagId ?? string.Empty;
            FolderId = folderId ?? string.Empty;
            Label = label ?? string.Empty;
            IsDefault = isDefault;
            Items = items ?? Array.Empty<T>();
        }
    }

    public static class FrameworkTagFolderGrouping
    {
        public static IReadOnlyList<FrameworkTagFolderGroup<T>> GroupByFolders<T>(
            IEnumerable<T> targets,
            FrameworkTagDefinition tag,
            FrameworkTagAssignments assignments,
            FrameworkTagFolderAssignments folderAssignments,
            Func<T, string> targetKeySelector,
            bool includeEmptyFolders = false)
        {
            if (targets == null || tag == null || tag.IsSystem
                || assignments == null || folderAssignments == null || targetKeySelector == null)
                return Array.Empty<FrameworkTagFolderGroup<T>>();

            List<T> items = targets.ToList();
            var groups = new List<FrameworkTagFolderGroup<T>>();
            string defaultFolderId = FrameworkTagFolderUtility.GetDefaultFolder(tag)?.Id;

            foreach (FrameworkTagFolderDefinition folder in FrameworkTagFolderUtility.GetOrderedFolders(tag))
            {
                List<T> members = items.Where(item =>
                {
                    string key = targetKeySelector(item);
                    return !string.IsNullOrWhiteSpace(key)
                        && assignments.IsAssigned(key, tag.Id)
                        && string.Equals(
                            folderAssignments.GetFolderIdOrDefault(key, tag),
                            folder.Id,
                            StringComparison.Ordinal);
                }).ToList();

                if (members.Count == 0 && !includeEmptyFolders)
                    continue;

                groups.Add(new FrameworkTagFolderGroup<T>(
                    tag.Id,
                    folder.Id,
                    folder.Name,
                    string.Equals(folder.Id, defaultFolderId, StringComparison.Ordinal),
                    members));
            }
            return groups;
        }
    }
}
