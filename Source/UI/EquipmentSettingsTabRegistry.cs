using System;
using System.Collections.Generic;
using System.Linq;
using Lilly.Framework.Settings;
using Lilly.Framework.Integration;
using Verse;

namespace Lilly.Framework.UI
{
    public enum EquipmentSettingsTabPlacement
    {
        First,
        Before,
        After,
        Last
    }

    public sealed class EquipmentSettingsContext
    {
        public IEquipmentSettingsHost Host { get; }
        public EquipmentSettingsProfile Profile { get; }
        public IReadOnlyList<ThingDef> SelectedTargets { get; }
        public IDictionary<string, ModCategoryTreeState> SelectionTreeStates { get; }

        public EquipmentSettingsContext(
            IEquipmentSettingsHost host,
            EquipmentSettingsProfile profile,
            IReadOnlyList<ThingDef> selectedTargets,
            IDictionary<string, ModCategoryTreeState> selectionTreeStates = null)
        {
            Host = host;
            Profile = profile;
            SelectedTargets = selectedTargets ?? Array.Empty<ThingDef>();
            SelectionTreeStates = selectionTreeStates
                ?? new Dictionary<string, ModCategoryTreeState>(StringComparer.Ordinal);
        }
    }

    /// <summary>A host-owned tab that can be placed around any common framework tab.</summary>
    public sealed class EquipmentSettingsTab
    {
        public string Id { get; }
        public string Label { get; }
        public Action<UnityEngine.Rect, EquipmentSettingsContext> DrawContent { get; }
        /// <summary>Optional action invoked by the shared footer's Apply Current Tab button.</summary>
        public Action<EquipmentSettingsContext> ApplyContent { get; }
        public EquipmentSettingsTabPlacement Placement { get; }
        public string AnchorTabId { get; }
        public int Order { get; }
        public Func<EquipmentSettingsContext, bool> IsVisible { get; }

        /// <summary>
        /// When false, the window gives the custom tab the visible content rectangle directly.
        /// The host is then responsible for any internal scroll views.
        /// </summary>
        public bool UseFrameworkScroll { get; }

        // Keep this original constructor signature for binary compatibility with existing consumers.
        public EquipmentSettingsTab(
            string id,
            string label,
            Action<UnityEngine.Rect, EquipmentSettingsContext> drawContent,
            EquipmentSettingsTabPlacement placement = EquipmentSettingsTabPlacement.Last,
            string anchorTabId = null,
            int order = 0,
            Func<EquipmentSettingsContext, bool> isVisible = null,
            bool useFrameworkScroll = true)
        {
            Id = id;
            Label = label;
            DrawContent = drawContent;
            Placement = placement;
            AnchorTabId = anchorTabId;
            Order = order;
            IsVisible = isVisible;
            UseFrameworkScroll = useFrameworkScroll;
            ApplyContent = null;
        }

        // A separate overload carries the custom-tab apply callback without changing
        // the original constructor's CLR signature used by previously compiled mods.
        public EquipmentSettingsTab(
            string id,
            string label,
            Action<UnityEngine.Rect, EquipmentSettingsContext> drawContent,
            Action<EquipmentSettingsContext> applyContent,
            EquipmentSettingsTabPlacement placement = EquipmentSettingsTabPlacement.Last,
            string anchorTabId = null,
            int order = 0,
            Func<EquipmentSettingsContext, bool> isVisible = null,
            bool useFrameworkScroll = true)
            : this(id, label, drawContent, placement, anchorTabId, order, isVisible, useFrameworkScroll)
        {
            ApplyContent = applyContent;
        }
    }

    internal sealed class ResolvedEquipmentSettingsTab
    {
        public string Id;
        public string Label;
        public Action<UnityEngine.Rect, EquipmentSettingsContext> Draw;
        public bool IsCommon;
        public double SortKey;
        public int Sequence;
        public EquipmentSettingsTab CustomTab;
    }

    public static class EquipmentSettingsTabRegistry
    {
        private sealed class CommonTabDefinition
        {
            public string Id;
            public string LabelKey;
            public EquipmentSettingsFeatures Feature;
        }

        private static readonly List<CommonTabDefinition> CommonTabs = new List<CommonTabDefinition>
        {
            new CommonTabDefinition { Id = EquipmentSettingsTabIds.TargetPicker, LabelKey = "LillyFramework_TabTargets", Feature = EquipmentSettingsFeatures.TargetPicker },
            new CommonTabDefinition { Id = EquipmentSettingsTabIds.General, LabelKey = "LillyFramework_TabGeneral", Feature = EquipmentSettingsFeatures.General },
            new CommonTabDefinition { Id = EquipmentSettingsTabIds.Stats, LabelKey = "LillyFramework_TabStats", Feature = EquipmentSettingsFeatures.Stats },
            new CommonTabDefinition { Id = EquipmentSettingsTabIds.ThingCategories, LabelKey = "LillyFramework_TabThingCategories", Feature = EquipmentSettingsFeatures.ThingCategories },
            new CommonTabDefinition { Id = EquipmentSettingsTabIds.TradeTags, LabelKey = "LillyFramework_TabTradeTags", Feature = EquipmentSettingsFeatures.TradeTags },
            new CommonTabDefinition { Id = EquipmentSettingsTabIds.CraftingMaterials, LabelKey = "LillyFramework_TabCraftingMaterials", Feature = EquipmentSettingsFeatures.CraftingMaterials },
            new CommonTabDefinition { Id = EquipmentSettingsTabIds.CraftingOptions, LabelKey = "LillyFramework_TabCraftingOptions", Feature = EquipmentSettingsFeatures.CraftingOptions },
            new CommonTabDefinition { Id = EquipmentSettingsTabIds.RecipeWorktables, LabelKey = "LillyFramework_TabRecipeWorktables", Feature = EquipmentSettingsFeatures.RecipeWorktables },
            new CommonTabDefinition { Id = EquipmentSettingsTabIds.ApparelTags, LabelKey = "LillyFramework_TabApparelTags", Feature = EquipmentSettingsFeatures.ApparelTags },
            new CommonTabDefinition { Id = EquipmentSettingsTabIds.BodyParts, LabelKey = "LillyFramework_TabBodyParts", Feature = EquipmentSettingsFeatures.BodyParts },
            new CommonTabDefinition { Id = EquipmentSettingsTabIds.ApparelLayers, LabelKey = "LillyFramework_TabApparelLayers", Feature = EquipmentSettingsFeatures.ApparelLayers },
            new CommonTabDefinition { Id = EquipmentSettingsTabIds.ApparelAppearance, LabelKey = "LillyFramework_TabApparelAppearance", Feature = EquipmentSettingsFeatures.ApparelAppearance },
            new CommonTabDefinition { Id = EquipmentSettingsTabIds.Weapon, LabelKey = "LillyFramework_TabWeapon", Feature = EquipmentSettingsFeatures.Weapon }
        };

        public static IReadOnlyList<string> CommonTabIds =>
            CommonTabs.Select(item => item.Id).ToList();

        public static List<EquipmentSettingsTab> Build(
            EquipmentSettingsFeatures enabledFeatures,
            IEnumerable<EquipmentSettingsTab> customTabs,
            EquipmentSettingsContext context)
        {
            var resolved = new List<ResolvedEquipmentSettingsTab>();
            var commonIndex = new Dictionary<string, int>(StringComparer.Ordinal);

            for (int i = 0; i < CommonTabs.Count; i++)
            {
                CommonTabDefinition definition = CommonTabs[i];
                commonIndex[definition.Id] = i;
                if ((enabledFeatures & definition.Feature) == 0)
                    continue;

                string id = definition.Id;
                resolved.Add(new ResolvedEquipmentSettingsTab
                {
                    Id = id,
                    Label = definition.LabelKey.Translate(),
                    IsCommon = true,
                    SortKey = i * 100d,
                    Sequence = i,
                    Draw = (rect, drawContext) => EquipmentSettingsCommonTabDrawer.Draw(id, rect, drawContext)
                });
            }

            var knownIds = new HashSet<string>(CommonTabs.Select(item => item.Id), StringComparer.Ordinal);
            int sequence = CommonTabs.Count;
            foreach (EquipmentSettingsTab tab in customTabs ?? Enumerable.Empty<EquipmentSettingsTab>())
            {
                if (tab == null || string.IsNullOrWhiteSpace(tab.Id)
                    || string.IsNullOrWhiteSpace(tab.Label) || tab.DrawContent == null
                    || !knownIds.Add(tab.Id))
                    continue;

                double key;
                switch (tab.Placement)
                {
                    case EquipmentSettingsTabPlacement.First:
                        key = -100000d + tab.Order;
                        break;
                    case EquipmentSettingsTabPlacement.Before:
                        key = commonIndex.TryGetValue(tab.AnchorTabId ?? string.Empty, out int beforeIndex)
                            ? beforeIndex * 100d - 10d + tab.Order * 0.001d
                            : 100000d + tab.Order;
                        break;
                    case EquipmentSettingsTabPlacement.After:
                        key = commonIndex.TryGetValue(tab.AnchorTabId ?? string.Empty, out int afterIndex)
                            ? afterIndex * 100d + 10d + tab.Order * 0.001d
                            : 100000d + tab.Order;
                        break;
                    default:
                        key = 200000d + tab.Order;
                        break;
                }

                if (tab.IsVisible != null && !tab.IsVisible(context))
                    continue;

                resolved.Add(new ResolvedEquipmentSettingsTab
                {
                    Id = tab.Id,
                    Label = tab.Label,
                    IsCommon = false,
                    SortKey = key,
                    Sequence = sequence++,
                    CustomTab = tab,
                    Draw = tab.DrawContent
                });
            }

            return resolved
                .OrderBy(item => item.SortKey)
                .ThenBy(item => item.Sequence)
                .Select(item => new EquipmentSettingsTab(
                    item.Id,
                    item.Label,
                    item.Draw,
                    item.IsCommon ? null : item.CustomTab?.ApplyContent,
                    EquipmentSettingsTabPlacement.Last,
                    useFrameworkScroll: item.IsCommon
                        ? false
                        : (item.CustomTab?.UseFrameworkScroll ?? true)))
                .ToList();
        }
    }
}