using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Lilly.Framework.Application;
using Lilly.Framework.Core;
using Lilly.Framework.Defs;
using Lilly.Framework.Integration;
using Lilly.Framework.Settings;
using RimWorld;
using UnityEngine;
using Verse;

namespace Lilly.Framework.UI
{
    internal static class EquipmentSettingsCommonTabDrawer
    {
        private static readonly Dictionary<string, string> NumberBuffers =
            new Dictionary<string, string>(StringComparer.Ordinal);
        private static Vector2 layerOptionsScroll;
        private static List<StatDef> cachedStats;
        private static List<ThingDef> cachedMaterials;
        private static List<SelectionItem> cachedMaterialSelectionItems;
        private static readonly Dictionary<string, PreparedSelectionTree> PreparedSelectionTrees =
            new Dictionary<string, PreparedSelectionTree>(StringComparer.Ordinal);
        private static List<ThingDef> cachedWorktables;
        private static List<ApparelLayerDef> cachedApparelLayers;
        private static List<ThingCategoryDef> cachedThingCategories;
        private static List<BodyPartGroupDef> cachedBodyPartGroups;
        private static List<StuffCategoryDef> cachedStuffCategories;
        private static List<SelectionItem> cachedTradeTags;
        private static List<SelectionItem> cachedApparelTags;

        public static void Draw(string tabId, Rect rect, EquipmentSettingsContext context)
        {
            EquipmentSettingsProfile profile = context.Profile;
            switch (tabId)
            {
                // EquipmentSettingsWindow renders TargetPicker with its window-owned
                // selection state so the tab can edit selected Defs directly.
                case EquipmentSettingsTabIds.TargetPicker:
                    break;
                case EquipmentSettingsTabIds.General:
                    DrawGeneral(rect, profile);
                    break;
                case EquipmentSettingsTabIds.Stats:
                    DrawStats(rect, profile, context);
                    break;
                case EquipmentSettingsTabIds.ThingCategories:
                    cachedThingCategories ??= DefDatabase<ThingCategoryDef>.AllDefsListForReading
                        .OrderBy(def => def.modContentPack?.Name ?? "Core", StringComparer.OrdinalIgnoreCase)
                        .ThenBy(def => def.label, StringComparer.OrdinalIgnoreCase).ToList();
                    DrawDefList(rect, "ThingCategoryDef", profile.ThingCategoryDefNames,
                        cachedThingCategories.Cast<Def>().ToList(),
                        () => profile.ThingCategoryMode, value => profile.ThingCategoryMode = value, context);
                    break;
                case EquipmentSettingsTabIds.TradeTags:
                    DrawStringList(rect, "Trade Tags", profile.TradeTags, CollectTradeTags(),
                        () => profile.TradeTagMode, value => profile.TradeTagMode = value, context);
                    break;
                case EquipmentSettingsTabIds.CraftingMaterials:
                    DrawCraftingMaterials(rect, profile, context);
                    break;
                case EquipmentSettingsTabIds.CraftingOptions:
                    DrawCraftingOptions(rect, profile, context);
                    break;
                case EquipmentSettingsTabIds.RecipeWorktables:
                    DrawRecipeWorktables(rect, profile, context);
                    break;
                case EquipmentSettingsTabIds.ApparelTags:
                    DrawStringList(rect, "Apparel Tags", profile.ApparelTags, CollectApparelTags(),
                        () => profile.ApparelTagMode, value => profile.ApparelTagMode = value, context);
                    break;
                case EquipmentSettingsTabIds.BodyParts:
                    cachedBodyPartGroups ??= DefDatabase<BodyPartGroupDef>.AllDefsListForReading
                        .OrderBy(def => def.modContentPack?.Name ?? "Core", StringComparer.OrdinalIgnoreCase)
                        .ThenBy(def => def.label, StringComparer.OrdinalIgnoreCase).ToList();
                    DrawDefList(rect, "BodyPartGroupDef", profile.BodyPartGroupDefNames,
                        cachedBodyPartGroups.Cast<Def>().ToList(),
                        () => profile.BodyPartGroupMode, value => profile.BodyPartGroupMode = value, context);
                    break;
                case EquipmentSettingsTabIds.ApparelLayers:
                    DrawApparelLayers(rect, profile, context.Host.Content, context);
                    break;
                case EquipmentSettingsTabIds.Weapon:
                    DrawWeapon(rect, profile);
                    break;
                case EquipmentSettingsTabIds.ApparelAppearance:
                    DrawApparelAppearance(rect, profile, context);
                    break;
            }
        }

        private static void DrawGeneral(Rect rect, EquipmentSettingsProfile profile)
        {
            float y = rect.y;
            DrawSection(rect, ref y, "LillyFramework_GeneralSettings".Translate());
            DrawTextRow(rect, ref y, "LillyFramework_ProfileName".Translate(), ref profile.Name);
            DrawCheck(rect, ref y, "LillyFramework_OverrideDescription".Translate(), ref profile.OverrideDescription);
            if (profile.OverrideDescription)
                DrawTextRow(rect, ref y, "LillyFramework_Description".Translate(), ref profile.Description, true);
            DrawCheck(rect, ref y, "LillyFramework_OverrideStackLimit".Translate(), ref profile.OverrideStackLimit);
            if (profile.OverrideStackLimit)
                DrawIntRow(rect, ref y, "LillyFramework_StackLimit".Translate(),
                    ref profile.StackLimit, 1, int.MaxValue);
            DrawCheck(rect, ref y, "LillyFramework_AppendLabelSuffix".Translate(),
                ref profile.AppendLabelSuffix);
            if (profile.AppendLabelSuffix)
                DrawTextRow(rect, ref y, "LillyFramework_LabelSuffix".Translate(), ref profile.LabelSuffix);
        }

        private static List<EquipmentStatValue> StatBasesForCurrentProfile;
        private static List<EquipmentStatValue> StatFactorsForCurrentProfile;
        private static List<EquipmentStatValue> StatOffsetsForCurrentProfile;

        private static bool IsStatConfigured(StatDef stat)
        {
            if (stat == null) return false;
            return IsStatEntryActive(StatBasesForCurrentProfile, stat.defName)
                || IsStatEntryActive(StatFactorsForCurrentProfile, stat.defName)
                || IsStatEntryActive(StatOffsetsForCurrentProfile, stat.defName);
        }

        private static bool IsStatEntryActive(List<EquipmentStatValue> entries, string statName)
        {
            EquipmentStatValue entry = entries?.FirstOrDefault(item => item?.StatDefName == statName);
            return entry != null && entry.Mode != EquipmentStatMode.KeepOriginal;
        }

        private static void DrawStats(Rect rect, EquipmentSettingsProfile profile, EquipmentSettingsContext context)
        {
            float y = rect.y;
            DrawCheck(rect, ref y, "LillyFramework_ClearOriginalStats".Translate(), ref profile.ClearOriginalStats);
            ModCategoryTreeState searchState = GetSelectionTreeState("Stats", context);
            StatBasesForCurrentProfile = profile.StatBases;
            StatFactorsForCurrentProfile = profile.StatFactors;
            StatOffsetsForCurrentProfile = profile.StatOffsets;
            ThingDef comparisonDef = ResolveComparisonDef(profile);

            const float compareButtonWidth = 90f;
            const float compareLabelWidth = 220f;
            const float clearButtonWidth = 60f;
            const float gap = 5f;
            float toolY = y;
            Rect compareButton = new Rect(rect.x, toolY, compareButtonWidth, 24f);
            if (Widgets.ButtonText(compareButton, "LillyFramework_ChooseComparisonDefShort".Translate()))
                OpenComparisonDefMenu(profile);
            TooltipHandler.TipRegion(compareButton, "LillyFramework_ChooseComparisonDef".Translate());

            float compareLabelX = compareButton.xMax + gap;
            string comparisonLabel = comparisonDef == null ? "—"
                : comparisonDef.LabelCap + " [" + comparisonDef.defName + "]";
            Rect comparisonLabelRect = new Rect(compareLabelX, toolY, compareLabelWidth, 24f);
            Widgets.Label(comparisonLabelRect,
                Text.ClampTextWithEllipsis(comparisonLabelRect, comparisonLabel));
            TooltipHandler.TipRegion(comparisonLabelRect,
                comparisonDef == null
                    ? "LillyFramework_ChooseComparisonDef".Translate()
                    : (comparisonDef.modContentPack?.Name ?? "Core") + " / "
                        + comparisonDef.LabelCap + " [" + comparisonDef.defName + "]");

            Rect clearRect = new Rect(comparisonLabelRect.xMax + gap, toolY, clearButtonWidth, 24f);
            if (Widgets.ButtonText(clearRect, "LillyFramework_ClearComparisonShort".Translate()))
            {
                profile.ComparisonDefName = string.Empty;
                profile.ComparisonDefPackageId = string.Empty;
            }
            TooltipHandler.TipRegion(clearRect, "LillyFramework_ClearComparison".Translate());

            float searchX = clearRect.xMax + 12f;
            ModCategoryTreeDrawer.DrawSearchOnly(
                new Rect(searchX, toolY, ModCategoryTreeDrawer.SearchOnlyPreferredWidth, 24f), searchState);
            string search = searchState.SearchText ?? string.Empty;

            y += 30f;
            cachedStats ??= DefDatabase<StatDef>.AllDefsListForReading
                .OrderBy(stat => stat.modContentPack?.Name ?? "Core", StringComparer.OrdinalIgnoreCase)
                .ThenBy(stat => stat.category?.label ?? string.Empty, StringComparer.OrdinalIgnoreCase)
                .ThenBy(stat => stat.label, StringComparer.OrdinalIgnoreCase).ToList();
            List<SelectionItem> items = cachedStats.Select(stat => new SelectionItem(
                stat.defName, (stat.label ?? stat.defName) + " [" + stat.defName + "]",
                DefSelectionUtility.GetModGroupLabel(stat), DefSelectionUtility.GetModGroupKey(stat),
                stat.category == null ? null : BuildStatCategoryEntries(stat.category), stat)).ToList();
            List<string> activeStats = items.Where(item => IsStatConfigured((StatDef)item.Source))
                .Select(item => item.Key).ToList();
            bool hasStatCategories = items.Any(item => ((StatDef)item.Source).category != null);
            bool compactStatRows = EstimateStatsCellWidth(rect.width, hasStatCategories) < 168f;

            DrawSelectionRows(
                new Rect(rect.x, y, rect.width, Mathf.Max(0f, rect.height - (y - rect.y))),
                y, "Stats", activeStats, items, search, context,
                isItemSelected: item => IsStatConfigured((StatDef)item.Source),
                drawItem: (itemRect, item, active, setActive) =>
                {
                    StatDef stat = (StatDef)item.Source;
                    const float labelWidth = 180f;
                    float cellWidth = Mathf.Max(0f, (itemRect.width - labelWidth - 8f) / 3f);
                    Rect statLabelRect = new Rect(itemRect.x + 4f, itemRect.y + 3f,
                        labelWidth - 8f, itemRect.height - 6f);
                    string statLabel = (stat.label ?? stat.defName) + "\n" + stat.defName;
                    Widgets.Label(statLabelRect, Text.ClampTextWithEllipsis(statLabelRect, statLabel));
                    TooltipHandler.TipRegion(statLabelRect,
                        stat.LabelCap + " [" + stat.defName + "]\n" + (stat.modContentPack?.Name ?? "Core"));

                    float cellX = itemRect.x + labelWidth;
                    DrawStatCell(new Rect(cellX, itemRect.y, cellWidth, itemRect.height),
                        profile.StatBases, stat.defName, "Base", comparisonDef, stat, compactStatRows);
                    cellX += cellWidth;
                    DrawStatCell(new Rect(cellX, itemRect.y, cellWidth, itemRect.height),
                        profile.StatFactors, stat.defName, "Factor", comparisonDef, stat, compactStatRows);
                    cellX += cellWidth;
                    DrawStatCell(new Rect(cellX, itemRect.y, cellWidth, itemRect.height),
                        profile.StatOffsets, stat.defName, "Offset", comparisonDef, stat, compactStatRows);
                },
                itemRowHeight: compactStatRows && comparisonDef != null ? 78f : 54f,
                drawItemHeader: header =>
                {
                    const float labelWidth = 180f;
                    float cellWidth = Mathf.Max(0f, (header.width - labelWidth - 8f) / 3f);
                    Widgets.Label(new Rect(header.x + 4f, header.y, labelWidth - 8f, 22f), "StatDef");
                    Widgets.Label(new Rect(header.x + labelWidth, header.y, cellWidth, 22f), "Base");
                    Widgets.Label(new Rect(header.x + labelWidth + cellWidth, header.y, cellWidth, 22f), "Factor");
                    Widgets.Label(new Rect(header.x + labelWidth + cellWidth * 2f, header.y, cellWidth, 22f), "Offset");
                },
                showBulkActions: false,
                showStatusFilterButtons: true);
        }

        private static float EstimateStatsCellWidth(float selectionWidth, bool hasCategoryColumn)
        {
            const float gap = 5f;
            float modWidth = Mathf.Clamp(selectionWidth * 0.22f, 112f, 220f);
            float categoryWidth = hasCategoryColumn
                ? Mathf.Clamp(selectionWidth * 0.30f, 145f, 290f)
                : 0f;
            int navigationColumns = hasCategoryColumn ? 2 : 1;
            float totalGaps = navigationColumns * gap;
            float navigationWidth = modWidth + categoryWidth;
            float maximumNavigationWidth = Mathf.Max(
                0f, selectionWidth - Mathf.Min(190f, selectionWidth) - totalGaps);
            if (navigationWidth > maximumNavigationWidth && navigationWidth > 0f)
                navigationWidth *= maximumNavigationWidth / navigationWidth;

            float itemPanelWidth = Mathf.Max(0f,
                selectionWidth - navigationWidth - totalGaps);
            float itemViewWidth = Mathf.Max(0f, itemPanelWidth - 8f - 16f);
            return Mathf.Max(0f, (itemViewWidth - 180f - 8f) / 3f);
        }

        private static ThingDef ResolveComparisonDef(EquipmentSettingsProfile profile)
        {
            if (profile == null || string.IsNullOrWhiteSpace(profile.ComparisonDefName))
                return null;
            string packageId = profile.ComparisonDefPackageId ?? string.Empty;
            return DefDatabase<ThingDef>.AllDefsListForReading.FirstOrDefault(def =>
                def != null && def.defName == profile.ComparisonDefName
                && string.Equals(def.modContentPack?.PackageId ?? "Core", packageId,
                    StringComparison.OrdinalIgnoreCase));
        }

        private static void OpenComparisonDefMenu(EquipmentSettingsProfile profile)
        {
            List<FloatMenuOption> options = DefDatabase<ThingDef>.AllDefsListForReading
                .Where(def => def != null && (def.IsApparel || def.IsWeapon))
                .OrderBy(def => def.modContentPack?.Name ?? "Core", StringComparer.OrdinalIgnoreCase)
                .ThenBy(def => def.label ?? def.defName, StringComparer.OrdinalIgnoreCase)
                .Select(def => new FloatMenuOption(
                    (def.modContentPack?.Name ?? "Core") + " / " + def.LabelCap + " [" + def.defName + "]",
                    () =>
                {
                    profile.ComparisonDefName = def.defName;
                    profile.ComparisonDefPackageId = def.modContentPack?.PackageId ?? "Core";
                }))
                .ToList();
            if (options.Count == 0)
                options.Add(new FloatMenuOption("LillyFramework_NoResults".Translate(), null));
            Find.WindowStack.Add(new FloatMenu(options));
        }

        private static void DrawStatCell(
            Rect rect, List<EquipmentStatValue> entries, string statDefName, string key,
            ThingDef comparisonDef, StatDef stat, bool compact)
        {
            EquipmentStatValue entry = entries.FirstOrDefault(item => item.StatDefName == statDefName);
            EquipmentStatMode mode = entry?.Mode ?? EquipmentStatMode.KeepOriginal;
            float availableWidth = Mathf.Max(0f, rect.width - 6f);
            float modeWidth = compact ? Mathf.Min(72f, availableWidth) : 84f;
            float valueWidth = compact ? Mathf.Min(72f, availableWidth) : 76f;
            float modeY = rect.y + (compact ? 2f : 3f);
            float valueY = compact ? rect.y + 27f : modeY;
            Rect modeRect = new Rect(rect.x + 2f, modeY, modeWidth, 22f);
            if (Widgets.ButtonText(modeRect, ModeLabel(mode)))
            {
                mode = (EquipmentStatMode)(((int)mode + 1)
                    % Enum.GetValues(typeof(EquipmentStatMode)).Length);
                if (entry == null)
                {
                    entry = new EquipmentStatValue(statDefName);
                    entries.Add(entry);
                }
                entry.Mode = mode;
            }
            TooltipHandler.TipRegion(modeRect, ModeTooltip(mode));

            Rect valueRect = compact
                ? new Rect(rect.x + 2f, valueY, valueWidth, 22f)
                : new Rect(modeRect.xMax + 4f, valueY, valueWidth, 22f);
            if (mode == EquipmentStatMode.SetValue)
            {
                string bufferKey = "Stat:" + statDefName + ":" + key;
                string value = NumberBuffer(bufferKey, entry.Value);
                value = Widgets.TextField(valueRect, value);
                NumberBuffers[bufferKey] = value;
                if (float.TryParse(value, NumberStyles.Float,
                    CultureInfo.InvariantCulture, out float parsed))
                    entry.Value = parsed;
            }
            else
            {
                GUI.color = Color.gray;
                Widgets.Label(valueRect, mode == EquipmentStatMode.RemoveOriginal
                    ? "LillyFramework_StatModeRemoveShort".Translate()
                    : "LillyFramework_StatModeKeepShort".Translate());
                GUI.color = Color.white;
            }

            Rect compareRect = new Rect(rect.x + 3f, rect.y + (compact ? 53f : 30f),
                Mathf.Max(0f, rect.width - 6f), 18f);
            if (comparisonDef != null)
            {
                float? comparisonValue = GetComparisonStatValue(comparisonDef, stat, key);
                string comparisonText = comparisonValue.HasValue
                    ? "LillyFramework_ComparisonValue".Translate(
                        comparisonValue.Value.ToString("0.###", CultureInfo.InvariantCulture)).ToString()
                    : "LillyFramework_ComparisonMissing".Translate().ToString();
                Widgets.Label(compareRect, Text.ClampTextWithEllipsis(compareRect, comparisonText));
                TooltipHandler.TipRegion(compareRect, comparisonText);
            }
        }

        private static float? GetComparisonStatValue(ThingDef def, StatDef stat, string key)
        {
            if (def == null || stat == null)
                return null;
            IEnumerable<StatModifier> modifiers;
            if (key == "Base")
                modifiers = def.statBases;
            else if (key == "Offset")
                modifiers = def.equippedStatOffsets;
            else
                modifiers = def.GetModExtension<EquipmentStatFactorsExtension>()?.StatFactors;
            StatModifier value = modifiers?.FirstOrDefault(item => item != null && item.stat == stat);
            return value?.value;
        }

        private static string ModeLabel(EquipmentStatMode mode)
        {
            switch (mode)
            {
                case EquipmentStatMode.SetValue: return "LillyFramework_StatModeSetShort".Translate();
                case EquipmentStatMode.RemoveOriginal: return "LillyFramework_StatModeRemoveShort".Translate();
                default: return "LillyFramework_StatModeKeepShort".Translate();
            }
        }

        private static string ModeTooltip(EquipmentStatMode mode)
        {
            switch (mode)
            {
                case EquipmentStatMode.SetValue: return "LillyFramework_SetValue".Translate();
                case EquipmentStatMode.RemoveOriginal: return "LillyFramework_Remove".Translate();
                default: return "LillyFramework_Original".Translate();
            }
        }

        private static List<SelectionItem> CollectTradeTags()
        {
            if (cachedTradeTags != null) return cachedTradeTags;
            return cachedTradeTags = MergeTagItems(DefDatabase<ThingDef>.AllDefsListForReading
                .Where(def => def.tradeTags != null)
                .SelectMany(def => def.tradeTags.Where(tag => !string.IsNullOrWhiteSpace(tag))
                    .Select(tag => new SelectionItem(tag, tag,
                        DefSelectionUtility.GetModGroupLabel(def), DefSelectionUtility.GetModGroupKey(def),
                        BuildThingCategoryEntries(def.thingCategories), def))));
        }

        private static List<SelectionItem> CollectApparelTags()
        {
            if (cachedApparelTags != null) return cachedApparelTags;
            return cachedApparelTags = MergeTagItems(DefDatabase<ThingDef>.AllDefsListForReading
                .Where(def => def.apparel?.tags != null)
                .SelectMany(def => def.apparel.tags.Where(tag => !string.IsNullOrWhiteSpace(tag))
                    .Select(tag => new SelectionItem(tag, tag,
                        DefSelectionUtility.GetModGroupLabel(def), DefSelectionUtility.GetModGroupKey(def),
                        BuildThingCategoryEntries(def.thingCategories), def))));
        }

        private static List<SelectionItem> MergeTagItems(IEnumerable<SelectionItem> source)
        {
            return (source ?? Enumerable.Empty<SelectionItem>())
                .GroupBy(item => item.ModKey + "\\0" + item.Key, StringComparer.Ordinal)
                .Select(group =>
                {
                    SelectionItem first = group.First();
                    return new SelectionItem(first.Key, first.Label, first.ModName, first.ModKey,
                        group.SelectMany(item => item.Categories), first.Source);
                })
                .OrderBy(item => item.ModName, StringComparer.OrdinalIgnoreCase)
                .ThenBy(item => item.Label, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        private static void DrawStringList(
            Rect rect, string listName, List<string> selected, List<SelectionItem> available,
            Func<EquipmentListMode> getMode, Action<EquipmentListMode> setMode,
            EquipmentSettingsContext context)
        {
            float y = rect.y;
            DrawModeAndSearchRow(rect, ref y, listName, getMode, setMode,
                listName, context, out string search);
            DrawSelectionRows(rect, y, listName, selected, available, search, context);
        }

        private static void DrawDefList(
            Rect rect, string listName, List<string> selected, List<Def> available,
            Func<EquipmentListMode> getMode, Action<EquipmentListMode> setMode,
            EquipmentSettingsContext context)
        {
            float y = rect.y;
            DrawModeAndSearchRow(rect, ref y, listName, getMode, setMode,
                listName, context, out string search);
            List<SelectionItem> items = available.Where(def => def != null)
                .Select(def => new SelectionItem(
                    def.defName,
                    def is ThingCategoryDef category
                        ? ThingCategoryHierarchyUtility.GetPath(category)
                        : def.LabelCap.ToString(),
                    DefSelectionUtility.GetModGroupLabel(def), DefSelectionUtility.GetModGroupKey(def),
                    def is ThingCategoryDef itemCategory
                        ? BuildThingCategoryEntries(new[] { itemCategory })
                        : null, def))
                .ToList();
            DrawSelectionRows(rect, y, listName, selected, items, search, context);
        }

        private sealed class SelectionCategory
        {
            public string Key;
            public string Label;
            public string ParentKey;
            public SelectionCategory(string key, string label, string parentKey = null)
            {
                Key = key ?? string.Empty;
                Label = label ?? string.Empty;
                ParentKey = parentKey ?? string.Empty;
            }
        }

        private sealed class SelectionItem
        {
            public string Key;
            public string Label;
            public string ModName;
            public string ModKey;
            public List<SelectionCategory> Categories;
            public object Source;
            public SelectionItem(string key, string label, string modName, string modKey = null,
                IEnumerable<SelectionCategory> categories = null, object source = null)
            {
                Key = key ?? string.Empty;
                Label = label ?? string.Empty;
                ModName = string.IsNullOrWhiteSpace(modName) ? "Core" : modName;
                ModKey = string.IsNullOrWhiteSpace(modKey) ? ModName.Trim().ToLowerInvariant() : modKey;
                Categories = (categories ?? Enumerable.Empty<SelectionCategory>())
                    .Where(item => item != null && !string.IsNullOrWhiteSpace(item.Key))
                    .GroupBy(item => item.Key, StringComparer.Ordinal).Select(group => group.First()).ToList();
                Source = source;
            }
        }

        private sealed class PreparedSelectionTree
        {
            public List<SelectionItem> Source;
            public List<SelectionItem> Items;
            public List<ModCategoryTreeNode> Categories;
            public List<ModCategoryTreeItem<SelectionItem>> TreeItems;
            public HashSet<string> AvailableKeys;
        }

        private static List<SelectionCategory> BuildThingCategoryEntries(IEnumerable<ThingCategoryDef> categories)
        {
            var result = new Dictionary<string, SelectionCategory>(StringComparer.Ordinal);
            foreach (ThingCategoryDef category in categories ?? Enumerable.Empty<ThingCategoryDef>())
            {
                foreach (ThingCategoryDef ancestor in ThingCategoryHierarchyUtility.GetAncestors(category))
                {
                    if (ancestor == null || ancestor == ThingCategoryDefOf.Root) continue;
                    string key = DefIdentity.GetKey(ancestor);
                    if (!string.IsNullOrWhiteSpace(key) && !result.ContainsKey(key))
                        result.Add(key, new SelectionCategory(
                            key,
                            ancestor.LabelCap.ToString(),
                            ancestor.parent == null || ancestor.parent == ThingCategoryDefOf.Root
                                ? null : DefIdentity.GetKey(ancestor.parent)));
                }
            }
            return result.Values.OrderBy(item => item.Label, StringComparer.OrdinalIgnoreCase)
                .ThenBy(item => item.Key, StringComparer.Ordinal).ToList();
        }

        private static List<SelectionCategory> BuildStatCategoryEntries(StatCategoryDef category)
        {
            return category == null ? new List<SelectionCategory>()
                : new List<SelectionCategory> { new SelectionCategory(DefIdentity.GetKey(category), category.LabelCap.ToString()) };
        }

        private static ModCategoryTreeState GetSelectionTreeState(
            string key, EquipmentSettingsContext context)
        {
            if (context == null)
                throw new ArgumentNullException(nameof(context));

            if (!context.SelectionTreeStates.TryGetValue(key, out ModCategoryTreeState state))
                context.SelectionTreeStates[key] = state = new ModCategoryTreeState();
            return state;
        }

        private static bool IsItemSelected(
            SelectionItem item, HashSet<string> selected, Func<SelectionItem, bool> isItemSelected)
        {
            return isItemSelected != null ? isItemSelected(item) : selected.Contains(item.Key);
        }

        private static void DrawSelectionRows(
            Rect rect, float topY, string key, List<string> selected, List<SelectionItem> available,
            string search, EquipmentSettingsContext context = null,
            Func<SelectionItem, bool> isItemSelected = null,
            Action<SelectionItem, bool> setItemSelected = null,
            Action<Rect, SelectionItem, bool, Action<bool>> drawItem = null,
            float itemRowHeight = 25f, Action<Rect> drawItemHeader = null,
            Action<string, bool> setMissingSelection = null,
            Func<string, string> missingItemLabel = null,
            bool showBulkActions = true,
            bool showStatusFilterButtons = false)
        {
            selected ??= new List<string>();
            var current = new HashSet<string>(selected, StringComparer.Ordinal);
            List<SelectionItem> sourceAvailable = available ?? new List<SelectionItem>();

            if (!PreparedSelectionTrees.TryGetValue(key, out PreparedSelectionTree prepared)
                || !ReferenceEquals(prepared.Source, sourceAvailable))
            {
                List<SelectionItem> safeItems = sourceAvailable
                    .Where(item => item != null).ToList();
                List<ModCategoryTreeNode> categoryNodes = safeItems
                    .SelectMany(item => item.Categories)
                    .GroupBy(category => category.Key, StringComparer.Ordinal)
                    .Select(group => group.First())
                    .Select(category => new ModCategoryTreeNode(
                        category.Key, category.Label, category.ParentKey))
                    .ToList();
                List<ModCategoryTreeItem<SelectionItem>> treeItems = safeItems
                    .Select(item => new ModCategoryTreeItem<SelectionItem>(
                        item.Key, item.Label, item.ModKey, item.ModName, item,
                        item.Categories.Select(category => category.Key),
                        item.Categories.Select(category => category.Label)))
                    .ToList();

                prepared = new PreparedSelectionTree
                {
                    Source = sourceAvailable,
                    Items = safeItems,
                    Categories = categoryNodes,
                    TreeItems = treeItems,
                    AvailableKeys = new HashSet<string>(
                        safeItems.Select(item => item.Key), StringComparer.Ordinal)
                };
                PreparedSelectionTrees[key] = prepared;
            }

            List<ModCategoryTreeNode> categoryNodesForDraw = prepared.Categories;
            List<ModCategoryTreeItem<SelectionItem>> treeItemsForDraw = prepared.TreeItems;
            HashSet<string> availableKeys = prepared.AvailableKeys;
            ModCategoryTreeState treeState = GetSelectionTreeState(key, context);
            if (treeState.StatusFilter != DefSelectionFilter.Unselected)
            {
                List<string> missing = selected
                    .Where(name => !string.IsNullOrWhiteSpace(name) && !availableKeys.Contains(name))
                    .Where(name => Matches(search, name, "LillyFramework_MissingDef".Translate().ToString()))
                    .Distinct(StringComparer.Ordinal).ToList();
                if (missing.Count > 0)
                    treeItemsForDraw = new List<ModCategoryTreeItem<SelectionItem>>(prepared.TreeItems);
                foreach (string name in missing)
                {
                    treeItemsForDraw.Add(new ModCategoryTreeItem<SelectionItem>(
                        name,
                        missingItemLabel != null
                            ? missingItemLabel(name)
                            : "LillyFramework_MissingDef".Translate(name).ToString(),
                        "__MISSING__", "Missing",
                        null,
                        searchValues: new[] { name },
                        isMissing: true));
                }
            }

            Func<ModCategoryTreeItem<SelectionItem>, bool> isTreeItemSelected = item =>
                item.IsMissing
                    ? current.Contains(item.Key)
                    : IsItemSelected(item.Value, current, isItemSelected);
            Action<ModCategoryTreeItem<SelectionItem>, bool> setTreeItemSelected = (item, active) =>
            {
                if (item.IsMissing)
                    setMissingSelection?.Invoke(item.Key, active);
                else
                    setItemSelected?.Invoke(item.Value, active);
            };
            Action<Rect, ModCategoryTreeItem<SelectionItem>, bool, Action<bool>> drawTreeItem = null;
            if (drawItem != null)
            {
                drawTreeItem = (itemRect, item, active, setActive) =>
                {
                    if (item.IsMissing)
                    {
                        bool next = active;
                        Widgets.CheckboxLabeled(itemRect, item.Label, ref next);
                        if (next != active) setActive(next);
                    }
                    else
                    {
                        drawItem(itemRect, item.Value, active, setActive);
                    }
                };
            }

            ModCategoryTreeDrawer.Draw(
                new Rect(rect.x, topY, rect.width, Mathf.Max(0f, rect.height - (topY - rect.y))),
                treeItemsForDraw,
                categoryNodesForDraw,
                current,
                treeState,
                search,
                isTreeItemSelected,
                setTreeItemSelected,
                drawTreeItem,
                itemRowHeight,
                drawItemHeader,
                showModColumn: true,
                showBulkActions: showBulkActions,
                showMissingItems: true,
                showStatusFilterButtons: showStatusFilterButtons);

            selected.RemoveAll(name => !current.Contains(name));
            foreach (string name in current)
                if (!selected.Contains(name))
                    selected.Add(name);
        }

        private static void DrawCraftingMaterials(
            Rect rect, EquipmentSettingsProfile profile, EquipmentSettingsContext context)
        {
            float y = rect.y;
            DrawCheckAndSearch(rect, ref y, "LillyFramework_OverrideCraftingCosts".Translate(),
                ref profile.OverrideCraftingCosts, "Materials", context, out string search);
            if (!profile.OverrideCraftingCosts)
            {
                Rect infoRect = new Rect(rect.x, y + 3f, Mathf.Min(rect.width, 480f), 28f);
                Widgets.Label(infoRect, Text.ClampTextWithEllipsis(infoRect,
                    "LillyFramework_KeepOriginalMaterials".Translate()));
                TooltipHandler.TipRegion(infoRect, "LillyFramework_KeepOriginalMaterials".Translate());
                return;
            }
            cachedMaterials ??= DefDatabase<ThingDef>.AllDefsListForReading
                .Where(def => def != null && def.category == ThingCategory.Item)
                .OrderBy(def => def.modContentPack?.Name ?? "Core", StringComparer.OrdinalIgnoreCase)
                .ThenBy(def => def.label, StringComparer.OrdinalIgnoreCase).ToList();
            cachedMaterialSelectionItems ??= cachedMaterials.Select(material => new SelectionItem(
                material.defName, material.LabelCap.ToString(),
                DefSelectionUtility.GetModGroupLabel(material), DefSelectionUtility.GetModGroupKey(material),
                BuildThingCategoryEntries(material.thingCategories), material)).ToList();
            List<SelectionItem> items = cachedMaterialSelectionItems;

            Dictionary<string, EquipmentCraftingCost> costsByDef = profile.CraftingCosts
                .Where(cost => cost != null && !string.IsNullOrWhiteSpace(cost.ThingDefName))
                .GroupBy(cost => cost.ThingDefName, StringComparer.Ordinal)
                .ToDictionary(group => group.Key, group => group.First(), StringComparer.Ordinal);
            HashSet<string> selectedMaterialKeys = new HashSet<string>(
                costsByDef.Keys, StringComparer.Ordinal);
            List<string> selectedKeys = selectedMaterialKeys.ToList();

            DrawSelectionRows(
                new Rect(rect.x, y, rect.width, Mathf.Max(0f, rect.height - (y - rect.y))),
                y, "Materials", selectedKeys, items, search, context,
                isItemSelected: item => selectedMaterialKeys.Contains(item.Key),
                setItemSelected: (item, active) =>
                {
                    if (active)
                    {
                        if (!costsByDef.ContainsKey(item.Key))
                        {
                            EquipmentCraftingCost added = new EquipmentCraftingCost(item.Key, 1);
                            profile.CraftingCosts.Add(added);
                            costsByDef[item.Key] = added;
                            selectedMaterialKeys.Add(item.Key);
                        }
                    }
                    else if (costsByDef.Remove(item.Key))
                    {
                        profile.CraftingCosts.RemoveAll(cost => cost != null && cost.ThingDefName == item.Key);
                        selectedMaterialKeys.Remove(item.Key);
                    }
                },
                drawItem: (itemRect, item, active, setActive) =>
                {
                    costsByDef.TryGetValue(item.Key, out EquipmentCraftingCost entry);
                    bool next = active;
                    float checkWidth = Mathf.Max(80f, itemRect.width * 0.58f);
                    Widgets.CheckboxLabeled(new Rect(itemRect.x + 4f, itemRect.y, checkWidth, itemRect.height),
                        item.Label + " [" + item.Key + "]", ref next);
                    if (next != active) setActive(next);
                    if (next)
                    {
                        costsByDef.TryGetValue(item.Key, out entry);
                        if (entry != null)
                        {
                            float countWidth = Mathf.Min(90f, itemRect.width * 0.24f);
                            Rect countRect = new Rect(itemRect.xMax - countWidth - 6f,
                                itemRect.y + 2f, countWidth, itemRect.height - 4f);
                            Widgets.Label(new Rect(countRect.x - 16f, countRect.y, 14f, countRect.height), "x");
                            string bufferKey = "Material:" + item.Key;
                            string buffer = NumberBuffer(bufferKey, entry.Count);
                            buffer = Widgets.TextField(countRect, buffer);
                            NumberBuffers[bufferKey] = buffer;
                            if (int.TryParse(buffer, NumberStyles.Integer, CultureInfo.InvariantCulture, out int count))
                                entry.Count = Math.Max(1, count);
                        }
                    }
                },
                itemRowHeight: 31f,
                setMissingSelection: (name, active) =>
                {
                    if (!active)
                        profile.CraftingCosts.RemoveAll(cost => cost != null && cost.ThingDefName == name);
                },
                missingItemLabel: name =>
                {
                    EquipmentCraftingCost missing = profile.CraftingCosts
                        .FirstOrDefault(cost => cost != null && cost.ThingDefName == name);
                    return "LillyFramework_MissingMaterial".Translate(name, missing?.Count ?? 0).ToString();
                });
        }

        private static void DrawCraftingOptions(
            Rect rect, EquipmentSettingsProfile profile, EquipmentSettingsContext context)
        {
            float y = rect.y;
            DrawSection(rect, ref y, "LillyFramework_RecipeSettings".Translate());
            DrawIntToggle(rect, ref y, "LillyFramework_OverrideProductCount".Translate(),
                ref profile.OverrideRecipeProductCount, "LillyFramework_ProductCount".Translate(),
                ref profile.RecipeProductCount, 1, int.MaxValue);
            DrawIntToggle(rect, ref y, "LillyFramework_OverrideWorkAmount".Translate(),
                ref profile.OverrideRecipeWorkAmount, "LillyFramework_WorkAmount".Translate(),
                ref profile.RecipeWorkAmount, 1, int.MaxValue);
            DrawIntToggle(rect, ref y, "LillyFramework_OverrideStuffCount".Translate(),
                ref profile.OverrideCostStuffCount, "LillyFramework_StuffCount".Translate(),
                ref profile.CostStuffCount, 0, int.MaxValue);
            DrawCheckAndSearch(rect, ref y, "LillyFramework_OverrideStuffCategories".Translate(),
                ref profile.OverrideStuffCategories, "StuffCategories", context, out string search);
            if (profile.OverrideStuffCategories)
            {
                cachedStuffCategories ??= DefDatabase<StuffCategoryDef>.AllDefsListForReading
                    .OrderBy(def => def.modContentPack?.Name ?? "Core", StringComparer.OrdinalIgnoreCase)
                    .ThenBy(def => def.label, StringComparer.OrdinalIgnoreCase).ToList();
                List<StuffCategoryDef> categories = cachedStuffCategories
                    .Where(def => Matches(search, def.label, def.defName, def.modContentPack?.Name)).ToList();
                DrawSelectionRows(rect, y, "StuffCategories", profile.StuffCategoryDefNames,
                    categories.Select(def => new SelectionItem(
                        def.defName, def.LabelCap.ToString(),
                        DefSelectionUtility.GetModGroupLabel(def),
                        DefSelectionUtility.GetModGroupKey(def), null, def)).ToList(),
                    search, context);
            }
        }

        private static void DrawRecipeWorktables(
            Rect rect, EquipmentSettingsProfile profile, EquipmentSettingsContext context)
        {
            float y = rect.y;
            ModCategoryTreeState searchState = GetSelectionTreeState("RecipeWorktables", context);
            DrawRecipeModeRow(rect, ref y, profile, searchState, out string search);
            cachedWorktables ??= DefDatabase<ThingDef>.AllDefsListForReading
                .Where(def => def != null && def.IsWorkTable)
                .OrderBy(def => def.modContentPack?.Name ?? "Core", StringComparer.OrdinalIgnoreCase)
                .ThenBy(def => def.label, StringComparer.OrdinalIgnoreCase).ToList();

            // A host can explicitly provide its own worktable when the shared cache
            // was built before that host's Defs were available.
            List<ThingDef> worktables = new List<ThingDef>(cachedWorktables);
            if (context?.Host is IEquipmentSettingsWorktableProvider provider)
            {
                foreach (ThingDef additional in provider.GetAdditionalWorktables()
                    ?? Enumerable.Empty<ThingDef>())
                {
                    if (additional != null && additional.IsWorkTable && !worktables.Contains(additional))
                        worktables.Add(additional);
                }
            }

            worktables = worktables
                .OrderBy(def => def.modContentPack?.Name ?? "Core", StringComparer.OrdinalIgnoreCase)
                .ThenBy(def => def.label, StringComparer.OrdinalIgnoreCase)
                .ThenBy(def => def.defName, StringComparer.Ordinal)
                .ToList();

            List<SelectionItem> items = worktables.Select(table => new SelectionItem(
                table.defName, table.LabelCap.ToString(),
                DefSelectionUtility.GetModGroupLabel(table), DefSelectionUtility.GetModGroupKey(table),
                BuildThingCategoryEntries(table.thingCategories), table)).ToList();
            DrawSelectionRows(rect, y, "RecipeWorktables", profile.RecipeUserDefNames,
                items, search, context, showStatusFilterButtons: true);
        }

        private static void DrawRecipeModeRow(
            Rect rect, ref float y, EquipmentSettingsProfile profile,
            ModCategoryTreeState searchState, out string search)
        {
            Widgets.Label(new Rect(rect.x, y, 150f, 25f),
                "LillyFramework_RecipeUserMode".Translate());
            const float modeWidth = 190f;
            Rect button = new Rect(rect.x + 155f, y, modeWidth, 25f);
            if (Widgets.ButtonText(button, RecipeModeLabel(profile.RecipeUserMode)))
                profile.RecipeUserMode = (EquipmentRecipeUserMode)(((int)profile.RecipeUserMode + 1)
                    % Enum.GetValues(typeof(EquipmentRecipeUserMode)).Length);

            float searchX = button.xMax + 8f;
            ModCategoryTreeDrawer.DrawSearchOnly(
                new Rect(searchX, y, ModCategoryTreeDrawer.SearchOnlyPreferredWidth, 24f), searchState);
            search = searchState?.SearchText ?? string.Empty;
            y += 29f;
        }

        private static string RecipeModeLabel(EquipmentRecipeUserMode mode)
        {
            switch (mode)
            {
                case EquipmentRecipeUserMode.Add: return "LillyFramework_Add".Translate();
                case EquipmentRecipeUserMode.Replace: return "LillyFramework_Replace".Translate();
                case EquipmentRecipeUserMode.None: return "LillyFramework_None".Translate();
                default: return "LillyFramework_KeepOriginal".Translate();
            }
        }

        private static void DrawApparelLayers(
            Rect rect, EquipmentSettingsProfile profile, ModContentPack content, EquipmentSettingsContext context)
        {
            float y = rect.y;
            DrawModeAndSearchRow(rect, ref y, "ApparelLayerDef",
                () => profile.ApparelLayerMode, value => profile.ApparelLayerMode = value,
                "ApparelLayers", context, out string search);
            cachedApparelLayers ??= DefDatabase<ApparelLayerDef>.AllDefsListForReading
                .OrderBy(def => def.modContentPack?.Name ?? "Core", StringComparer.OrdinalIgnoreCase)
                .ThenBy(def => def.drawOrder).ThenBy(def => def.label, StringComparer.OrdinalIgnoreCase).ToList();
            List<SelectionItem> items = cachedApparelLayers.Select(layer => new SelectionItem(
                layer.defName,
                layer.LabelCap + " [" + layer.defName + "] (drawOrder " + layer.drawOrder + ")",
                DefSelectionUtility.GetModGroupLabel(layer), DefSelectionUtility.GetModGroupKey(layer),
                null, layer)).ToList();

            float listHeight = Mathf.Clamp(rect.height * 0.58f, 180f, 440f);
            Rect listRect = new Rect(rect.x, y, rect.width, Mathf.Min(listHeight, rect.yMax - y));
            DrawSelectionRows(listRect, y, "ApparelLayers", profile.ApparelLayerDefNames, items, search,
                context);

            float optionsY = listRect.yMax + 6f;
            Rect optionsRect = new Rect(rect.x, optionsY, rect.width, Mathf.Max(0f, rect.yMax - optionsY));
            if (optionsRect.height <= 0f) return;
            float contentHeight = 140f + profile.ApparelLayerDefNames.Count * 27f;
            Rect viewRect = new Rect(0f, 0f, optionsRect.width - 16f,
                Mathf.Max(optionsRect.height, contentHeight));
            Widgets.BeginScrollView(optionsRect, ref layerOptionsScroll, viewRect);
            float rowY = 4f;
            Widgets.Label(new Rect(4f, rowY, viewRect.width - 8f, 22f),
                "LillyFramework_CustomLayer".Translate());
            rowY += 24f;
            DrawCustomLayerFields(new Rect(4f, rowY, viewRect.width - 8f, 100f), profile, content);
            rowY += 108f;
            foreach (string layerName in profile.ApparelLayerDefNames.ToList())
            {
                ApparelLayerDef layer = DefDatabase<ApparelLayerDef>.GetNamedSilentFail(layerName);
                if (layer == null) continue;
                EquipmentLayerDrawOrderSetting setting = profile.LayerDrawOrders
                    .FirstOrDefault(item => item.ApparelLayerDefName == layerName);
                Rect layerLabelRect = new Rect(4f, rowY, 200f, 23f);
                Widgets.Label(layerLabelRect, Text.ClampTextWithEllipsis(layerLabelRect, layer.LabelCap));
                TooltipHandler.TipRegion(layerLabelRect,
                    layer.LabelCap + " [" + layer.defName + "]");
                Rect valueRect = new Rect(210f, rowY, 75f, 23f);
                string bufferKey = "LayerOrder:" + layerName;
                string value = NumberBuffer(bufferKey, setting?.DrawOrder ?? layer.drawOrder);
                value = Widgets.TextField(valueRect, value);
                NumberBuffers[bufferKey] = value;
                if (int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int drawOrder))
                {
                    if (setting == null)
                    {
                        setting = new EquipmentLayerDrawOrderSetting(layerName, drawOrder);
                        profile.LayerDrawOrders.Add(setting);
                    }
                    setting.DrawOrder = drawOrder;
                }
                Rect resetRect = new Rect(293f, rowY, 72f, 23f);
                if (Widgets.ButtonText(resetRect, "LillyFramework_Reset".Translate()))
                {
                    profile.LayerDrawOrders.RemoveAll(item => item.ApparelLayerDefName == layerName);
                    NumberBuffers.Remove(bufferKey);
                }
                TooltipHandler.TipRegion(resetRect, "LillyFramework_Reset".Translate());
                rowY += 26f;
            }
            Widgets.EndScrollView();
        }

        private static string customLayerDefName = string.Empty;
        private static string customLayerLabel = string.Empty;
        private static string customLayerOrder = "0";

        private static void DrawCustomLayerFields(Rect rect, EquipmentSettingsProfile profile, ModContentPack content)
        {
            float y = rect.y;
            float labelWidth = 90f;
            Widgets.Label(new Rect(rect.x, y, labelWidth, 22f), "DefName");
            customLayerDefName = Widgets.TextField(new Rect(rect.x + labelWidth, y, 320f, 22f), customLayerDefName);
            y += 24f;
            Widgets.Label(new Rect(rect.x, y, labelWidth, 22f), "Label");
            customLayerLabel = Widgets.TextField(new Rect(rect.x + labelWidth, y, 320f, 22f), customLayerLabel);
            y += 24f;
            Widgets.Label(new Rect(rect.x, y, labelWidth, 22f), "drawOrder");
            customLayerOrder = Widgets.TextField(new Rect(rect.x + labelWidth, y, 70f, 22f), customLayerOrder);
            Rect createRect = new Rect(rect.x + labelWidth + 76f, y, 120f, 22f);
            if (Widgets.ButtonText(createRect, "LillyFramework_CreateLayer".Translate()))
            {
                if (!int.TryParse(customLayerOrder, NumberStyles.Integer, CultureInfo.InvariantCulture, out int order))
                    order = 0;
                var definition = new EquipmentCustomApparelLayer
                {
                    DefName = (customLayerDefName ?? string.Empty).Trim(),
                    Label = (customLayerLabel ?? string.Empty).Trim(),
                    DrawOrder = order
                };
                if (EquipmentApparelLayerManager.TryRegister(definition, content, out ApparelLayerDef layer, out string error))
                {
                    profile.CustomApparelLayers.Add(definition);
                    if (!profile.ApparelLayerDefNames.Contains(layer.defName))
                        profile.ApparelLayerDefNames.Add(layer.defName);
                    if (cachedApparelLayers != null && !cachedApparelLayers.Contains(layer))
                    {
                        cachedApparelLayers.Add(layer);
                        cachedApparelLayers = cachedApparelLayers
                            .OrderBy(item => item.modContentPack?.Name ?? "Core", StringComparer.OrdinalIgnoreCase)
                            .ThenBy(item => item.drawOrder)
                            .ThenBy(item => item.label, StringComparer.OrdinalIgnoreCase)
                            .ToList();
                    }
                    customLayerDefName = string.Empty;
                    customLayerLabel = string.Empty;
                    customLayerOrder = "0";
                }
                else
                {
                    Messages.Message(error, MessageTypeDefOf.RejectInput, false);
                }
            }
        }

        private static void DrawApparelAppearance(
            Rect rect, EquipmentSettingsProfile profile, EquipmentSettingsContext context)
        {
            float y = rect.y;
            DrawSection(rect, ref y, "LillyFramework_ApparelAppearanceSettings".Translate());
            DrawAppearanceCheck(rect, ref y,
                "LillyFramework_RemoveCompColorable".Translate(),
                ref profile.RemoveCompColorable, context);
            DrawAppearanceCheck(rect, ref y,
                "LillyFramework_HideBaseBodyWhenWorn".Translate(),
                ref profile.HideBaseBodyWhenWorn, context);
            DrawAppearanceCheck(rect, ref y,
                "LillyFramework_OverrideUseIngredientsForColor".Translate(),
                ref profile.OverrideUseIngredientsForColor, context);
            if (profile.OverrideUseIngredientsForColor)
                DrawAppearanceCheck(rect, ref y,
                    "LillyFramework_UseIngredientsForColor".Translate(),
                    ref profile.UseIngredientsForColor, context);
        }

        private static void DrawAppearanceCheck(
            Rect rect, ref float y, string label, ref bool value, EquipmentSettingsContext context)
        {
            bool previous = value;
            Rect row = DrawCheck(rect, ref y, label, ref value);
            TooltipHandler.TipRegion(row, "LillyFramework_ApparelAppearanceDescription".Translate());
            if (previous != value) context?.Host?.WriteSettings();
        }

        private static void DrawWeapon(Rect rect, EquipmentSettingsProfile profile)
        {
            float y = rect.y;
            DrawSection(rect, ref y, "LillyFramework_MeleeSettings".Translate());
            DrawFloatToggle(rect, ref y, "LillyFramework_MeleePower".Translate(),
                ref profile.OverrideMeleePower, ref profile.MeleePower);
            DrawFloatToggle(rect, ref y, "LillyFramework_ArmorPenetration".Translate(),
                ref profile.OverrideMeleeArmorPenetration, ref profile.MeleeArmorPenetration);
            DrawFloatToggle(rect, ref y, "LillyFramework_MeleeCooldown".Translate(),
                ref profile.OverrideMeleeCooldown, ref profile.MeleeCooldown);
            DrawSection(rect, ref y, "LillyFramework_RangedSettings".Translate());
            DrawFloatToggle(rect, ref y, "LillyFramework_Range".Translate(),
                ref profile.OverrideRangedRange, ref profile.RangedRange);
            DrawIntToggle(rect, ref y, "LillyFramework_OverrideBurstCount".Translate(),
                ref profile.OverrideBurstShotCount, "LillyFramework_BurstCount".Translate(),
                ref profile.BurstShotCount, 1, int.MaxValue);
            DrawFloatToggle(rect, ref y, "LillyFramework_Warmup".Translate(),
                ref profile.OverrideRangedWarmup, ref profile.RangedWarmup);
            DrawFloatToggle(rect, ref y, "LillyFramework_RangedCooldown".Translate(),
                ref profile.OverrideRangedCooldown, ref profile.RangedCooldown);
        }

        private static void DrawModeAndSearchRow(
            Rect rect, ref float y, string label, Func<EquipmentListMode> getMode,
            Action<EquipmentListMode> setMode, string searchKey, EquipmentSettingsContext context,
            out string search)
        {
            Rect labelRect = new Rect(rect.x, y, 160f, 25f);
            Widgets.Label(labelRect, Text.ClampTextWithEllipsis(labelRect,
                label + " / " + "LillyFramework_ApplyMode".Translate()));
            TooltipHandler.TipRegion(labelRect, label + " / " + "LillyFramework_ApplyMode".Translate());
            Rect modeRect = new Rect(rect.x + 165f, y, 180f, 25f);
            EquipmentListMode mode = getMode();
            if (Widgets.ButtonText(modeRect, ListModeLabel(mode)))
                setMode((EquipmentListMode)(((int)mode + 1) % Enum.GetValues(typeof(EquipmentListMode)).Length));
            TooltipHandler.TipRegion(modeRect, ListModeLabel(mode));

            ModCategoryTreeState state = GetSelectionTreeState(searchKey, context);
            float searchX = modeRect.xMax + 12f;
            ModCategoryTreeDrawer.DrawSearchAndFilter(
                new Rect(searchX, y, ModCategoryTreeDrawer.SearchAndFilterPreferredWidth, 24f), state);
            search = state.SearchText ?? string.Empty;
            y += 30f;
        }

        private static void DrawCheckAndSearch(
            Rect rect, ref float y, string label, ref bool value,
            string searchKey, EquipmentSettingsContext context, out string search)
        {
            Rect labelRect = DrawCheck(rect, ref y, label, ref value, 330f, advance: false);
            if (value)
            {
                ModCategoryTreeState state = GetSelectionTreeState(searchKey, context);
                float searchX = rect.x + 365f;
                ModCategoryTreeDrawer.DrawSearchAndFilter(
                    new Rect(searchX, y, ModCategoryTreeDrawer.SearchAndFilterPreferredWidth, 24f), state);
                search = state.SearchText ?? string.Empty;
            }
            else
            {
                search = string.Empty;
            }
            y += 29f;
            TooltipHandler.TipRegion(labelRect, label);
        }

        private static string ListModeLabel(EquipmentListMode mode)
        {
            switch (mode)
            {
                case EquipmentListMode.Add: return "LillyFramework_Add".Translate();
                case EquipmentListMode.Replace: return "LillyFramework_Replace".Translate();
                case EquipmentListMode.Remove: return "LillyFramework_Remove".Translate();
                default: return "LillyFramework_KeepOriginal".Translate();
            }
        }

        private static void DrawSearchRow(
            Rect rect, ref float y, string key, EquipmentSettingsContext context, out string search)
        {
            ModCategoryTreeState state = GetSelectionTreeState(key, context);
            ModCategoryTreeDrawer.DrawSearchAndFilter(
                new Rect(rect.x, y, ModCategoryTreeDrawer.SearchAndFilterPreferredWidth, 24f), state);
            search = state.SearchText ?? string.Empty;
            y += 29f;
        }

        private static string NumberBuffer(string key, int value)
        {
            if (!NumberBuffers.TryGetValue(key, out string buffer))
                NumberBuffers[key] = buffer = value.ToString(CultureInfo.InvariantCulture);
            return buffer;
        }

        private static string NumberBuffer(string key, float value)
        {
            if (!NumberBuffers.TryGetValue(key, out string buffer))
                NumberBuffers[key] = buffer = value.ToString(CultureInfo.InvariantCulture);
            return buffer;
        }

        private static bool Matches(string search, params string[] values)
        {
            if (string.IsNullOrWhiteSpace(search))
                return true;
            return values.Any(value => !string.IsNullOrEmpty(value)
                && value.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0);
        }

        private static void DrawSection(Rect rect, ref float y, string title)
        {
            Rect titleRect = new Rect(rect.x, y, Mathf.Min(rect.width, 480f), 25f);
            Widgets.Label(titleRect, Text.ClampTextWithEllipsis(titleRect, title));
            TooltipHandler.TipRegion(titleRect, title);
            y += 27f;
            Widgets.DrawLineHorizontal(rect.x, y, rect.width);
            y += 5f;
        }

        private static Rect DrawCheck(
            Rect rect, ref float y, string label, ref bool value,
            float labelWidth = 420f, bool advance = true)
        {
            const float checkboxSize = 24f;
            Rect row = new Rect(rect.x, y, Mathf.Min(rect.width, labelWidth + checkboxSize), 25f);
            Rect checkboxRect = new Rect(rect.x, y + 1f, checkboxSize, checkboxSize);
            Widgets.Checkbox(new Vector2(checkboxRect.x, checkboxRect.y), ref value);
            Rect labelRect = new Rect(rect.x + checkboxSize + 4f, y,
                Mathf.Max(0f, row.width - checkboxSize - 4f), 25f);
            Widgets.Label(labelRect, Text.ClampTextWithEllipsis(labelRect, label));
            TooltipHandler.TipRegion(labelRect, label);
            if (advance) y += 27f;
            return labelRect;
        }

        private static void DrawTextRow(
            Rect rect, ref float y, string label, ref string value, bool multiline = false)
        {
            const float labelWidth = 170f;
            float inputWidth = multiline ? 520f : 420f;
            Rect labelRect = new Rect(rect.x, y, labelWidth, multiline ? 48f : 25f);
            Widgets.Label(labelRect, label);
            TooltipHandler.TipRegion(labelRect, label);
            Rect input = new Rect(rect.x + labelWidth + 4f, y,
                Mathf.Min(inputWidth, Mathf.Max(0f, rect.width - labelWidth - 4f)),
                multiline ? 48f : 25f);
            value = Widgets.TextField(input, value ?? string.Empty);
            y += multiline ? 52f : 28f;
        }

        private static void DrawIntRow(Rect rect, ref float y, string label, ref int value, int min, int max)
        {
            const float labelWidth = 170f;
            Rect labelRect = new Rect(rect.x, y, labelWidth, 25f);
            Widgets.Label(labelRect, label);
            TooltipHandler.TipRegion(labelRect, label);
            string key = "Int:" + label;
            string buffer = NumberBuffer(key, value);
            buffer = Widgets.TextField(new Rect(rect.x + labelWidth + 4f, y, 120f, 25f), buffer);
            NumberBuffers[key] = buffer;
            if (int.TryParse(buffer, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed))
                value = Math.Max(min, Math.Min(max, parsed));
            y += 28f;
        }

        private static void DrawIntToggle(
            Rect rect, ref float y, string overrideLabel, ref bool enabled,
            string valueLabel, ref int value, int min, int max)
        {
            Rect labelRect = DrawCheck(rect, ref y, overrideLabel, ref enabled, 330f, advance: false);
            if (enabled)
            {
                const float valueLabelWidth = 64f;
                Widgets.Label(new Rect(rect.x + 360f, y, valueLabelWidth, 25f), valueLabel);
                string key = "Int:" + valueLabel;
                string buffer = NumberBuffer(key, value);
                Rect inputRect = new Rect(rect.x + 430f, y, 96f, 25f);
                buffer = Widgets.TextField(inputRect, buffer);
                NumberBuffers[key] = buffer;
                if (int.TryParse(buffer, NumberStyles.Integer,
                    CultureInfo.InvariantCulture, out int parsed))
                    value = Math.Max(min, Math.Min(max, parsed));
                TooltipHandler.TipRegion(inputRect, valueLabel);
            }
            y += 27f;
            TooltipHandler.TipRegion(labelRect, overrideLabel);
        }

        private static void DrawFloatToggle(
            Rect rect, ref float y, string label, ref bool enabled, ref float value)
        {
            Rect labelRect = DrawCheck(rect, ref y, label, ref enabled, 330f, advance: false);
            if (enabled)
            {
                Widgets.Label(new Rect(rect.x + 360f, y, 64f, 25f),
                    "LillyFramework_Value".Translate());
                string key = "Float:" + label;
                string buffer = NumberBuffer(key, value);
                Rect inputRect = new Rect(rect.x + 430f, y, 96f, 25f);
                buffer = Widgets.TextField(inputRect, buffer);
                NumberBuffers[key] = buffer;
                if (float.TryParse(buffer, NumberStyles.Float,
                    CultureInfo.InvariantCulture, out float parsed))
                    value = parsed;
                TooltipHandler.TipRegion(inputRect, label);
            }
            y += 27f;
            TooltipHandler.TipRegion(labelRect, label);
        }
    }
}