using System;
using System.Collections.Generic;
using System.Linq;

namespace Lilly.Framework.Tags
{
    public sealed class FrameworkTagGroup<T>
    {
        public string TagId { get; }
        public string Label { get; }
        public string ColorHex { get; }
        public bool IsUntagged { get; }
        public IReadOnlyList<T> Items { get; }

        public FrameworkTagGroup(string tagId, string label, string colorHex,
            bool isUntagged, IReadOnlyList<T> items)
        {
            TagId = tagId ?? string.Empty;
            Label = label ?? string.Empty;
            ColorHex = colorHex ?? FrameworkTagColorUtility.DefaultColorHex;
            IsUntagged = isUntagged;
            Items = items ?? Array.Empty<T>();
        }
    }

    public static class FrameworkTagGrouping
    {
        public static IReadOnlyList<FrameworkTagGroup<T>> GroupByTags<T>(
            IEnumerable<T> targets,
            FrameworkTagLibrary library,
            FrameworkTagAssignments assignments,
            Func<T, string> targetKeySelector,
            bool includeUntaggedGroup = true,
            bool includeEmptyTagGroups = false,
            string untaggedLabel = null)
        {
            if (targets == null || library == null || assignments == null || targetKeySelector == null)
                return Array.Empty<FrameworkTagGroup<T>>();
            List<T> items = targets.ToList();
            var groups = new List<FrameworkTagGroup<T>>();

            foreach (FrameworkTagDefinition tag in library.GetOrderedTags(false))
            {
                List<T> members = items.Where(item =>
                {
                    string key = targetKeySelector(item);
                    return !string.IsNullOrWhiteSpace(key) && assignments.IsAssigned(key, tag.Id);
                }).ToList();
                if (members.Count == 0 && !includeEmptyTagGroups)
                    continue;
                groups.Add(new FrameworkTagGroup<T>(tag.Id, tag.Name, tag.ColorHex, false, members));
            }

            if (includeUntaggedGroup)
            {
                List<T> untagged = items.Where(item =>
                {
                    string key = targetKeySelector(item);
                    return !string.IsNullOrWhiteSpace(key) && assignments.GetTagIds(key).Count == 0;
                }).ToList();
                if (untagged.Count > 0 || includeEmptyTagGroups)
                {
                    FrameworkTagDefinition system = library.Find(FrameworkTagLibrary.UntaggedTagId);
                    groups.Add(new FrameworkTagGroup<T>(
                        FrameworkTagLibrary.UntaggedTagId,
                        string.IsNullOrWhiteSpace(untaggedLabel) ? (system?.Name ?? "Untagged") : untaggedLabel,
                        system?.ColorHex ?? FrameworkTagColorUtility.DefaultColorHex,
                        true,
                        untagged));
                }
            }
            return groups;
        }
    }

    public static class FrameworkTagSearch
    {
        public static bool Matches(string query, FrameworkTagLibrary library, IEnumerable<string> tagIds)
        {
            if (string.IsNullOrWhiteSpace(query))
                return true;
            if (library == null)
                return false;
            string normalized = query.Trim();
            foreach (string id in tagIds ?? Enumerable.Empty<string>())
            {
                FrameworkTagDefinition tag = string.IsNullOrWhiteSpace(id) ? null : library.Find(id);
                if (tag != null && tag.Name.IndexOf(normalized, StringComparison.OrdinalIgnoreCase) >= 0)
                    return true;
            }
            return false;
        }

        public static bool MatchesTarget(
            string query,
            string targetKey,
            FrameworkTagLibrary library,
            FrameworkTagAssignments assignments)
        {
            if (string.IsNullOrWhiteSpace(query))
                return true;
            if (assignments == null || string.IsNullOrWhiteSpace(targetKey))
                return false;
            return Matches(query, library, assignments.GetTagIds(targetKey));
        }
    }

    public sealed class FrameworkTagCountSummary
    {
        public string TagId { get; set; }
        public string TagName { get; set; }
        public int TargetCount { get; set; }
        public int ActiveCount { get; set; }
        public int MutableCount { get; set; }
        public int EnabledMutableCount { get; set; }
    }

    public static class FrameworkTagStatistics
    {
        public static IReadOnlyList<FrameworkTagCountSummary> GetCounts<T>(
            IEnumerable<T> targets,
            FrameworkTagLibrary library,
            FrameworkTagAssignments assignments,
            Func<T, string> targetKeySelector,
            Func<T, bool> isActive = null,
            Func<T, bool> isLocked = null,
            Func<T, bool> isEnabled = null)
        {
            if (targets == null || library == null || assignments == null || targetKeySelector == null)
                return Array.Empty<FrameworkTagCountSummary>();
            List<T> items = targets.ToList();
            var result = new List<FrameworkTagCountSummary>();
            foreach (FrameworkTagDefinition tag in library.GetOrderedTags())
            {
                List<T> members = items.Where(item =>
                {
                    string key = targetKeySelector(item);
                    return !string.IsNullOrWhiteSpace(key) && assignments.IsAssigned(key, tag.Id);
                }).ToList();
                List<T> mutable = isLocked == null ? members : members.Where(item => !isLocked(item)).ToList();
                result.Add(new FrameworkTagCountSummary
                {
                    TagId = tag.Id,
                    TagName = tag.Name,
                    TargetCount = members.Count,
                    ActiveCount = isActive == null ? 0 : members.Count(isActive),
                    MutableCount = mutable.Count,
                    EnabledMutableCount = isEnabled == null ? 0 : mutable.Count(isEnabled)
                });
            }
            return result;
        }
    }
}
