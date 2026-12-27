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
        private static readonly Dictionary<string, string> ListTemplateNameBuffers =
            new Dictionary<string, string>(StringComparer.Ordinal);
        private static Vector2 layerOptionsScroll;
        private static string commonStatTemplateNameBuffer = string.Empty;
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
            ModCategoryTreeState searchState = GetSelectionTreeState("Stats", context);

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

            EquipmentSharedTemplateLibrary commonTemplates = GetTemplateLibrary(context);
            float searchX = rect.x + compareWidth + 68f;
            if (commonTemplates != null)
            {
                float templateX = rect.x + compareWidth + 68f;
                float nameWidth = Mathf.Clamp(rect.width - (templateX - rect.x) - 150f, 95f, 160f);
                commonStatTemplateNameBuffer = Widgets.TextField(
                    new Rect(templateX, toolY, nameWidth, 24f), commonStatTemplateNameBuffer);
                float buttonX = templateX + nameWidth + 4f;
                if (Widgets.ButtonText(new Rect(buttonX, toolY, 65f, 24f),
                    "LillyFramework_SaveCommonStats".Translate()))
                {
                    commonTemplates.SaveCommonStats(profile, commonStatTemplateNameBuffer);
                    hostWriteSettings(context);
                    commonStatTemplateNameBuffer = string.Empty;
                }
                buttonX += 69f;
                if (Widgets.ButtonText(new Rect(buttonX, toolY, 66f, 24f),
                    "LillyFramework_LoadCommonStats".Translate()))
                {
                    List<FloatMenuOption> options = commonTemplates.CommonStatTemplates
                        .Select(item => new FloatMenuOption(item.Name, () =>
                        {
                            commonTemplates.ApplyCommonStats(profile, item.Id);
                            hostWriteSettings(context);
                        })).ToList();
                    if (options.Count == 0)
                        options.Add(new FloatMenuOption("LillyFramework_NoTemplates".Translate(), null));
                    Find.WindowStack.Add(new FloatMenu(options));
                }
                searchX = buttonX + 71f;
            }

            ModCategoryTreeDrawer.DrawSearchOnly(
                new Rect(searchX, toolY, Mathf.Max(0f, rect.xMax - searchX), 24f), searchState);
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

            DrawSelectionRows(
                new Rect(rect.x, y, rect.width, Mathf.Max(0f, rect.height - (y - rect.y))),
                y, "Stats", activeStats, items, search, context,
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
                useListTemplateToolbar: false,
                showBulkActions: false,
                showStatusFilterButtons: true);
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

        private static EquipmentSharedTemplateLibrary GetTemplateLibrary(EquipmentSettingsContext context)
        {
            if (context?.Host == null)
                return null;
            if (EquipmentSettingsSaveTemplateStorage.TryGetForCurrentGame(
                context.Host, out EquipmentSharedTemplateLibrary saveTemplates))
                return saveTemplates;
            if (context.Host is IEquipmentSettingsPresetLibraryHost presetHost
                && presetHost.PresetLibrary != null)
            {
                presetHost.PresetLibrary.EnsureDefaults();
                return presetHost.PresetLibrary.SharedTemplates;
            }
            return null;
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
            DrawSearchRow(rect, ref y, listName, context, out string search);
            DrawSelectionRows(rect, y, listName, selected, available, search, context);
        }

        private static void DrawDefList(
            Rect rect, string listName, List<string> selected, List<Def> available,
            Func<EquipmentListMode> getMode, Action<EquipmentListMode> setMode,
            EquipmentSettingsContext context)
        {
            float y = rect.y;
            DrawModeRow(rect.width, ref y, listName, getMode, setMode);
            DrawSearchRow(rect, ref y, listName, context, out string search);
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
            Rect rect, string listType, List<string> values, EquipmentSettingsContext context,
            ModCategoryTreeState searchState = null)
        {
            EquipmentSharedTemplateLibrary templates = GetTemplateLibrary(context);
            if (templates == null)
            {
                if (searchState != null)
                    ModCategoryTreeDrawer.DrawSearchOnly(rect, searchState);
                return;
            }
            if (!ListTemplateNameBuffers.TryGetValue(listType, out string name))
                ListTemplateNameBuffers[listType] = name = string.Empty;
            float nameWidth = Mathf.Clamp(rect.width * 0.42f, 100f, 180f);
            name = Widgets.TextField(new Rect(rect.x, rect.y, nameWidth, rect.height), name);
            ListTemplateNameBuffers[listType] = name;
            float x = rect.x + nameWidth + 5f;
            if (Widgets.ButtonText(new Rect(x, rect.y, 68f, rect.height), "LillyFramework_SaveTemplate".Translate()))
            {
                templates.SaveListTemplate(listType, name, values);
                hostWriteSettings(context);
                ListTemplateNameBuffers[listType] = string.Empty;
            }
            x += 72f;
            if (Widgets.ButtonText(new Rect(x, rect.y, 74f, rect.height), "LillyFramework_LoadTemplate".Translate()))
            {
                List<EquipmentNamedListTemplate> templateItems = templates.ListTemplates
                    .Where(item => item.ListType == listType).ToList();
                List<FloatMenuOption> options = templateItems.Select(item =>
                    new FloatMenuOption(item.Name, () =>
                    {
                        values.Clear();
                        values.AddRange(item.Values ?? new List<string>());
                        hostWriteSettings(context);
                    })).ToList();
                if (options.Count == 0)
                    options.Add(new FloatMenuOption("LillyFramework_NoTemplates".Translate(), null));
                Find.WindowStack.Add(new FloatMenu(options));
            }

            if (searchState != null)
            {
                float searchX = x + 79f;
                ModCategoryTreeDrawer.DrawSearchOnly(
                    new Rect(searchX, rect.y, Mathf.Max(0f, rect.xMax - searchX), rect.height),
                    searchState);
            }
        }
        private static void DrawCraftingCostTemplateToolbar(
            Rect rect, EquipmentSettingsProfile profile, EquipmentSettingsContext context)
        {
            EquipmentSharedTemplateLibrary templates = GetTemplateLibrary(context);
            if (templates == null)
                return;
            const string listType = "CraftingMaterials";
            if (!ListTemplateNameBuffers.TryGetValue(listType, out string name))
                ListTemplateNameBuffers[listType] = name = string.Empty;
            float nameWidth = Mathf.Clamp(rect.width * 0.42f, 100f, 180f);
            name = Widgets.TextField(new Rect(rect.x, rect.y, nameWidth, rect.height), name);
            ListTemplateNameBuffers[listType] = name;
            float x = rect.x + nameWidth + 5f;
            if (Widgets.ButtonText(new Rect(x, rect.y, 68f, rect.height), "LillyFramework_SaveTemplate".Translate()))
            {
                templates.SaveCraftingCostTemplate(name, profile.CraftingCosts);
                hostWriteSettings(context);
                ListTemplateNameBuffers[listType] = string.Empty;
            }
            x += 72f;
            if (Widgets.ButtonText(new Rect(x, rect.y, 74f, rect.height), "LillyFramework_LoadTemplate".Translate()))
            {
                List<EquipmentNamedListTemplate> templateItems = templates.ListTemplates
                    .Where(item => item.ListType == listType).ToList();
                List<FloatMenuOption> options = templateItems.Select(item =>
                    new FloatMenuOption(item.Name, () =>
                    {
                        profile.CraftingCosts = (item.CraftingCosts ?? new List<EquipmentCraftingCost>())
                            .Where(cost => cost != null)
                            .Select(cost => new EquipmentCraftingCost(cost.ThingDefName, cost.Count)).ToList();
                        hostWriteSettings(context);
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
            bool useListTemplateToolbar = true, string templateListType = null,
            Action<string, bool> setMissingSelection = null,
            Func<string, string> missingItemLabel = null,
            bool showBulkActions = true,
            bool showStatusFilterButtons = false)
        {
            if (useListTemplateToolbar && GetTemplateLibrary(context) != null)
            {
                DrawListTemplateToolbar(new Rect(rect.x, topY, rect.width, 24f),
                    templateListType ?? key, selected ?? new List<string>(), context);
                topY += 28f;
            }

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
            DrawCheck(rect.width, ref y, "LillyFramework_OverrideCraftingCosts".Translate(),
                ref profile.OverrideCraftingCosts);
            if (!profile.OverrideCraftingCosts)
            {
                Widgets.Label(new Rect(rect.x, y + 3f, rect.width, 28f),
                    "LillyFramework_KeepOriginalMaterials".Translate());
                return;
            }
            DrawSearchRow(rect, ref y, "Materials", context, out string search);
            if (GetTemplateLibrary(context) != null)
            {
                DrawCraftingCostTemplateToolbar(new Rect(rect.x, y, rect.width, 24f), profile, context);
                y += 28f;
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
                DrawSearchRow(rect, ref y, "StuffCategories", context, out string search);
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
                items, search, context, useListTemplateToolbar: false, showStatusFilterButtons: true);
        }

        private static void DrawRecipeModeRow(
            Rect rect, ref float y, EquipmentSettingsProfile profile,
            ModCategoryTreeState searchState, out string search)
        {
            Widgets.Label(new Rect(rect.x, y, 150f, 25f),
                "LillyFramework_RecipeUserMode".Translate());
            float modeWidth = Mathf.Clamp(rect.width * 0.28f, 190f, 260f);
            Rect button = new Rect(rect.x + 155f, y, modeWidth, 25f);
            if (Widgets.ButtonText(button, RecipeModeLabel(profile.RecipeUserMode)))
                profile.RecipeUserMode = (EquipmentRecipeUserMode)(((int)profile.RecipeUserMode + 1)
                    % Enum.GetValues(typeof(EquipmentRecipeUserMode)).Length);

            float searchX = button.xMax + 8f;
            ModCategoryTreeDrawer.DrawSearchOnly(
                new Rect(searchX, y, Mathf.Max(0f, rect.xMax - searchX), 24f), searchState);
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
            DrawModeRow(rect.width, ref y, "ApparelLayerDef", () => profile.ApparelLayerMode,
                value => profile.ApparelLayerMode = value);
            DrawSearchRow(rect, ref y, "ApparelLayers", context, out string search);
            if (GetTemplateLibrary(context) != null)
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
                context, useListTemplateToolbar: false);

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

        private static void DrawApparelAppearance(
            Rect rect, EquipmentSettingsProfile profile, EquipmentSettingsContext context)
        {
            float y = rect.y;
            DrawSection(rect.width, ref y, "LillyFramework_ApparelAppearanceSettings".Translate());
            DrawAppearanceCheck(rect.width, ref y,
                "LillyFramework_RemoveCompColorable".Translate(),
                ref profile.RemoveCompColorable, context);
            DrawAppearanceCheck(rect.width, ref y,
                "LillyFramework_HideBaseBodyWhenWorn".Translate(),
                ref profile.HideBaseBodyWhenWorn, context);
            DrawAppearanceCheck(rect.width, ref y,
                "LillyFramework_OverrideUseIngredientsForColor".Translate(),
                ref profile.OverrideUseIngredientsForColor, context);
            if (profile.OverrideUseIngredientsForColor)
                DrawAppearanceCheck(rect.width, ref y,
                    "LillyFramework_UseIngredientsForColor".Translate(),
                    ref profile.UseIngredientsForColor, context);
            Widgets.Label(new Rect(rect.x, y + 4f, rect.width, 42f),
                "LillyFramework_ApparelAppearanceDescription".Translate());
        }

        private static void DrawAppearanceCheck(
            float width, ref float y, string label, ref bool value,
            EquipmentSettingsContext context)
        {
            bool previous = value;
            DrawCheck(width, ref y, label, ref value);
            if (previous != value)
                context?.Host?.WriteSettings();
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

        private static void DrawSearchRow(
            Rect rect, ref float y, string key, EquipmentSettingsContext context, out string search)
        {
            ModCategoryTreeState state = GetSelectionTreeState(key, context);
            ModCategoryTreeDrawer.DrawSearchAndFilter(
                new Rect(rect.x, y, rect.width, 24f), state);
            search = state.SearchText ?? string.Empty;
            y += 29f;
        }

        private static void DrawSearchOnlyRow(
            Rect rect, ref float y, string key, EquipmentSettingsContext context, out string search)
        {
            ModCategoryTreeState state = GetSelectionTreeState(key, context);
            ModCategoryTreeDrawer.DrawSearchOnly(new Rect(rect.x, y, rect.width, 24f), state);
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