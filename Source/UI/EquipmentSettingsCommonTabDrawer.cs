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
        private static readonly Dictionary<string, string> SearchBuffers =
            new Dictionary<string, string>(StringComparer.Ordinal);
        private static readonly Dictionary<string, string> NumberBuffers =
            new Dictionary<string, string>(StringComparer.Ordinal);
        private static readonly Dictionary<string, string> ListTemplateNameBuffers =
            new Dictionary<string, string>(StringComparer.Ordinal);
        private static Vector2 layerOptionsScroll;
        private static string commonStatTemplateNameBuffer = string.Empty;
        private const string AllSelectionModsKey = "__ALL_SELECTION_MODS__";
        private const string AllSelectionCategoriesKey = "__ALL_SELECTION_CATEGORIES__";
        private const string UncategorizedSelectionCategoryKey = "__UNCATEGORIZED_SELECTION_CATEGORY__";
        private static readonly Dictionary<string, DefSelectionFilter> SelectionFilters = new Dictionary<string, DefSelectionFilter>(StringComparer.Ordinal);
        private static readonly Dictionary<string, string> SelectedModByList = new Dictionary<string, string>(StringComparer.Ordinal);
        private static readonly Dictionary<string, string> SelectedCategoryByList = new Dictionary<string, string>(StringComparer.Ordinal);
        private static readonly Dictionary<string, Vector2> ModScrollByList = new Dictionary<string, Vector2>(StringComparer.Ordinal);
        private static readonly Dictionary<string, Vector2> CategoryScrollByList = new Dictionary<string, Vector2>(StringComparer.Ordinal);
        private static readonly Dictionary<string, Vector2> ItemScrollByList = new Dictionary<string, Vector2>(StringComparer.Ordinal);
        private static List<StatDef> cachedStats;
        private static List<ThingDef> cachedMaterials;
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
                    DrawApparelAppearance(rect, profile);
                    break;
            }
        }

        private static void DrawGeneral(Rect rect, EquipmentSettingsProfile profile)
        {
            float y = rect.y;
            DrawSection(rect.width, ref y, "LillyFramework_GeneralSettings".Translate());
            DrawTextRow(rect.width, ref y, "LillyFramework_ProfileName".Translate(), ref profile.Name);
            DrawCheck(rect.width, ref y, "LillyFramework_OverrideDescription".Translate(), ref profile.OverrideDescription);
            if (profile.OverrideDescription)
                DrawTextRow(rect.width, ref y, "LillyFramework_Description".Translate(), ref profile.Description, true);
            DrawCheck(rect.width, ref y, "LillyFramework_OverrideStackLimit".Translate(), ref profile.OverrideStackLimit);
            if (profile.OverrideStackLimit)
                DrawIntRow(rect.width, ref y, "LillyFramework_StackLimit".Translate(),
                    ref profile.StackLimit, 1, int.MaxValue);
            DrawCheck(rect.width, ref y, "LillyFramework_AppendLabelSuffix".Translate(),
                ref profile.AppendLabelSuffix);
            if (profile.AppendLabelSuffix)
                DrawTextRow(rect.width, ref y, "LillyFramework_LabelSuffix".Translate(), ref profile.LabelSuffix);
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
            DrawCheck(rect.width, ref y, "LillyFramework_ClearOriginalStats".Translate(), ref profile.ClearOriginalStats);
            DrawSearchRow(rect, ref y, "Stats", out string search);

            StatBasesForCurrentProfile = profile.StatBases;
            StatFactorsForCurrentProfile = profile.StatFactors;
            StatOffsetsForCurrentProfile = profile.StatOffsets;
            ThingDef comparisonDef = ResolveComparisonDef(profile);
            float toolY = y;
            float compareWidth = Mathf.Min(230f, rect.width * 0.24f);
            string compareLabel = comparisonDef == null
                ? "LillyFramework_ChooseComparisonDef".Translate()
                : comparisonDef.LabelCap + " [" + comparisonDef.defName + "]";
            if (Widgets.ButtonText(new Rect(rect.x, toolY, compareWidth, 24f), compareLabel))
                OpenComparisonDefMenu(profile);
            if (Widgets.ButtonText(new Rect(rect.x + compareWidth + 4f, toolY, 58f, 24f),
                "LillyFramework_ClearComparison".Translate()))
            {
                profile.ComparisonDefName = string.Empty;
                profile.ComparisonDefPackageId = string.Empty;
            }

            if (context.Host is IEquipmentSettingsPresetLibraryHost presetHost)
            {
                float templateX = rect.x + compareWidth + 68f;
                float nameWidth = Mathf.Clamp(rect.width - (templateX - rect.x) - 150f, 95f, 160f);
                commonStatTemplateNameBuffer = Widgets.TextField(
                    new Rect(templateX, toolY, nameWidth, 24f), commonStatTemplateNameBuffer);
                float buttonX = templateX + nameWidth + 4f;
                if (Widgets.ButtonText(new Rect(buttonX, toolY, 65f, 24f),
                    "LillyFramework_SaveCommonStats".Translate()))
                {
                    presetHost.PresetLibrary.SharedTemplates.SaveCommonStats(profile, commonStatTemplateNameBuffer);
                    hostWriteSettings(context);
                    commonStatTemplateNameBuffer = string.Empty;
                }
                buttonX += 69f;
                if (Widgets.ButtonText(new Rect(buttonX, toolY, 66f, 24f),
                    "LillyFramework_LoadCommonStats".Translate()))
                {
                    List<FloatMenuOption> options = presetHost.PresetLibrary.SharedTemplates.CommonStatTemplates
                        .Select(item => new FloatMenuOption(item.Name, () =>
                        {
                            presetHost.PresetLibrary.SharedTemplates.ApplyCommonStats(profile, item.Id);
                            hostWriteSettings(context);
                        })).ToList();
                    if (options.Count == 0)
                        options.Add(new FloatMenuOption("LillyFramework_NoTemplates".Translate(), null));
                    Find.WindowStack.Add(new FloatMenu(options));
                }
            }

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

            DrawSelectionRows(
                new Rect(rect.x, y, rect.width, Mathf.Max(0f, rect.height - (y - rect.y))),
                y, "Stats", activeStats, items, search, null,
                isItemSelected: item => IsStatConfigured((StatDef)item.Source),
                drawItem: (itemRect, item, active, setActive) =>
                {
                    StatDef stat = (StatDef)item.Source;
                    float labelWidth = Mathf.Clamp(itemRect.width * 0.27f, 110f, 180f);
                    float cellWidth = Mathf.Max(0f, (itemRect.width - labelWidth - 8f) / 3f);
                    Widgets.Label(new Rect(itemRect.x + 4f, itemRect.y + 4f,
                        labelWidth - 8f, itemRect.height - 8f), (stat.label ?? stat.defName) + "\n" + stat.defName);
                    float cellX = itemRect.x + labelWidth;
                    DrawStatCell(new Rect(cellX, itemRect.y, cellWidth, itemRect.height),
                        profile.StatBases, stat.defName, "Base", comparisonDef, stat);
                    cellX += cellWidth;
                    DrawStatCell(new Rect(cellX, itemRect.y, cellWidth, itemRect.height),
                        profile.StatFactors, stat.defName, "Factor", comparisonDef, stat);
                    cellX += cellWidth;
                    DrawStatCell(new Rect(cellX, itemRect.y, cellWidth, itemRect.height),
                        profile.StatOffsets, stat.defName, "Offset", comparisonDef, stat);
                },
                itemRowHeight: 72f,
                drawItemHeader: header =>
                {
                    float labelWidth = Mathf.Clamp(header.width * 0.27f, 110f, 180f);
                    float cellWidth = Mathf.Max(0f, (header.width - labelWidth - 8f) / 3f);
                    Widgets.Label(new Rect(header.x + 4f, header.y, labelWidth - 8f, 22f), "StatDef");
                    Widgets.Label(new Rect(header.x + labelWidth, header.y, cellWidth, 22f), "Base");
                    Widgets.Label(new Rect(header.x + labelWidth + cellWidth, header.y, cellWidth, 22f), "Factor");
                    Widgets.Label(new Rect(header.x + labelWidth + cellWidth * 2f, header.y, cellWidth, 22f), "Offset");
                },
                useListTemplateToolbar: false);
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
            Rect rect,
            List<EquipmentStatValue> entries,
            string statDefName,
            string key,
            ThingDef comparisonDef,
            StatDef stat)
        {
            EquipmentStatValue entry = entries.FirstOrDefault(item => item.StatDefName == statDefName);
            EquipmentStatMode mode = entry?.Mode ?? EquipmentStatMode.KeepOriginal;
            Rect modeRect = new Rect(rect.x + 2f, rect.y + 2f, rect.width - 4f, 21f);
            if (Widgets.ButtonText(modeRect, ModeLabel(mode)))
            {
                mode = (EquipmentStatMode)(((int)mode + 1) % Enum.GetValues(typeof(EquipmentStatMode)).Length);
                if (entry == null)
                {
                    entry = new EquipmentStatValue(statDefName);
                    entries.Add(entry);
                }
                entry.Mode = mode;
            }

            Rect valueRect = new Rect(rect.x + 2f, rect.y + 25f, rect.width - 4f, 21f);
            if (mode == EquipmentStatMode.SetValue)
            {
                string bufferKey = "Stat:" + statDefName + ":" + key;
                string value = NumberBuffer(bufferKey, entry.Value);
                value = Widgets.TextField(valueRect, value);
                NumberBuffers[bufferKey] = value;
                if (float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out float parsed))
                    entry.Value = parsed;
            }
            else
            {
                GUI.color = Color.gray;
                Widgets.Label(valueRect, mode == EquipmentStatMode.RemoveOriginal
                    ? "LillyFramework_Removed".Translate()
                    : "LillyFramework_Original".Translate());
                GUI.color = Color.white;
            }

            Rect compareRect = new Rect(rect.x + 3f, rect.y + 48f, rect.width - 6f, 18f);
            if (comparisonDef != null)
            {
                float? comparisonValue = GetComparisonStatValue(comparisonDef, stat, key);
                GUI.color = Color.gray;
                Widgets.Label(compareRect, comparisonValue.HasValue
                    ? "LillyFramework_ComparisonValue".Translate(comparisonValue.Value.ToString("0.###", CultureInfo.InvariantCulture))
                    : "LillyFramework_ComparisonMissing".Translate());
                GUI.color = Color.white;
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

        private static void hostWriteSettings(EquipmentSettingsContext context)
        {
            context?.Host?.WriteSettings();
        }

        private static string ModeLabel(EquipmentStatMode mode)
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
            DrawModeRow(rect.width, ref y, listName, getMode, setMode);
            DrawSearchRow(rect, ref y, listName, out string search);
            DrawSelectionRows(rect, y, listName, selected, available, search, context);
        }

        private static void DrawDefList(
            Rect rect, string listName, List<string> selected, List<Def> available,
            Func<EquipmentListMode> getMode, Action<EquipmentListMode> setMode,
            EquipmentSettingsContext context)
        {
            float y = rect.y;
            DrawModeRow(rect.width, ref y, listName, getMode, setMode);
            DrawSearchRow(rect, ref y, listName, out string search);
            List<SelectionItem> items = available.Where(def => def != null)
                .Select(def => new SelectionItem(
                    def.defName,
                    def is ThingCategoryDef category
                        ? ThingCategoryHierarchyUtility.GetPath(category)
                        : def.LabelCap.ToString(),
                    DefSelectionUtility.GetModGroupLabel(def),
                    DefSelectionUtility.GetModGroupKey(def),
                    def is ThingCategoryDef itemCategory
                        ? BuildThingCategoryEntries(new[] { itemCategory })
                        : null, def))
                .ToList();
            DrawSelectionRows(rect, y, listName, selected, items, search, context);
        }

        private static void DrawListTemplateToolbar(
            Rect rect,
            string listType,
            List<string> values,
            EquipmentSettingsContext context)
        {
            if (!(context?.Host is IEquipmentSettingsPresetLibraryHost host))
                return;

            if (!ListTemplateNameBuffers.TryGetValue(listType, out string name))
                ListTemplateNameBuffers[listType] = name = string.Empty;
            float nameWidth = Mathf.Clamp(rect.width * 0.42f, 100f, 180f);
            name = Widgets.TextField(new Rect(rect.x, rect.y, nameWidth, rect.height), name);
            ListTemplateNameBuffers[listType] = name;
            float x = rect.x + nameWidth + 5f;
            if (Widgets.ButtonText(new Rect(x, rect.y, 68f, rect.height),
                "LillyFramework_SaveTemplate".Translate()))
            {
                host.PresetLibrary.SharedTemplates.SaveListTemplate(listType, name, values);
                host.WriteSettings();
                ListTemplateNameBuffers[listType] = string.Empty;
            }
            x += 72f;
            if (Widgets.ButtonText(new Rect(x, rect.y, 74f, rect.height),
                "LillyFramework_LoadTemplate".Translate()))
            {
                List<EquipmentNamedListTemplate> templates = host.PresetLibrary.SharedTemplates.ListTemplates
                    .Where(item => item.ListType == listType).ToList();
                List<FloatMenuOption> options = templates.Select(item =>
                    new FloatMenuOption(item.Name, () =>
                    {
                        values.Clear();
                        values.AddRange(item.Values ?? new List<string>());
                        host.WriteSettings();
                    })).ToList();
                if (options.Count == 0)
                    options.Add(new FloatMenuOption("LillyFramework_NoTemplates".Translate(), null));
                Find.WindowStack.Add(new FloatMenu(options));
            }
        }

        private static void DrawCraftingCostTemplateToolbar(
            Rect rect,
            EquipmentSettingsProfile profile,
            EquipmentSettingsContext context)
        {
            if (!(context?.Host is IEquipmentSettingsPresetLibraryHost host))
                return;

            const string listType = "CraftingMaterials";
            if (!ListTemplateNameBuffers.TryGetValue(listType, out string name))
                ListTemplateNameBuffers[listType] = name = string.Empty;
            float nameWidth = Mathf.Clamp(rect.width * 0.42f, 100f, 180f);
            name = Widgets.TextField(new Rect(rect.x, rect.y, nameWidth, rect.height), name);
            ListTemplateNameBuffers[listType] = name;
            float x = rect.x + nameWidth + 5f;
            if (Widgets.ButtonText(new Rect(x, rect.y, 68f, rect.height),
                "LillyFramework_SaveTemplate".Translate()))
            {
                host.PresetLibrary.SharedTemplates.SaveCraftingCostTemplate(name, profile.CraftingCosts);
                host.WriteSettings();
                ListTemplateNameBuffers[listType] = string.Empty;
            }
            x += 72f;
            if (Widgets.ButtonText(new Rect(x, rect.y, 74f, rect.height),
                "LillyFramework_LoadTemplate".Translate()))
            {
                List<EquipmentNamedListTemplate> templates = host.PresetLibrary.SharedTemplates.ListTemplates
                    .Where(item => item.ListType == listType).ToList();
                List<FloatMenuOption> options = templates.Select(item =>
                    new FloatMenuOption(item.Name, () =>
                    {
                        profile.CraftingCosts = (item.CraftingCosts ?? new List<EquipmentCraftingCost>())
                            .Where(cost => cost != null)
                            .Select(cost => new EquipmentCraftingCost(cost.ThingDefName, cost.Count)).ToList();
                        host.WriteSettings();
                    })).ToList();
                if (options.Count == 0)
                    options.Add(new FloatMenuOption("LillyFramework_NoTemplates".Translate(), null));
                Find.WindowStack.Add(new FloatMenu(options));
            }
        }

        private sealed class SelectionCategory
        {
            public string Key;
            public string Label;
            public SelectionCategory(string key, string label)
            {
                Key = key ?? string.Empty;
                Label = label ?? string.Empty;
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

        private sealed class SelectionGroup
        {
            public string Key;
            public string Label;
            public List<SelectionItem> Items;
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
                        result.Add(key, new SelectionCategory(key, ThingCategoryHierarchyUtility.GetPath(ancestor)));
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

        private static DefSelectionFilter GetSelectionFilter(string key)
        {
            return SelectionFilters.TryGetValue(key, out DefSelectionFilter filter)
                ? filter : DefSelectionFilter.All;
        }

        private static string SelectionFilterLabel(DefSelectionFilter filter)
        {
            switch (filter)
            {
                case DefSelectionFilter.Selected: return "LillyFramework_FilterActive".Translate();
                case DefSelectionFilter.Unselected: return "LillyFramework_FilterInactive".Translate();
                default: return "LillyFramework_FilterAll".Translate();
            }
        }

        private static void DrawSelectionFilterButton(Rect rect, string key)
        {
            DefSelectionFilter filter = GetSelectionFilter(key);
            if (!Widgets.ButtonText(rect, SelectionFilterLabel(filter))) return;
            SelectionFilters[key] = filter == DefSelectionFilter.All
                ? DefSelectionFilter.Selected
                : filter == DefSelectionFilter.Selected
                    ? DefSelectionFilter.Unselected : DefSelectionFilter.All;
            SelectedModByList[key] = AllSelectionModsKey;
            SelectedCategoryByList[key] = AllSelectionCategoriesKey;
            ModScrollByList[key] = Vector2.zero;
            CategoryScrollByList[key] = Vector2.zero;
            ItemScrollByList[key] = Vector2.zero;
        }

        private static bool IsItemSelected(
            SelectionItem item, HashSet<string> selected, Func<SelectionItem, bool> isItemSelected)
        {
            return isItemSelected != null ? isItemSelected(item) : selected.Contains(item.Key);
        }

        private static void DrawSelectionGroupColumn(
            Rect rect, string title, string allLabel, List<SelectionGroup> groups,
            string selectedKey, Action<string> selectKey, Func<SelectionItem, bool> isSelected,
            ref Vector2 scroll)
        {
            Widgets.DrawMenuSection(rect);
            Rect inner = rect.ContractedBy(4f);
            Widgets.Label(new Rect(inner.x, inner.y, inner.width, 22f), title);
            Rect listRect = new Rect(inner.x, inner.y + 24f, inner.width, Mathf.Max(0f, inner.height - 24f));
            const float rowHeight = 27f;
            Rect viewRect = new Rect(0f, 0f, Mathf.Max(0f, listRect.width - 16f),
                Mathf.Max(listRect.height, (groups.Count + 1) * rowHeight + 4f));
            Widgets.BeginScrollView(listRect, ref scroll, viewRect);
            DrawSelectionGroupRow(new Rect(0f, 0f, viewRect.width, rowHeight),
                allLabel, groups.SelectMany(group => group.Items).ToList(),
                selectedKey == AllSelectionModsKey || selectedKey == AllSelectionCategoriesKey,
                selectKey, AllSelectionModsKey, isSelected);
            int firstRow = Mathf.Max(0, Mathf.FloorToInt(scroll.y / rowHeight) - 1);
            int lastRow = Mathf.Min(groups.Count, Mathf.CeilToInt((scroll.y + listRect.height) / rowHeight));
            for (int i = firstRow; i < lastRow; i++)
            {
                SelectionGroup group = groups[i];
                DrawSelectionGroupRow(new Rect(0f, (i + 1) * rowHeight, viewRect.width, rowHeight),
                    group.Label, group.Items, selectedKey == group.Key, selectKey, group.Key, isSelected);
            }
            if (groups.Count == 0)
                Widgets.Label(new Rect(4f, rowHeight + 2f, viewRect.width - 8f, 24f),
                    "LillyFramework_NoResults".Translate());
            Widgets.EndScrollView();
        }

        private static void DrawSelectionGroupRow(
            Rect rect, string label, List<SelectionItem> items, bool active,
            Action<string> selectKey, string key, Func<SelectionItem, bool> isSelected)
        {
            if (active) Widgets.DrawHighlight(rect);
            int total = items.Select(item => item.Key).Distinct(StringComparer.Ordinal).Count();
            int selectedCount = items.GroupBy(item => item.Key, StringComparer.Ordinal).Count(group => group.Any(isSelected));
            Rect labelRect = new Rect(rect.x + 4f, rect.y + 1f,
                Mathf.Max(0f, rect.width - 8f), rect.height - 2f);
            string text = label + " (" + selectedCount + "/" + total + ")";
            Widgets.Label(labelRect, Text.ClampTextWithEllipsis(labelRect, text));
            if (Widgets.ButtonInvisible(rect)) selectKey?.Invoke(key);
            TooltipHandler.TipRegion(rect, text);
        }

        private static void DrawSelectionRows(
            Rect rect, float topY, string key, List<string> selected, List<SelectionItem> available,
            string search, EquipmentSettingsContext context = null,
            Func<SelectionItem, bool> isItemSelected = null,
            Action<SelectionItem, bool> setItemSelected = null,
            Action<Rect, SelectionItem, bool, Action<bool>> drawItem = null,
            float itemRowHeight = 25f, Action<Rect> drawItemHeader = null,
            bool useListTemplateToolbar = true, string templateListType = null,
            Action<string, bool> setMissingSelection = null,
            Func<string, string> missingItemLabel = null)
        {
            if (useListTemplateToolbar && context != null && context.Host is IEquipmentSettingsPresetLibraryHost)
            {
                DrawListTemplateToolbar(new Rect(rect.x, topY, rect.width, 24f),
                    templateListType ?? key, selected ?? new List<string>(), context);
                topY += 28f;
            }
            selected ??= new List<string>();
            var current = new HashSet<string>(selected, StringComparer.Ordinal);
            DefSelectionFilter statusFilter = GetSelectionFilter(key);
            List<SelectionItem> searchFiltered = (available ?? new List<SelectionItem>())
                .Where(item => item != null
                    && Matches(search, item.Key, item.Label, item.ModName, item.ModKey,
                        string.Join(" ", item.Categories.Select(category => category.Label))))
                .Where(item =>
                {
                    bool active = IsItemSelected(item, current, isItemSelected);
                    return statusFilter == DefSelectionFilter.All
                        || (statusFilter == DefSelectionFilter.Selected && active)
                        || (statusFilter == DefSelectionFilter.Unselected && !active);
                })
                .OrderBy(item => item.ModName, StringComparer.OrdinalIgnoreCase)
                .ThenBy(item => item.ModKey, StringComparer.Ordinal)
                .ThenBy(item => item.Label, StringComparer.OrdinalIgnoreCase)
                .ThenBy(item => item.Key, StringComparer.Ordinal).ToList();

            if (!SelectedModByList.TryGetValue(key, out string selectedModKey))
                SelectedModByList[key] = selectedModKey = AllSelectionModsKey;
            List<SelectionGroup> modGroups = searchFiltered.GroupBy(item => item.ModKey, StringComparer.Ordinal)
                .Select(group => new SelectionGroup
                {
                    Key = group.Key, Label = group.First().ModName,
                    Items = group.GroupBy(item => item.Key, StringComparer.Ordinal)
                        .Select(groupItems => groupItems.First()).ToList()
                })
                .OrderBy(group => group.Label, StringComparer.OrdinalIgnoreCase)
                .ThenBy(group => group.Key, StringComparer.Ordinal).ToList();
            if (selectedModKey != AllSelectionModsKey && !modGroups.Any(group => group.Key == selectedModKey))
            {
                selectedModKey = AllSelectionModsKey;
                SelectedModByList[key] = selectedModKey;
            }
            List<SelectionItem> modScoped = selectedModKey == AllSelectionModsKey
                ? searchFiltered : searchFiltered.Where(item => item.ModKey == selectedModKey).ToList();
            bool hasCategories = searchFiltered.Any(item => item.Categories.Count > 0);

            if (!SelectedCategoryByList.TryGetValue(key, out string selectedCategoryKey))
                SelectedCategoryByList[key] = selectedCategoryKey = AllSelectionCategoriesKey;
            var categoriesByKey = new Dictionary<string, SelectionGroup>(StringComparer.Ordinal);
            bool hasUncategorized = false;
            foreach (SelectionItem item in modScoped)
            {
                if (item.Categories.Count == 0) { hasUncategorized = true; continue; }
                foreach (SelectionCategory category in item.Categories)
                {
                    if (!categoriesByKey.TryGetValue(category.Key, out SelectionGroup group))
                    {
                        group = new SelectionGroup
                        {
                            Key = category.Key, Label = category.Label, Items = new List<SelectionItem>()
                        };
                        categoriesByKey.Add(category.Key, group);
                    }
                    if (!group.Items.Any(existing => existing.Key == item.Key)) group.Items.Add(item);
                }
            }
            List<SelectionGroup> categoryGroups = categoriesByKey.Values
                .OrderBy(group => group.Label, StringComparer.OrdinalIgnoreCase)
                .ThenBy(group => group.Key, StringComparer.Ordinal).ToList();
            if (hasUncategorized)
                categoryGroups.Add(new SelectionGroup
                {
                    Key = UncategorizedSelectionCategoryKey,
                    Label = "LillyFramework_Uncategorized".Translate(),
                    Items = modScoped.Where(item => item.Categories.Count == 0)
                        .GroupBy(item => item.Key, StringComparer.Ordinal).Select(group => group.First()).ToList()
                });
            if (selectedCategoryKey != AllSelectionCategoriesKey
                && !categoryGroups.Any(group => group.Key == selectedCategoryKey))
            {
                selectedCategoryKey = AllSelectionCategoriesKey;
                SelectedCategoryByList[key] = selectedCategoryKey;
            }
            List<SelectionItem> itemVisible = selectedCategoryKey == AllSelectionCategoriesKey
                ? modScoped : categoryGroups.FirstOrDefault(group => group.Key == selectedCategoryKey)?.Items
                    ?? new List<SelectionItem>();

            var availableKeys = new HashSet<string>((available ?? new List<SelectionItem>())
                .Where(item => item != null).Select(item => item.Key), StringComparer.Ordinal);
            List<string> missing = selected
                .Where(name => !string.IsNullOrWhiteSpace(name) && !availableKeys.Contains(name))
                .Where(name => Matches(search, name, "LillyFramework_MissingDef".Translate().ToString()))
                .Distinct(StringComparer.Ordinal).ToList();
            if (statusFilter == DefSelectionFilter.Unselected
                || selectedModKey != AllSelectionModsKey
                || selectedCategoryKey != AllSelectionCategoriesKey)
                missing.Clear();

            Rect listRect = new Rect(rect.x, topY, rect.width, Mathf.Max(0f, rect.height - (topY - rect.y)));
            const float gap = 5f;
            float modWidth = Mathf.Clamp(listRect.width * 0.22f, 112f, 220f);
            float categoryWidth = hasCategories ? Mathf.Clamp(listRect.width * 0.26f, 130f, 250f) : 0f;
            float navWidth = modWidth + categoryWidth + (hasCategories ? gap * 2f : gap);
            if (navWidth + 180f > listRect.width)
            {
                float scale = Mathf.Max(0f, listRect.width - 180f) / Mathf.Max(1f, navWidth);
                modWidth *= scale;
                categoryWidth *= scale;
            }
            float itemX = listRect.x + modWidth + gap + (hasCategories ? categoryWidth + gap : 0f);
            float itemWidth = Mathf.Max(0f, listRect.xMax - itemX);
            Rect modRect = new Rect(listRect.x, listRect.y, modWidth, listRect.height);
            Rect categoryRect = new Rect(modRect.xMax + gap, listRect.y, categoryWidth, listRect.height);
            Rect itemRect = new Rect(itemX, listRect.y, itemWidth, listRect.height);
            Func<SelectionItem, bool> selectedCheck = item => IsItemSelected(item, current, isItemSelected);

            Vector2 modScroll = ModScrollByList.TryGetValue(key, out Vector2 ms) ? ms : Vector2.zero;
            DrawSelectionGroupColumn(modRect, "LillyFramework_SelectionMods".Translate(),
                "LillyFramework_FilterAll".Translate(), modGroups, selectedModKey,
                value =>
                {
                    SelectedModByList[key] = value;
                    SelectedCategoryByList[key] = AllSelectionCategoriesKey;
                    ItemScrollByList[key] = Vector2.zero;
                }, selectedCheck, ref modScroll);
            ModScrollByList[key] = modScroll;

            if (hasCategories)
            {
                Vector2 categoryScroll = CategoryScrollByList.TryGetValue(key, out Vector2 cs) ? cs : Vector2.zero;
                DrawSelectionGroupColumn(categoryRect, "LillyFramework_SelectionCategories".Translate(),
                    "LillyFramework_FilterAll".Translate(), categoryGroups, selectedCategoryKey,
                    value =>
                    {
                        SelectedCategoryByList[key] = value == AllSelectionModsKey
                            ? AllSelectionCategoriesKey : value;
                        ItemScrollByList[key] = Vector2.zero;
                    }, selectedCheck, ref categoryScroll);
                CategoryScrollByList[key] = categoryScroll;
            }

            Vector2 itemScroll = ItemScrollByList.TryGetValue(key, out Vector2 itemScrollValue)
                ? itemScrollValue : Vector2.zero;
            DrawSelectionItemColumn(itemRect,
                "LillyFramework_SelectionItems".Translate(itemVisible.Count),
                itemVisible, missing, selected, current, selectedCheck, setItemSelected,
                drawItem, setMissingSelection, missingItemLabel,
                itemRowHeight, drawItemHeader, ref itemScroll);
            ItemScrollByList[key] = itemScroll;
        }

        private static void DrawSelectionItemColumn(
            Rect rect, string title, List<SelectionItem> visible, List<string> missing,
            List<string> selected, HashSet<string> current, Func<SelectionItem, bool> isSelected,
            Action<SelectionItem, bool> setItemSelected,
            Action<Rect, SelectionItem, bool, Action<bool>> drawItem,
            Action<string, bool> setMissingSelection, Func<string, string> missingItemLabel,
            float rowHeight, Action<Rect> drawHeader, ref Vector2 scroll)
        {
            Widgets.DrawMenuSection(rect);
            Rect inner = rect.ContractedBy(4f);
            Widgets.Label(new Rect(inner.x, inner.y, inner.width, 22f), title);
            float extraHeader = drawHeader == null ? 0f : 24f;
            if (drawHeader != null) drawHeader(new Rect(inner.x, inner.y + 23f, inner.width, 22f));
            Rect listRect = new Rect(inner.x, inner.y + 24f + extraHeader,
                inner.width, Mathf.Max(0f, inner.height - 24f - extraHeader));
            int total = visible.Count + missing.Count;
            float viewHeight = Mathf.Max(listRect.height, total * rowHeight + 8f);
            Rect viewRect = new Rect(0f, 0f, Mathf.Max(0f, listRect.width - 16f), viewHeight);
            Widgets.BeginScrollView(listRect, ref scroll, viewRect);
            int first = Mathf.Max(0, Mathf.FloorToInt(scroll.y / rowHeight) - 1);
            int last = Mathf.Min(total, Mathf.CeilToInt((scroll.y + listRect.height) / rowHeight) + 1);
            for (int i = first; i < last; i++)
            {
                Rect row = new Rect(0f, i * rowHeight, viewRect.width, rowHeight - 1f);
                if (i < visible.Count)
                {
                    SelectionItem item = visible[i];
                    bool active = isSelected(item);
                    Action<bool> setActive = value =>
                    {
                        if (setItemSelected != null) setItemSelected(item, value);
                        else
                        {
                            if (value && !current.Contains(item.Key)) selected.Add(item.Key);
                            else if (!value && current.Contains(item.Key)) selected.RemoveAll(name => name == item.Key);
                            if (value) current.Add(item.Key); else current.Remove(item.Key);
                        }
                    };
                    if (drawItem != null) drawItem(row, item, active, setActive);
                    else
                    {
                        bool next = active;
                        Widgets.CheckboxLabeled(new Rect(row.x + 4f, row.y, row.width - 8f, row.height),
                            item.Label + " [" + item.Key + "]", ref next);
                        if (next != active) setActive(next);
                    }
                    TooltipHandler.TipRegion(row, item.Label + "\n" + item.Key + "\n" + item.ModName
                        + (item.Categories.Count > 0
                            ? "\n" + string.Join("\n", item.Categories.Select(category => category.Label))
                            : string.Empty));
                }
                else
                {
                    string missingName = missing[i - visible.Count];
                    GUI.color = new Color(1f, 0.72f, 0.55f, 1f);
                    bool active = current.Contains(missingName);
                    bool next = active;
                    Widgets.CheckboxLabeled(new Rect(row.x + 4f, row.y, row.width - 8f, row.height),
                        missingItemLabel != null
                            ? missingItemLabel(missingName)
                            : "LillyFramework_MissingDef".Translate(missingName),
                        ref next);
                    GUI.color = Color.white;
                    if (next != active)
                    {
                        if (setMissingSelection != null) setMissingSelection(missingName, next);
                        else if (!next) selected.RemoveAll(name => name == missingName);
                    }
                }
            }
            if (total == 0)
                Widgets.Label(new Rect(4f, 4f, viewRect.width - 8f, 24f), "LillyFramework_NoResults".Translate());
            Widgets.EndScrollView();
        }

        private static void DrawCraftingMaterials(
            Rect rect, EquipmentSettingsProfile profile, EquipmentSettingsContext context)
        {
            float y = rect.y;
            DrawCheck(rect.width, ref y, "LillyFramework_OverrideCraftingCosts".Translate(),
                ref profile.OverrideCraftingCosts);
            if (!profile.OverrideCraftingCosts)
            {
                Widgets.Label(new Rect(rect.x, y + 3f, rect.width, 28f),
                    "LillyFramework_KeepOriginalMaterials".Translate());
                return;
            }
            DrawSearchRow(rect, ref y, "Materials", out string search);
            if (context.Host is IEquipmentSettingsPresetLibraryHost)
            {
                DrawCraftingCostTemplateToolbar(new Rect(rect.x, y, rect.width, 24f), profile, context);
                y += 28f;
            }
            cachedMaterials ??= DefDatabase<ThingDef>.AllDefsListForReading
                .Where(def => def != null && def.category == ThingCategory.Item)
                .OrderBy(def => def.modContentPack?.Name ?? "Core", StringComparer.OrdinalIgnoreCase)
                .ThenBy(def => def.label, StringComparer.OrdinalIgnoreCase).ToList();
            List<SelectionItem> items = cachedMaterials.Select(material => new SelectionItem(
                material.defName, material.LabelCap.ToString(),
                DefSelectionUtility.GetModGroupLabel(material), DefSelectionUtility.GetModGroupKey(material),
                BuildThingCategoryEntries(material.thingCategories), material)).ToList();
            List<string> selectedKeys = profile.CraftingCosts.Where(item => item != null)
                .Select(item => item.ThingDefName).Distinct(StringComparer.Ordinal).ToList();

            DrawSelectionRows(
                new Rect(rect.x, y, rect.width, Mathf.Max(0f, rect.height - (y - rect.y))),
                y, "Materials", selectedKeys, items, search, null,
                isItemSelected: item => profile.CraftingCosts.Any(cost => cost != null && cost.ThingDefName == item.Key),
                setItemSelected: (item, active) =>
                {
                    EquipmentCraftingCost entry = profile.CraftingCosts.FirstOrDefault(cost => cost != null && cost.ThingDefName == item.Key);
                    if (active && entry == null) profile.CraftingCosts.Add(new EquipmentCraftingCost(item.Key, 1));
                    else if (!active && entry != null) profile.CraftingCosts.RemoveAll(cost => cost != null && cost.ThingDefName == item.Key);
                },
                drawItem: (itemRect, item, active, setActive) =>
                {
                    EquipmentCraftingCost entry = profile.CraftingCosts.FirstOrDefault(cost => cost != null && cost.ThingDefName == item.Key);
                    bool next = active;
                    float checkWidth = Mathf.Max(80f, itemRect.width * 0.58f);
                    Widgets.CheckboxLabeled(new Rect(itemRect.x + 4f, itemRect.y, checkWidth, itemRect.height),
                        item.Label + " [" + item.Key + "]", ref next);
                    if (next != active) setActive(next);
                    if (next)
                    {
                        entry = profile.CraftingCosts.FirstOrDefault(cost => cost != null && cost.ThingDefName == item.Key);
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
                itemRowHeight: 31f, useListTemplateToolbar: false,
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
            Rect rect,
            EquipmentSettingsProfile profile,
            EquipmentSettingsContext context)
        {
            float y = rect.y;
            DrawSection(rect.width, ref y, "LillyFramework_RecipeSettings".Translate());

            DrawCheck(rect.width, ref y, "LillyFramework_OverrideProductCount".Translate(),
                ref profile.OverrideRecipeProductCount);
            if (profile.OverrideRecipeProductCount)
                DrawIntRow(rect.width, ref y, "LillyFramework_ProductCount".Translate(),
                    ref profile.RecipeProductCount, 1, int.MaxValue);

            DrawCheck(rect.width, ref y, "LillyFramework_OverrideWorkAmount".Translate(),
                ref profile.OverrideRecipeWorkAmount);
            if (profile.OverrideRecipeWorkAmount)
                DrawIntRow(rect.width, ref y, "LillyFramework_WorkAmount".Translate(),
                    ref profile.RecipeWorkAmount, 1, int.MaxValue);

            DrawCheck(rect.width, ref y, "LillyFramework_OverrideStuffCount".Translate(),
                ref profile.OverrideCostStuffCount);
            if (profile.OverrideCostStuffCount)
                DrawIntRow(rect.width, ref y, "LillyFramework_StuffCount".Translate(),
                    ref profile.CostStuffCount, 0, int.MaxValue);

            DrawCheck(rect.width, ref y, "LillyFramework_OverrideStuffCategories".Translate(),
                ref profile.OverrideStuffCategories);
            if (profile.OverrideStuffCategories)
            {
                DrawSearchRow(rect, ref y, "StuffCategories", out string search);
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
                    search, context, templateListType: "StuffCategoryDef");
            }
        }

        private static void DrawRecipeWorktables(
            Rect rect, EquipmentSettingsProfile profile, EquipmentSettingsContext context)
        {
            float y = rect.y;
            DrawRecipeModeRow(rect.width, ref y, profile);
            DrawSearchRow(rect, ref y, "RecipeWorktables", out string search);
            cachedWorktables ??= DefDatabase<ThingDef>.AllDefsListForReading
                .Where(def => def != null && def.IsWorkTable)
                .OrderBy(def => def.modContentPack?.Name ?? "Core", StringComparer.OrdinalIgnoreCase)
                .ThenBy(def => def.label, StringComparer.OrdinalIgnoreCase).ToList();
            List<SelectionItem> items = cachedWorktables.Select(table => new SelectionItem(
                table.defName, table.LabelCap.ToString(),
                DefSelectionUtility.GetModGroupLabel(table), DefSelectionUtility.GetModGroupKey(table),
                BuildThingCategoryEntries(table.thingCategories), table)).ToList();
            DrawSelectionRows(rect, y, "RecipeWorktables", profile.RecipeUserDefNames, items, search, context);
        }

        private static void DrawRecipeModeRow(float width, ref float y, EquipmentSettingsProfile profile)
        {
            Widgets.Label(new Rect(0f, y, 150f, 25f), "LillyFramework_RecipeUserMode".Translate());
            Rect button = new Rect(155f, y, Mathf.Max(120f, width - 155f), 25f);
            if (Widgets.ButtonText(button, RecipeModeLabel(profile.RecipeUserMode)))
                profile.RecipeUserMode = (EquipmentRecipeUserMode)(((int)profile.RecipeUserMode + 1)
                    % Enum.GetValues(typeof(EquipmentRecipeUserMode)).Length);
            y += 30f;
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
            DrawModeRow(rect.width, ref y, "ApparelLayerDef", () => profile.ApparelLayerMode,
                value => profile.ApparelLayerMode = value);
            DrawSearchRow(rect, ref y, "ApparelLayers", out string search);
            if (context.Host is IEquipmentSettingsPresetLibraryHost)
            {
                DrawListTemplateToolbar(new Rect(rect.x, y, rect.width, 24f),
                    "ApparelLayerDef", profile.ApparelLayerDefNames, context);
                y += 28f;
            }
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
                null, useListTemplateToolbar: false);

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
                Widgets.Label(new Rect(4f, rowY, viewRect.width * 0.55f, 23f), layer.LabelCap);
                Rect valueRect = new Rect(viewRect.width * 0.57f, rowY, 75f, 23f);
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
                if (Widgets.ButtonText(new Rect(viewRect.width * 0.77f, rowY, 72f, 23f),
                    "LillyFramework_Reset".Translate()))
                {
                    profile.LayerDrawOrders.RemoveAll(item => item.ApparelLayerDefName == layerName);
                    NumberBuffers.Remove(bufferKey);
                }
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
            customLayerDefName = Widgets.TextField(new Rect(rect.x + labelWidth, y, rect.width - labelWidth, 22f), customLayerDefName);
            y += 24f;
            Widgets.Label(new Rect(rect.x, y, labelWidth, 22f), "Label");
            customLayerLabel = Widgets.TextField(new Rect(rect.x + labelWidth, y, rect.width - labelWidth, 22f), customLayerLabel);
            y += 24f;
            Widgets.Label(new Rect(rect.x, y, labelWidth, 22f), "drawOrder");
            customLayerOrder = Widgets.TextField(new Rect(rect.x + labelWidth, y, 70f, 22f), customLayerOrder);
            Rect createRect = new Rect(rect.x + labelWidth + 76f, y, 140f, 22f);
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

        private static void DrawApparelAppearance(Rect rect, EquipmentSettingsProfile profile)
        {
            float y = rect.y;
            DrawSection(rect.width, ref y, "LillyFramework_ApparelAppearanceSettings".Translate());
            DrawCheck(rect.width, ref y, "LillyFramework_RemoveCompColorable".Translate(),
                ref profile.RemoveCompColorable);
            DrawCheck(rect.width, ref y, "LillyFramework_HideBaseBodyWhenWorn".Translate(),
                ref profile.HideBaseBodyWhenWorn);
            DrawCheck(rect.width, ref y, "LillyFramework_OverrideUseIngredientsForColor".Translate(),
                ref profile.OverrideUseIngredientsForColor);
            if (profile.OverrideUseIngredientsForColor)
                DrawCheck(rect.width, ref y, "LillyFramework_UseIngredientsForColor".Translate(),
                    ref profile.UseIngredientsForColor);
            Widgets.Label(new Rect(rect.x, y + 4f, rect.width, 42f),
                "LillyFramework_ApparelAppearanceDescription".Translate());
        }

        private static void DrawWeapon(Rect rect, EquipmentSettingsProfile profile)
        {
            float y = rect.y;
            DrawSection(rect.width, ref y, "LillyFramework_MeleeSettings".Translate());
            DrawFloatToggle(rect.width, ref y, "LillyFramework_MeleePower".Translate(),
                ref profile.OverrideMeleePower, ref profile.MeleePower);
            DrawFloatToggle(rect.width, ref y, "LillyFramework_ArmorPenetration".Translate(),
                ref profile.OverrideMeleeArmorPenetration, ref profile.MeleeArmorPenetration);
            DrawFloatToggle(rect.width, ref y, "LillyFramework_MeleeCooldown".Translate(),
                ref profile.OverrideMeleeCooldown, ref profile.MeleeCooldown);
            DrawSection(rect.width, ref y, "LillyFramework_RangedSettings".Translate());
            DrawFloatToggle(rect.width, ref y, "LillyFramework_Range".Translate(),
                ref profile.OverrideRangedRange, ref profile.RangedRange);
            DrawCheck(rect.width, ref y, "LillyFramework_OverrideBurstCount".Translate(),
                ref profile.OverrideBurstShotCount);
            if (profile.OverrideBurstShotCount)
                DrawIntRow(rect.width, ref y, "LillyFramework_BurstCount".Translate(),
                    ref profile.BurstShotCount, 1, int.MaxValue);
            DrawFloatToggle(rect.width, ref y, "LillyFramework_Warmup".Translate(),
                ref profile.OverrideRangedWarmup, ref profile.RangedWarmup);
            DrawFloatToggle(rect.width, ref y, "LillyFramework_RangedCooldown".Translate(),
                ref profile.OverrideRangedCooldown, ref profile.RangedCooldown);
        }

        private static void DrawModeRow(
            float width, ref float y, string label,
            Func<EquipmentListMode> getMode, Action<EquipmentListMode> setMode)
        {
            Widgets.Label(new Rect(0f, y, 160f, 25f), label + " / " + "LillyFramework_ApplyMode".Translate());
            Rect button = new Rect(165f, y, Mathf.Max(120f, width - 165f), 25f);
            EquipmentListMode mode = getMode();
            if (Widgets.ButtonText(button, ListModeLabel(mode)))
                setMode((EquipmentListMode)(((int)mode + 1) % Enum.GetValues(typeof(EquipmentListMode)).Length));
            y += 30f;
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

        private static void DrawSearchRow(Rect rect, ref float y, string key, out string search)
        {
            const float filterWidth = 126f;
            const float labelWidth = 55f;
            float searchX = rect.x + labelWidth + 3f;
            float searchWidth = Mathf.Max(70f, rect.width - labelWidth - filterWidth - 14f);
            Widgets.Label(new Rect(rect.x, y, labelWidth, 24f), "LillyFramework_Search".Translate());
            search = GetSearch(key);
            search = Widgets.TextField(new Rect(searchX, y, searchWidth, 24f), search);
            SearchBuffers[key] = search;
            DrawSelectionFilterButton(new Rect(rect.xMax - filterWidth, y, filterWidth, 24f), key);
            y += 29f;
        }

        private static string GetSearch(string key)
        {
            return SearchBuffers.TryGetValue(key, out string value) ? value : string.Empty;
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

        private static void DrawSection(float width, ref float y, string title)
        {
            Widgets.Label(new Rect(0f, y, width, 25f), title);
            y += 27f;
            Widgets.DrawLineHorizontal(0f, y, width);
            y += 5f;
        }

        private static void DrawCheck(float width, ref float y, string label, ref bool value)
        {
            Widgets.CheckboxLabeled(new Rect(0f, y, width, 25f), label, ref value);
            y += 27f;
        }

        private static void DrawTextRow(float width, ref float y, string label, ref string value, bool multiline = false)
        {
            float labelWidth = 170f;
            Widgets.Label(new Rect(0f, y, labelWidth, multiline ? 48f : 25f), label);
            Rect input = new Rect(labelWidth + 4f, y, width - labelWidth - 4f, multiline ? 48f : 25f);
            value = Widgets.TextField(input, value ?? string.Empty);
            y += multiline ? 52f : 28f;
        }

        private static void DrawIntRow(float width, ref float y, string label, ref int value, int min, int max)
        {
            float labelWidth = 170f;
            Widgets.Label(new Rect(0f, y, labelWidth, 25f), label);
            string key = "Int:" + label;
            string buffer = NumberBuffer(key, value);
            buffer = Widgets.TextField(new Rect(labelWidth + 4f, y, 120f, 25f), buffer);
            NumberBuffers[key] = buffer;
            if (int.TryParse(buffer, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed))
                value = Math.Max(min, Math.Min(max, parsed));
            y += 28f;
        }

        private static void DrawFloatToggle(float width, ref float y, string label,
            ref bool enabled, ref float value)
        {
            DrawCheck(width, ref y, label, ref enabled);
            if (!enabled)
                return;
            float labelWidth = 170f;
            Widgets.Label(new Rect(0f, y, labelWidth, 25f), "LillyFramework_Value".Translate());
            string key = "Float:" + label;
            string buffer = NumberBuffer(key, value);
            buffer = Widgets.TextField(new Rect(labelWidth + 4f, y, 120f, 25f), buffer);
            NumberBuffers[key] = buffer;
            if (float.TryParse(buffer, NumberStyles.Float, CultureInfo.InvariantCulture, out float parsed))
                value = parsed;
            y += 28f;
        }
    }
}