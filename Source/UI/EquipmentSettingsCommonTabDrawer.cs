using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Lilly.Framework.Application;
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
        private static Vector2 statScroll;
        private static Vector2 selectionScroll;
        private static Vector2 materialScroll;
        private static Vector2 worktableScroll;
        private static string commonStatTemplateNameBuffer = string.Empty;
        private static string selectedMaterialCategoryDefName;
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

        private static void DrawStats(
            Rect rect,
            EquipmentSettingsProfile profile,
            EquipmentSettingsContext context)
        {
            float y = rect.y;
            DrawCheck(rect.width, ref y, "LillyFramework_ClearOriginalStats".Translate(),
                ref profile.ClearOriginalStats);

            float toolY = y + 2f;
            float labelWidth = 55f;
            Widgets.Label(new Rect(rect.x, toolY, labelWidth, 24f), "LillyFramework_Search".Translate());
            float searchWidth = Mathf.Clamp(rect.width * 0.22f, 150f, 240f);
            string search = GetSearch("Stats");
            search = Widgets.TextField(new Rect(rect.x + labelWidth, toolY,
                searchWidth, 24f), search);
            SearchBuffers["Stats"] = search;

            float x = rect.x + labelWidth + searchWidth + 6f;
            float compareWidth = Mathf.Min(170f, rect.width * 0.19f);
            ThingDef comparisonDef = ResolveComparisonDef(profile);
            string compareLabel = comparisonDef == null
                ? "LillyFramework_ChooseComparisonDef".Translate()
                : comparisonDef.LabelCap + " [" + comparisonDef.defName + "]";
            if (Widgets.ButtonText(new Rect(x, toolY, compareWidth, 24f), compareLabel))
                OpenComparisonDefMenu(profile);
            x += compareWidth + 4f;

            if (Widgets.ButtonText(new Rect(x, toolY, 58f, 24f),
                "LillyFramework_ClearComparison".Translate()))
                {
                    profile.ComparisonDefName = string.Empty;
                    profile.ComparisonDefPackageId = string.Empty;
                }
            x += 62f;

            if (context.Host is IEquipmentSettingsPresetLibraryHost presetHost)
            {
                float nameWidth = Mathf.Clamp(rect.width - (x - rect.x) - 150f, 95f, 150f);
                commonStatTemplateNameBuffer = Widgets.TextField(
                    new Rect(x, toolY, nameWidth, 24f), commonStatTemplateNameBuffer);
                x += nameWidth + 4f;
                if (Widgets.ButtonText(new Rect(x, toolY, 65f, 24f),
                    "LillyFramework_SaveCommonStats".Translate()))
                {
                    presetHost.PresetLibrary.SharedTemplates.SaveCommonStats(
                        profile, commonStatTemplateNameBuffer);
                    hostWriteSettings(context);
                    commonStatTemplateNameBuffer = string.Empty;
                }
                x += 69f;
                if (Widgets.ButtonText(new Rect(x, toolY, 66f, 24f),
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

            float headerY = toolY + 29f;
            float statLabelWidth = Mathf.Clamp(rect.width * 0.28f, 160f, 260f);
            float cellWidth = (rect.width - statLabelWidth - 8f) / 3f;
            Widgets.Label(new Rect(rect.x, headerY, statLabelWidth, 24f), "StatDef");
            Widgets.Label(new Rect(rect.x + statLabelWidth, headerY, cellWidth, 24f), "Base");
            Widgets.Label(new Rect(rect.x + statLabelWidth + cellWidth, headerY, cellWidth, 24f), "Factor");
            Widgets.Label(new Rect(rect.x + statLabelWidth + cellWidth * 2f, headerY, cellWidth, 24f), "Offset");

            cachedStats ??= DefDatabase<StatDef>.AllDefsListForReading
                .OrderBy(stat => stat.modContentPack?.Name ?? "Core", StringComparer.OrdinalIgnoreCase)
                .ThenBy(stat => stat.category?.label ?? string.Empty, StringComparer.OrdinalIgnoreCase)
                .ThenBy(stat => stat.label, StringComparer.OrdinalIgnoreCase)
                .ToList();
            List<StatDef> stats = cachedStats
                .Where(stat => Matches(search, stat.label, stat.defName, stat.modContentPack?.Name,
                    stat.category?.label)).ToList();

            float listY = headerY + 25f;
            Rect listRect = new Rect(rect.x, listY, rect.width, rect.height - (listY - rect.y));
            const float rowHeight = 72f;
            float viewHeight = Mathf.Max(listRect.height, stats.Count * rowHeight + 8f);
            Rect viewRect = new Rect(0f, 0f, listRect.width - 16f, viewHeight);
            Vector2 scroll = statScroll;
            Widgets.BeginScrollView(listRect, ref scroll, viewRect);
            statScroll = scroll;

            string previousGroup = null;
            float rowY = 0f;
            foreach (StatDef stat in stats)
            {
                string group = (stat.modContentPack?.Name ?? "Core") + " / "
                    + (stat.category?.LabelCap.ToString() ?? "Uncategorized");
                if (!string.Equals(previousGroup, group, StringComparison.Ordinal))
                {
                    Widgets.Label(new Rect(2f, rowY, viewRect.width, 21f), group);
                    rowY += 21f;
                    previousGroup = group;
                }

                Widgets.Label(new Rect(4f, rowY, statLabelWidth - 8f, rowHeight - 4f),
                    (stat.label ?? stat.defName) + "\n" + stat.defName);
                float cellX = statLabelWidth;
                DrawStatCell(new Rect(cellX, rowY, cellWidth, rowHeight),
                    profile.StatBases, stat.defName, "Base", comparisonDef, stat);
                cellX += cellWidth;
                DrawStatCell(new Rect(cellX, rowY, cellWidth, rowHeight),
                    profile.StatFactors, stat.defName, "Factor", comparisonDef, stat);
                cellX += cellWidth;
                DrawStatCell(new Rect(cellX, rowY, cellWidth, rowHeight),
                    profile.StatOffsets, stat.defName, "Offset", comparisonDef, stat);
                rowY += rowHeight;
            }
            if (stats.Count == 0)
                Widgets.Label(new Rect(4f, 4f, viewRect.width - 8f, 24f),
                    "LillyFramework_NoResults".Translate());
            Widgets.EndScrollView();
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
            if (cachedTradeTags != null)
                return cachedTradeTags;

            return cachedTradeTags = DefDatabase<ThingDef>.AllDefsListForReading
                .Where(def => def.tradeTags != null)
                .SelectMany(def => def.tradeTags.Where(tag => !string.IsNullOrWhiteSpace(tag))
                    .Select(tag => new SelectionItem(tag, tag, def.modContentPack?.Name ?? "Core")))
                .GroupBy(item => item.ModName + "\\0" + item.Key, StringComparer.Ordinal)
                .Select(group => group.First())
                .OrderBy(item => item.ModName, StringComparer.OrdinalIgnoreCase)
                .ThenBy(item => item.Label, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        private static List<SelectionItem> CollectApparelTags()
        {
            if (cachedApparelTags != null)
                return cachedApparelTags;

            return cachedApparelTags = DefDatabase<ThingDef>.AllDefsListForReading
                .Where(def => def.apparel?.tags != null)
                .SelectMany(def => def.apparel.tags.Where(tag => !string.IsNullOrWhiteSpace(tag))
                    .Select(tag => new SelectionItem(tag, tag, def.modContentPack?.Name ?? "Core")))
                .GroupBy(item => item.ModName + "\\0" + item.Key, StringComparer.Ordinal)
                .Select(group => group.First())
                .OrderBy(item => item.ModName, StringComparer.OrdinalIgnoreCase)
                .ThenBy(item => item.Label, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        private static void DrawStringList(
            Rect rect,
            string listName,
            List<string> selected,
            List<SelectionItem> available,
            Func<EquipmentListMode> getMode,
            Action<EquipmentListMode> setMode,
            EquipmentSettingsContext context)
        {
            float y = rect.y;
            DrawModeRow(rect.width, ref y, listName, getMode, setMode);
            DrawSearchRow(rect, ref y, listName, out string search);
            DrawSelectionRows(rect, y, listName, selected, available, search, context);
        }

        private static void DrawDefList(
            Rect rect,
            string listName,
            List<string> selected,
            List<Def> available,
            Func<EquipmentListMode> getMode,
            Action<EquipmentListMode> setMode,
            EquipmentSettingsContext context)
        {
            float y = rect.y;
            DrawModeRow(rect.width, ref y, listName, getMode, setMode);
            DrawSearchRow(rect, ref y, listName, out string search);
            List<SelectionItem> items = available.Where(def => def != null)
                .Select(def => new SelectionItem(def.defName,
                    def is ThingCategoryDef category ? GetCategoryPath(category) : def.LabelCap,
                    def.modContentPack?.Name ?? "Core"))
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

        private static string GetCategoryPath(ThingCategoryDef category)
        {
            if (category == null)
                return string.Empty;
            var parts = new List<string>();
            ThingCategoryDef current = category;
            int depth = 0;
            while (current != null && depth++ < 32)
            {
                parts.Add(current.LabelCap.ToString());
                current = current.parent;
            }
            parts.Reverse();
            return string.Join(" / ", parts);
        }

        private static bool IsInCategory(ThingDef material, ThingCategoryDef selected)
        {
            if (selected == null)
                return true;
            IEnumerable<ThingCategoryDef> materialCategories = material == null
                ? Enumerable.Empty<ThingCategoryDef>()
                : (IEnumerable<ThingCategoryDef>)(material.thingCategories ?? new List<ThingCategoryDef>());
            foreach (ThingCategoryDef category in materialCategories)
            {
                ThingCategoryDef current = category;
                int depth = 0;
                while (current != null && depth++ < 32)
                {
                    if (current == selected)
                        return true;
                    current = current.parent;
                }
            }
            return false;
        }

        private static void DrawMaterialCategoryFilter(Rect rect, ref float y)
        {
            Rect buttonRect = new Rect(rect.x, y, Mathf.Min(380f, rect.width), 24f);
            ThingCategoryDef selected = string.IsNullOrWhiteSpace(selectedMaterialCategoryDefName)
                ? null
                : DefDatabase<ThingCategoryDef>.GetNamedSilentFail(selectedMaterialCategoryDefName);
            string label = selected == null
                ? "LillyFramework_AllMaterialCategories".Translate()
                : GetCategoryPath(selected);
            if (Widgets.ButtonText(buttonRect, label))
            {
                List<FloatMenuOption> options = new List<FloatMenuOption>
                {
                    new FloatMenuOption("LillyFramework_AllMaterialCategories".Translate(),
                        () => selectedMaterialCategoryDefName = null)
                };
                options.AddRange(DefDatabase<ThingCategoryDef>.AllDefsListForReading
                    .Where(item => item != null)
                    .OrderBy(GetCategoryPath, StringComparer.OrdinalIgnoreCase)
                    .Select(item => new FloatMenuOption(GetCategoryPath(item),
                        () => selectedMaterialCategoryDefName = item.defName)));
                Find.WindowStack.Add(new FloatMenu(options));
            }
            y += 29f;
        }

        private sealed class SelectionItem
        {
            public string Key;
            public string Label;
            public string ModName;

            public SelectionItem(string key, string label, string modName)
            {
                Key = key;
                Label = label;
                ModName = modName;
            }
        }

        private static void DrawSelectionRows(
            Rect rect,
            float topY,
            string key,
            List<string> selected,
            List<SelectionItem> available,
            string search,
            EquipmentSettingsContext context = null)
        {
            if (context != null && context.Host is IEquipmentSettingsPresetLibraryHost)
            {
                DrawListTemplateToolbar(new Rect(rect.x, topY, rect.width, 24f),
                    key, selected, context);
                topY += 28f;
            }

            var current = new HashSet<string>(selected ?? new List<string>(), StringComparer.Ordinal);
            List<SelectionItem> visible = available
                .Where(item => Matches(search, item.Key, item.Label, item.ModName))
                .OrderBy(item => item.ModName, StringComparer.OrdinalIgnoreCase)
                .ThenBy(item => item.Label, StringComparer.OrdinalIgnoreCase)
                .ToList();

            var visibleKeys = new HashSet<string>(visible.Select(item => item.Key), StringComparer.Ordinal);
            List<string> missing = selected.Where(name => !visibleKeys.Contains(name)).ToList();

            Rect listRect = new Rect(rect.x, topY, rect.width, rect.height - (topY - rect.y));
            int estimatedRows = visible.Count + missing.Count;
            float viewHeight = Mathf.Max(listRect.height, estimatedRows * 25f + 8f);
            Rect viewRect = new Rect(0f, 0f, listRect.width - 16f, viewHeight);
            Vector2 scroll = selectionScroll;
            Widgets.BeginScrollView(listRect, ref scroll, viewRect);
            selectionScroll = scroll;

            float y = 0f;
            string previousMod = null;
            foreach (SelectionItem item in visible)
            {
                if (!string.Equals(previousMod, item.ModName, StringComparison.Ordinal))
                {
                    Widgets.Label(new Rect(2f, y, viewRect.width - 4f, 21f), item.ModName);
                    y += 21f;
                    previousMod = item.ModName;
                }

                bool isSelected = current.Contains(item.Key);
                Widgets.CheckboxLabeled(new Rect(4f, y, viewRect.width - 8f, 24f),
                    item.Label + " [" + item.Key + "]", ref isSelected);
                if (isSelected && !current.Contains(item.Key))
                    selected.Add(item.Key);
                else if (!isSelected && current.Contains(item.Key))
                    selected.RemoveAll(value => value == item.Key);
                y += 25f;
            }

            foreach (string missingName in missing)
            {
                bool isSelected = current.Contains(missingName);
                GUI.color = new Color(1f, 0.72f, 0.55f, 1f);
                Widgets.CheckboxLabeled(new Rect(4f, y, viewRect.width - 8f, 24f),
                    "LillyFramework_MissingDef".Translate(missingName), ref isSelected);
                GUI.color = Color.white;
                if (!isSelected)
                    selected.RemoveAll(value => value == missingName);
                y += 25f;
            }

            if (estimatedRows == 0)
                Widgets.Label(new Rect(4f, 4f, viewRect.width - 8f, 24f), "LillyFramework_NoResults".Translate());
            Widgets.EndScrollView();
        }

        private static void DrawCraftingMaterials(
            Rect rect,
            EquipmentSettingsProfile profile,
            EquipmentSettingsContext context)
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
            DrawMaterialCategoryFilter(rect, ref y);
            if (context.Host is IEquipmentSettingsPresetLibraryHost)
            {
                DrawCraftingCostTemplateToolbar(new Rect(rect.x, y, rect.width, 24f), profile, context);
                y += 28f;
            }
            cachedMaterials ??= DefDatabase<ThingDef>.AllDefsListForReading
                .Where(def => def != null && def.category == ThingCategory.Item)
                .OrderBy(def => def.modContentPack?.Name ?? "Core", StringComparer.OrdinalIgnoreCase)
                .ThenBy(def => def.label, StringComparer.OrdinalIgnoreCase).ToList();
            List<ThingDef> materials = cachedMaterials
                .Where(def => Matches(search, def.label, def.defName, def.modContentPack?.Name,
                    def.thingCategories == null ? string.Empty : string.Join(" ", def.thingCategories.Select(GetCategoryPath))))
                .Where(def => IsInCategory(def, string.IsNullOrWhiteSpace(selectedMaterialCategoryDefName)
                    ? null : DefDatabase<ThingCategoryDef>.GetNamedSilentFail(selectedMaterialCategoryDefName)))
                .ToList();

            Rect listRect = new Rect(rect.x, y, rect.width, rect.height - (y - rect.y));
            float viewHeight = Mathf.Max(listRect.height, materials.Count * 29f + 8f);
            Rect viewRect = new Rect(0f, 0f, listRect.width - 16f, viewHeight);
            Vector2 scroll = materialScroll;
            Widgets.BeginScrollView(listRect, ref scroll, viewRect);
            materialScroll = scroll;

            float rowY = 0f;
            string previousMod = null;
            foreach (ThingDef material in materials)
            {
                string modName = material.modContentPack?.Name ?? "Core";
                if (!string.Equals(previousMod, modName, StringComparison.Ordinal))
                {
                    Widgets.Label(new Rect(2f, rowY, viewRect.width, 21f), modName);
                    rowY += 21f;
                    previousMod = modName;
                }

                EquipmentCraftingCost entry = profile.CraftingCosts.FirstOrDefault(item =>
                    item.ThingDefName == material.defName);
                bool selected = entry != null;
                Widgets.CheckboxLabeled(new Rect(4f, rowY, viewRect.width * 0.58f, 25f),
                    material.LabelCap, ref selected);
                if (selected && entry == null)
                {
                    entry = new EquipmentCraftingCost(material.defName, 1);
                    profile.CraftingCosts.Add(entry);
                }
                else if (!selected && entry != null)
                {
                    profile.CraftingCosts.Remove(entry);
                }

                if (selected && entry != null)
                {
                    Rect countRect = new Rect(viewRect.width * 0.62f, rowY + 1f, 90f, 23f);
                    Widgets.Label(new Rect(countRect.x - 34f, rowY + 1f, 32f, 23f), "x");
                    string bufferKey = "Material:" + material.defName;
                    string buffer = NumberBuffer(bufferKey, entry.Count);
                    buffer = Widgets.TextField(countRect, buffer);
                    NumberBuffers[bufferKey] = buffer;
                    if (int.TryParse(buffer, NumberStyles.Integer, CultureInfo.InvariantCulture, out int count))
                        entry.Count = Math.Max(1, count);
                }
                TooltipHandler.TipRegion(new Rect(4f, rowY, viewRect.width - 8f, 25f),
                    material.LabelCap + "\n" + material.defName + "\n" + modName);
                rowY += 29f;
            }

            foreach (EquipmentCraftingCost missing in profile.CraftingCosts
                .Where(item => DefDatabase<ThingDef>.GetNamedSilentFail(item.ThingDefName) == null))
            {
                GUI.color = new Color(1f, 0.72f, 0.55f, 1f);
                Widgets.Label(new Rect(4f, rowY, viewRect.width - 8f, 24f),
                    "LillyFramework_MissingMaterial".Translate(missing.ThingDefName, missing.Count));
                GUI.color = Color.white;
                rowY += 25f;
            }

            Widgets.EndScrollView();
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
                DrawSelectionRows(rect, y, "StuffCategoryDef", profile.StuffCategoryDefNames,
                    categories.Select(def => new SelectionItem(def.defName, def.LabelCap, def.modContentPack?.Name ?? "Core")).ToList(),
                    search, context);
            }
        }

        private static void DrawRecipeWorktables(
            Rect rect,
            EquipmentSettingsProfile profile,
            EquipmentSettingsContext context)
        {
            float y = rect.y;
            DrawRecipeModeRow(rect.width, ref y, profile);
            DrawSearchRow(rect, ref y, "Worktables", out string search);
            if (context.Host is IEquipmentSettingsPresetLibraryHost)
            {
                DrawListTemplateToolbar(new Rect(rect.x, y, rect.width, 24f),
                    "RecipeWorktables", profile.RecipeUserDefNames, context);
                y += 28f;
            }
            cachedWorktables ??= DefDatabase<ThingDef>.AllDefsListForReading
                .Where(def => def != null && def.IsWorkTable)
                .OrderBy(def => def.modContentPack?.Name ?? "Core", StringComparer.OrdinalIgnoreCase)
                .ThenBy(def => def.label, StringComparer.OrdinalIgnoreCase).ToList();
            List<ThingDef> worktables = cachedWorktables
                .Where(def => Matches(search, def.label, def.defName, def.modContentPack?.Name)).ToList();

            Rect listRect = new Rect(rect.x, y, rect.width, rect.height - (y - rect.y));
            float viewHeight = Mathf.Max(listRect.height, worktables.Count * 25f + 8f);
            Rect viewRect = new Rect(0f, 0f, listRect.width - 16f, viewHeight);
            Vector2 scroll = worktableScroll;
            Widgets.BeginScrollView(listRect, ref scroll, viewRect);
            worktableScroll = scroll;
            float rowY = 0f;
            string previousMod = null;
            foreach (ThingDef table in worktables)
            {
                string modName = table.modContentPack?.Name ?? "Core";
                if (!string.Equals(previousMod, modName, StringComparison.Ordinal))
                {
                    Widgets.Label(new Rect(2f, rowY, viewRect.width, 21f), modName);
                    rowY += 21f;
                    previousMod = modName;
                }
                bool selected = profile.RecipeUserDefNames.Contains(table.defName);
                Widgets.CheckboxLabeled(new Rect(4f, rowY, viewRect.width - 8f, 24f),
                    table.LabelCap + " [" + table.defName + "]", ref selected);
                if (selected && !profile.RecipeUserDefNames.Contains(table.defName))
                    profile.RecipeUserDefNames.Add(table.defName);
                else if (!selected)
                    profile.RecipeUserDefNames.RemoveAll(name => name == table.defName);
                rowY += 25f;
            }
            Widgets.EndScrollView();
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
            Rect rect,
            EquipmentSettingsProfile profile,
            ModContentPack content,
            EquipmentSettingsContext context)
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
            List<ApparelLayerDef> layers = cachedApparelLayers
                .Where(def => Matches(search, def.label, def.defName, def.modContentPack?.Name)).ToList();
            Rect listRect = new Rect(rect.x, y, rect.width, rect.height - (y - rect.y));
            float viewHeight = Mathf.Max(listRect.height, layers.Count * 25f + 8f + 130f);
            Rect viewRect = new Rect(0f, 0f, listRect.width - 16f, viewHeight);
            Vector2 scroll = layerScroll;
            Widgets.BeginScrollView(listRect, ref scroll, viewRect);
            layerScroll = scroll;
            float rowY = 0f;
            string previousMod = null;
            foreach (ApparelLayerDef layer in layers)
            {
                string modName = layer.modContentPack?.Name ?? "Core";
                if (!string.Equals(previousMod, modName, StringComparison.Ordinal))
                {
                    Widgets.Label(new Rect(2f, rowY, viewRect.width, 21f), modName);
                    rowY += 21f;
                    previousMod = modName;
                }
                bool selected = profile.ApparelLayerDefNames.Contains(layer.defName);
                Widgets.CheckboxLabeled(new Rect(4f, rowY, viewRect.width - 8f, 24f),
                    layer.LabelCap + " [" + layer.defName + "] (drawOrder " + layer.drawOrder + ")", ref selected);
                if (selected && !profile.ApparelLayerDefNames.Contains(layer.defName))
                    profile.ApparelLayerDefNames.Add(layer.defName);
                else if (!selected)
                    profile.ApparelLayerDefNames.RemoveAll(name => name == layer.defName);
                rowY += 25f;
            }

            rowY += 8f;
            Widgets.Label(new Rect(4f, rowY, viewRect.width - 8f, 22f),
                "LillyFramework_CustomLayer".Translate());
            rowY += 24f;
            DrawCustomLayerFields(new Rect(4f, rowY, viewRect.width - 8f, 100f), profile, content);
            rowY += 104f;

            foreach (string layerName in profile.ApparelLayerDefNames.ToList())
            {
                ApparelLayerDef layer = DefDatabase<ApparelLayerDef>.GetNamedSilentFail(layerName);
                if (layer == null)
                    continue;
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
                rowY += 25f;
            }

            Widgets.EndScrollView();
        }

        private static Vector2 layerScroll;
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
            Widgets.Label(new Rect(rect.x, y, 55f, 24f), "LillyFramework_Search".Translate());
            search = GetSearch(key);
            search = Widgets.TextField(new Rect(rect.x + 58f, y, Mathf.Min(420f, rect.width - 60f), 24f), search);
            SearchBuffers[key] = search;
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