using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using Lilly.Framework.Application;
using Lilly.Framework.Core;
using Lilly.Framework.Integration;
using Lilly.Framework.Settings;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace Lilly.Framework.UI
{
    public sealed class EquipmentSettingsWindow : Window
    {
        private readonly IEquipmentSettingsHost host;
        private readonly Dictionary<string, Vector2> scrollByTab = new Dictionary<string, Vector2>(StringComparer.Ordinal);
        private readonly Dictionary<string, ModCategoryTreeState> selectionTreeStates =
            new Dictionary<string, ModCategoryTreeState>(StringComparer.Ordinal);
        private readonly HashSet<string> selectedTargetNames = new HashSet<string>(StringComparer.Ordinal);
        private readonly HashSet<string> knownTargetNames = new HashSet<string>(StringComparer.Ordinal);
        private readonly HashSet<string> requiredTargetNames = new HashSet<string>(StringComparer.Ordinal);
        private readonly HashSet<ThingDef> targetIconRecoveryAttempted = new HashSet<ThingDef>();
        private bool targetIconWarningLogged;
        private static readonly MethodInfo ResolveThingDefIconMethod =
            typeof(ThingDef).GetMethod("ResolveIcon", BindingFlags.Instance | BindingFlags.NonPublic);
        private readonly Dictionary<string, string> targetSearchByWindow = new Dictionary<string, string>(StringComparer.Ordinal);
        private readonly string clipboardId = Guid.NewGuid().ToString("N");
        private List<ThingDef> cachedAllTargets;
        private List<ThingDef> cachedTargetPickerTargets;
        private string selectedTabId;
        private const string AllTargetModsKey = "__ALL_TARGET_MODS__";
        private const string AllTargetCategoriesKey = "__ALL_TARGET_CATEGORIES__";
        private const string UncategorizedTargetCategoryKey = "__UNCATEGORIZED_TARGET_CATEGORIES__";
        private const string AllTargetBodyPartsKey = "__ALL_TARGET_BODY_PARTS__";
        private const string UncoveredTargetBodyPartsKey = "__UNCOVERED_TARGET_BODY_PARTS__";

        private sealed class TargetCategoryTreeRow
        {
            public string Key;
            public string Label;
            public int Depth;
            public bool HasChildren;
        }

        private readonly ModCategoryTreeState targetPickerCategoryTreeState =
            new ModCategoryTreeState();

        private string targetSearch = string.Empty;
        private string cachedTargetSearchText;
        private DefSelectionFilter targetSelectionFilter = DefSelectionFilter.All;
        private string selectedTargetModKey = AllTargetModsKey;
        private string selectedTargetCategoryKey = AllTargetCategoriesKey;
        private string selectedTargetBodyPartKey = AllTargetBodyPartsKey;
        private Vector2 targetModScroll;
        private Vector2 targetCategoryScroll;
        private Vector2 targetItemScroll;
        private Vector2 targetBodyPartScroll;
        private List<ThingDef> cachedSearchTargets;
        private List<ThingCategoryDef> cachedTargetCategories;
        private List<BodyPartGroupDef> cachedTargetBodyParts;
        private readonly Dictionary<ThingDef, HashSet<string>> targetCategoryKeysByTarget =
            new Dictionary<ThingDef, HashSet<string>>();
        private readonly Dictionary<ThingDef, string[]> targetCategorySearchValues =
            new Dictionary<ThingDef, string[]>();
        private readonly Dictionary<ThingDef, HashSet<string>> targetBodyPartKeysByTarget =
            new Dictionary<ThingDef, HashSet<string>>();
        private bool targetCategoryCacheInitialized;
        private bool targetBodyPartCacheInitialized;
        private bool requiredTargetSelectionInitialized;
        private string templateNameBuffer = string.Empty;
        private EquipmentSettingsProfile copiedTab;
        private string copiedTabId;
        private bool targetSelectionInitialized;
        private bool targetSelectionDirty;
        private EquipmentTargetSelectionSnapshot targetSelectionSnapshot;

        public EquipmentSettingsWindow(IEquipmentSettingsHost host)
        {
            this.host = host ?? throw new ArgumentNullException(nameof(host));
            host.Profile?.EnsureDefaults();
            if (host.Profile != null
                && (host.EnabledFeatures & EquipmentSettingsFeatures.ApparelLayers) != 0)
            {
                EquipmentApparelLayerManager.RegisterAll(host.Profile.CustomApparelLayers, host.Content);
            }

            forcePause = false;
            absorbInputAroundWindow = true;
            closeOnClickedOutside = false;
            doCloseX = true;
            doCloseButton = false;
            draggable = false;
            resizeable = true;
            preventCameraMotion = true;

            if (host is IEquipmentSettingsWindowLifecycleHost lifecycleHost)
            {
                try
                {
                    lifecycleHost.OnEquipmentSettingsWindowOpened();
                }
                catch (Exception exception)
                {
                    Log.Warning("[Lilly Framework] Settings-window open callback failed: " + exception);
                }
            }
        }

        public override Vector2 InitialSize =>
            new Vector2(
                Mathf.Clamp(global::Verse.UI.screenWidth * 0.98f, 980f, 2300f),
                Mathf.Clamp(global::Verse.UI.screenHeight * 0.88f, 650f, 1150f));

        protected override float Margin => 0f;

        public override void PreClose()
        {
            PersistTargetSelectionIfNeeded();
            host.WriteSettings();
            if (host is IEquipmentSettingsWindowLifecycleHost lifecycleHost)
            {
                try
                {
                    lifecycleHost.OnEquipmentSettingsWindowClosing();
                }
                catch (Exception exception)
                {
                    Log.Warning("[Lilly Framework] Settings-window close callback failed: " + exception);
                }
            }
            base.PreClose();
        }

        public override void DoWindowContents(Rect inRect)
        {
            if (host.Profile == null)
            {
                Widgets.Label(inRect, "LillyFramework_NoProfile".Translate());
                return;
            }

            host.Profile.EnsureDefaults();
            Widgets.DrawMenuSection(inRect);
            Rect content = inRect.ContractedBy(8f);
            float titleWidth = Mathf.Min(420f, Mathf.Max(0f, content.width - 230f - 116f - 10f));
            Rect titleRect = new Rect(content.x, content.y, titleWidth, 26f);
            Widgets.Label(titleRect, Text.ClampTextWithEllipsis(titleRect, host.WindowTitle));
            TooltipHandler.TipRegion(titleRect, host.WindowTitle);
            if (host is IEquipmentSettingsPresetLibraryHost presetHost)
            {
                presetHost.PresetLibrary.EnsureDefaults();
                EquipmentPresetDefinition activePreset = presetHost.PresetLibrary.GetActivePreset();
                const float manageWidth = 116f;
                const float activeWidth = 230f;
                Rect manageRect = new Rect(content.xMax - manageWidth, content.y, manageWidth, 25f);
                Rect activeRect = new Rect(manageRect.x - activeWidth - 5f, content.y, activeWidth, 25f);
                string activePresetLabel = "LillyFramework_ActivePreset".Translate(activePreset?.Name ?? string.Empty);
                if (Widgets.ButtonText(activeRect,
                    Text.ClampTextWithEllipsis(activeRect, activePresetLabel)))
                {
                    List<FloatMenuOption> options = presetHost.PresetLibrary.Presets.Select(preset =>
                        new FloatMenuOption(preset.Name, () =>
                        {
                            presetHost.ActivePresetId = preset.Id;
                            host.WriteSettings();
                        })).ToList();
                    Find.WindowStack.Add(new FloatMenu(options));
                }
                TooltipHandler.TipRegion(activeRect, activePresetLabel);
                if (Widgets.ButtonText(manageRect, "LillyFramework_ManagePresets".Translate()))
                    Find.WindowStack.Add(new EquipmentPresetLibraryWindow(presetHost));
            }

            if (cachedAllTargets == null)
            {
                cachedAllTargets = DefSelectionUtility.FilterAndSort(host.GetTargets());
            }
            List<ThingDef> allTargets = cachedAllTargets;

            bool showTargetPicker = (host.EnabledFeatures & EquipmentSettingsFeatures.TargetPicker) != 0;
            if (showTargetPicker && host is IEquipmentSettingsTargetPickerProvider targetPickerProvider)
            {
                cachedTargetPickerTargets ??= DefSelectionUtility.FilterAndSort(
                    targetPickerProvider.GetTargetPickerTargets());
            }
            else
            {
                cachedTargetPickerTargets = allTargets;
            }

            List<ThingDef> targetPickerTargets = showTargetPicker
                ? cachedTargetPickerTargets
                : allTargets;
            InitializeTargetSelection(targetPickerTargets);

            // Hosts may expose a picker-only candidate set while retaining a separate
            // GetTargets() set for the common settings tabs and their Apply operations.
            bool hasSeparateTargetPickerSet =
                showTargetPicker && host is IEquipmentSettingsTargetPickerProvider;
            List<ThingDef> selectedTargets = showTargetPicker && !hasSeparateTargetPickerSet
                ? allTargets.Where(def => selectedTargetNames.Contains(TargetSelectionKey(def))).ToList()
                : allTargets;
            List<ThingDef> selectedPickerTargets = showTargetPicker
                ? targetPickerTargets.Where(def =>
                    selectedTargetNames.Contains(TargetSelectionKey(def))).ToList()
                : selectedTargets;

            var context = new EquipmentSettingsContext(host, host.Profile, selectedTargets, selectionTreeStates);
            List<EquipmentSettingsTab> tabs = EquipmentSettingsTabRegistry.Build(
                host.EnabledFeatures, host.GetCustomTabs(), context);
            if (tabs.Count == 0)
            {
                Widgets.Label(new Rect(content.x, content.y + 36f, content.width, 40f),
                    "LillyFramework_NoTabs".Translate());
                return;
            }

            if (tabs.All(tab => tab.Id != selectedTabId))
                selectedTabId = tabs[0].Id;

            EquipmentSettingsTab footerTab = tabs.FirstOrDefault(tab =>
                string.Equals(tab.Id, selectedTabId, StringComparison.Ordinal));
            bool singleRowFooter = ShouldUseSingleRowFooter(content.width, footerTab);
            float footerHeight = singleRowFooter ? 32f : 60f;
            float bodyY = content.y + 32f;
            Rect body = new Rect(content.x, bodyY, content.width, content.height - 32f - footerHeight);
            Rect footer = new Rect(content.x, body.yMax + 4f, content.width, footerHeight);

            DrawEditor(body, tabs, context, targetPickerTargets);
            DrawFooter(footer, selectedTargets, selectedPickerTargets, footerTab, singleRowFooter);
            PersistTargetSelectionIfNeeded();
        }

        private string TargetSelectionKey(ThingDef target)
        {
            if (target == null)
                return string.Empty;
            return DefIdentity.GetKey(target);
        }

        private void InitializeTargetSelection(List<ThingDef> allTargets)
        {
            if (targetSelectionInitialized)
                return;

            bool selectAllByDefault = host is not IEquipmentSettingsTargetPickerProvider pickerProvider
                || pickerProvider.SelectAllTargetsByDefault;

            if (EquipmentSettingsTargetSelectionStorage.TryLoad(host,
                out EquipmentTargetSelectionSnapshot savedSelection))
            {
                targetSelectionSnapshot = savedSelection;
                foreach (string key in savedSelection.SelectedDefKeys)
                    selectedTargetNames.Add(key);
                foreach (string key in savedSelection.KnownDefKeys)
                    knownTargetNames.Add(key);

                // New Defs follow the host's explicit default-selection policy.
                // Previously known, deliberately cleared Defs stay cleared.
                foreach (ThingDef target in allTargets)
                {
                    string key = TargetSelectionKey(target);
                    if (knownTargetNames.Add(key))
                    {
                        if (selectAllByDefault)
                            selectedTargetNames.Add(key);
                        targetSelectionDirty = true;
                    }
                }
            }
            else
            {
                targetSelectionSnapshot = new EquipmentTargetSelectionSnapshot();
                foreach (ThingDef target in allTargets)
                {
                    string key = TargetSelectionKey(target);
                    if (!string.IsNullOrWhiteSpace(key))
                    {
                        knownTargetNames.Add(key);
                        if (selectAllByDefault)
                            selectedTargetNames.Add(key);
                    }
                }
            }

            InitializeRequiredTargetSelections(allTargets);
            targetSelectionInitialized = true;
        }

        private void InitializeRequiredTargetSelections(IEnumerable<ThingDef> allTargets)
        {
            if (requiredTargetSelectionInitialized)
                return;

            requiredTargetSelectionInitialized = true;
            if (host is not IEquipmentSettingsTargetPickerRequiredSelectionProvider provider)
                return;

            HashSet<string> availableKeys = new HashSet<string>(
                (allTargets ?? Enumerable.Empty<ThingDef>())
                    .Where(target => target != null)
                    .Select(TargetSelectionKey),
                StringComparer.Ordinal);
            try
            {
                foreach (ThingDef target in provider.GetRequiredTargetPickerTargets()
                    ?? Enumerable.Empty<ThingDef>())
                {
                    string key = TargetSelectionKey(target);
                    if (string.IsNullOrWhiteSpace(key) || !availableKeys.Contains(key))
                        continue;
                    requiredTargetNames.Add(key);
                    if (knownTargetNames.Add(key))
                        targetSelectionDirty = true;
                    if (selectedTargetNames.Add(key))
                        targetSelectionDirty = true;
                }
            }
            catch (Exception exception)
            {
                Log.Warning("[Lilly Framework] Could not resolve required TargetPicker selections: " + exception);
            }
        }

        private void EnsureRequiredTargetSelections()
        {
            foreach (string key in requiredTargetNames)
            {
                if (selectedTargetNames.Add(key))
                    targetSelectionDirty = true;
            }
        }

        private bool IsRequiredTarget(ThingDef target)
        {
            string key = TargetSelectionKey(target);
            return !string.IsNullOrWhiteSpace(key) && requiredTargetNames.Contains(key);
        }

        private void SetTargetSelection(ThingDef target, bool selected)
        {
            string key = TargetSelectionKey(target);
            if (string.IsNullOrWhiteSpace(key))
                return;
            if (requiredTargetNames.Contains(key))
                selected = true;
            bool changed = selected ? selectedTargetNames.Add(key) : selectedTargetNames.Remove(key);
            if (changed)
                targetSelectionDirty = true;
        }

        private void PersistTargetSelectionIfNeeded()
        {
            EnsureRequiredTargetSelections();
            if (!targetSelectionInitialized || !targetSelectionDirty)
                return;

            targetSelectionSnapshot ??= new EquipmentTargetSelectionSnapshot();
            targetSelectionSnapshot.SelectedDefKeys = selectedTargetNames
                .Where(key => !string.IsNullOrWhiteSpace(key))
                .Distinct(StringComparer.Ordinal)
                .OrderBy(key => key, StringComparer.Ordinal)
                .ToList();
            targetSelectionSnapshot.KnownDefKeys = knownTargetNames
                .Where(key => !string.IsNullOrWhiteSpace(key))
                .Distinct(StringComparer.Ordinal)
                .OrderBy(key => key, StringComparer.Ordinal)
                .ToList();

            try
            {
                EquipmentSettingsTargetSelectionStorage.Save(host, targetSelectionSnapshot);
                targetSelectionDirty = false;
            }
            catch (Exception exception)
            {
                Log.Warning("[Lilly Framework] Could not persist target-picker selection: " + exception);
            }
        }

        private void DrawTargetPicker(Rect rect, List<ThingDef> allTargets)
        {
            EnsureTargetCategoryCache(allTargets);
            EnsureTargetBodyPartCache(allTargets);
            Widgets.DrawMenuSection(rect);
            Rect inner = rect.ContractedBy(6f);
            Widgets.Label(new Rect(inner.x, inner.y, inner.width, 24f),
                "LillyFramework_Targets".Translate(allTargets.Count));

            float y = inner.y + 26f;
            Widgets.Label(new Rect(inner.x, y, 45f, 24f), "LillyFramework_Search".Translate());
            const float searchInputWidth = 250f;
            Rect searchRect = new Rect(inner.x + 48f, y, searchInputWidth, 24f);
            string previousSearch = targetSearch;
            targetSearch = Widgets.TextField(searchRect, targetSearch ?? string.Empty);
            if (!string.Equals(previousSearch, targetSearch, StringComparison.Ordinal))
            {
                cachedSearchTargets = null;
                selectedTargetModKey = AllTargetModsKey;
                selectedTargetCategoryKey = AllTargetCategoriesKey;
                selectedTargetBodyPartKey = AllTargetBodyPartsKey;
                targetModScroll = Vector2.zero;
                targetCategoryScroll = Vector2.zero;
                targetItemScroll = Vector2.zero;
                targetBodyPartScroll = Vector2.zero;
            }
            y += 28f;

            List<ThingDef> searchTargets = FilterTargets(allTargets);
            List<ThingDef> modScopedTargets = searchTargets
                .Where(MatchesSelectedTargetMod).ToList();
            List<ThingDef> categoryScopedTargets = modScopedTargets
                .Where(MatchesSelectedTargetCategory).ToList();
            List<ThingDef> visibleTargets = categoryScopedTargets
                .Where(MatchesSelectedTargetBodyPart).ToList();

            const float buttonGap = 4f;
            const float buttonWidth = 150f;
            Rect selectAllRect = new Rect(inner.x, y, buttonWidth, 24f);
            if (Widgets.ButtonText(selectAllRect,
                "LillyFramework_SelectAllTargets".Translate()))
            {
                selectedTargetNames.Clear();
                foreach (ThingDef target in allTargets)
                {
                    string key = TargetSelectionKey(target);
                    if (!string.IsNullOrWhiteSpace(key))
                        selectedTargetNames.Add(key);
                }
                targetSelectionDirty = true;
                cachedSearchTargets = null;
            }
            TooltipHandler.TipRegion(selectAllRect,
                "LillyFramework_SelectAllTargetsTooltip".Translate());

            Rect clearAllRect = new Rect(inner.x + buttonWidth + buttonGap, y,
                buttonWidth, 24f);
            if (Widgets.ButtonText(clearAllRect,
                "LillyFramework_ClearAllTargets".Translate()))
            {
                selectedTargetNames.Clear();
                targetSelectionDirty = true;
                EnsureRequiredTargetSelections();
            }
            TooltipHandler.TipRegion(clearAllRect,
                "LillyFramework_ClearAllTargetsTooltip".Translate());
            y += 29f;

            const float columnGap = 5f;
            const float minimumItemsWidth = 190f;
            float bodyPartWidth = Mathf.Clamp(inner.width * 0.19f, 140f, 195f);
            float modWidth = Mathf.Clamp(inner.width * 0.22f, 112f, 200f);
            float categoryWidth = Mathf.Clamp(inner.width * 0.25f, 130f, 225f);
            float availableNavigationWidth = Mathf.Max(
                0f, inner.width - minimumItemsWidth - bodyPartWidth - columnGap * 3f);
            float navigationWidth = modWidth + categoryWidth;
            if (navigationWidth > availableNavigationWidth && navigationWidth > 0f)
            {
                float scale = availableNavigationWidth / navigationWidth;
                modWidth *= scale;
                categoryWidth *= scale;
            }

            float itemsWidth = Mathf.Max(
                0f, inner.width - modWidth - categoryWidth - bodyPartWidth - columnGap * 3f);
            float columnsHeight = Mathf.Max(0f, inner.yMax - y);
            Rect modRect = new Rect(inner.x, y, modWidth, columnsHeight);
            Rect categoryRect = new Rect(modRect.xMax + columnGap, y,
                categoryWidth, columnsHeight);
            Rect itemsRect = new Rect(categoryRect.xMax + columnGap, y,
                itemsWidth, columnsHeight);
            Rect bodyPartRect = new Rect(itemsRect.xMax + columnGap, y,
                bodyPartWidth, columnsHeight);

            DrawTargetModColumn(modRect, searchTargets, allTargets);
            DrawTargetCategoryColumn(categoryRect, modScopedTargets, allTargets);
            DrawTargetItemGrid(itemsRect, visibleTargets);
            DrawTargetBodyPartColumn(bodyPartRect, categoryScopedTargets, allTargets);
        }

        private void DrawTargetModColumn(
            Rect rect, List<ThingDef> searchTargets, List<ThingDef> allTargets)
        {
            Widgets.DrawMenuSection(rect);
            Rect inner = rect.ContractedBy(4f);
            Widgets.Label(new Rect(inner.x, inner.y, inner.width, 22f),
                "LillyFramework_TargetPickerMods".Translate());

            Rect listRect = new Rect(inner.x, inner.y + 24f,
                inner.width, Mathf.Max(0f, inner.height - 24f));
            List<DefSelectionGroup<ThingDef>> groups =
                DefSelectionUtility.GroupByMod(searchTargets);
            const float rowHeight = 27f;
            Rect viewRect = new Rect(0f, 0f,
                Mathf.Max(0f, listRect.width - 16f),
                Mathf.Max(listRect.height, (groups.Count + 1) * rowHeight + 4f));
            Widgets.BeginScrollView(listRect, ref targetModScroll, viewRect);

            DrawTargetFilterRow(
                new Rect(0f, 0f, viewRect.width, rowHeight),
                "LillyFramework_TargetPickerAllMods".Translate(),
                searchTargets, selectedTargetModKey == AllTargetModsKey,
                allTargets,
                () =>
                {
                    selectedTargetModKey = AllTargetModsKey;
                    selectedTargetCategoryKey = AllTargetCategoriesKey;
                    selectedTargetBodyPartKey = AllTargetBodyPartsKey;
                    targetCategoryScroll = Vector2.zero;
                    targetItemScroll = Vector2.zero;
                    targetBodyPartScroll = Vector2.zero;
                },
                "LillyFramework_TargetPickerAllModsTooltip".Translate().ToString());

            int firstRow = Mathf.Max(0, Mathf.FloorToInt(targetModScroll.y / rowHeight) - 1);
            int lastRow = Mathf.Min(groups.Count,
                Mathf.CeilToInt((targetModScroll.y + listRect.height) / rowHeight));
            for (int i = firstRow; i < lastRow; i++)
            {
                DefSelectionGroup<ThingDef> group = groups[i];
                List<ThingDef> groupTargets = new List<ThingDef>(group.Definitions);
                float rowY = (i + 1) * rowHeight;
                DrawTargetFilterRow(
                    new Rect(0f, rowY, viewRect.width, rowHeight),
                    group.Label, groupTargets,
                    selectedTargetModKey == group.Key,
                    allTargets,
                    () =>
                    {
                        if (!string.Equals(selectedTargetModKey, group.Key,
                            StringComparison.Ordinal))
                        {
                            selectedTargetModKey = group.Key;
                            selectedTargetCategoryKey = AllTargetCategoriesKey;
                            selectedTargetBodyPartKey = AllTargetBodyPartsKey;
                            targetCategoryScroll = Vector2.zero;
                            targetItemScroll = Vector2.zero;
                            targetBodyPartScroll = Vector2.zero;
                        }
                    },
                    group.Label + "\nPackageId: " + group.Key);
            }

            if (groups.Count == 0)
            {
                Widgets.Label(new Rect(4f, rowHeight + 2f,
                    viewRect.width - 8f, 24f), "LillyFramework_NoResults".Translate());
            }
            Widgets.EndScrollView();
        }

        private void DrawTargetCategoryColumn(
            Rect rect, List<ThingDef> modScopedTargets, List<ThingDef> allTargets)
        {
            Widgets.DrawMenuSection(rect);
            Rect inner = rect.ContractedBy(4f);
            Widgets.Label(new Rect(inner.x, inner.y, inner.width, 22f),
                "LillyFramework_TargetPickerCategories".Translate());

            HashSet<string> availableCategoryKeys = new HashSet<string>(StringComparer.Ordinal);
            bool hasUncategorized = false;
            foreach (ThingDef target in modScopedTargets)
            {
                if (!targetCategoryKeysByTarget.TryGetValue(
                    target, out HashSet<string> categoryKeys) || categoryKeys.Count == 0)
                {
                    hasUncategorized = true;
                    continue;
                }

                foreach (string key in categoryKeys)
                    availableCategoryKeys.Add(key);
            }

            List<ThingCategoryDef> categories = (cachedTargetCategories
                    ?? new List<ThingCategoryDef>())
                .Where(category => availableCategoryKeys.Contains(DefIdentity.GetKey(category)))
                .ToList();
            List<ModCategoryTreeNode> categoryNodes =
                ModCategoryTreeFactory.FromThingCategories(categories);
            List<TargetCategoryTreeRow> allRows = BuildTargetCategoryTreeRows(categoryNodes);
            List<ThingDef> uncategorizedTargets = hasUncategorized
                ? modScopedTargets.Where(HasNoTargetCategory).ToList()
                : new List<ThingDef>();

            Rect listRect = new Rect(inner.x, inner.y + 24f,
                inner.width, Mathf.Max(0f, inner.height - 24f));
            const float rowHeight = 26f;
            bool expandForSearch = !string.IsNullOrWhiteSpace(targetSearch);
            List<TargetCategoryTreeRow> visibleRows = new List<TargetCategoryTreeRow>();
            int hiddenByCollapsedDepth = -1;
            foreach (TargetCategoryTreeRow candidate in allRows)
            {
                if (!expandForSearch && hiddenByCollapsedDepth >= 0)
                {
                    if (candidate.Depth > hiddenByCollapsedDepth)
                        continue;
                    hiddenByCollapsedDepth = -1;
                }

                visibleRows.Add(candidate);
                if (!expandForSearch && candidate.HasChildren
                    && targetPickerCategoryTreeState.CollapsedCategoryKeys.Contains(candidate.Key))
                    hiddenByCollapsedDepth = candidate.Depth;
            }

            int rowCount = 1 + visibleRows.Count + (hasUncategorized ? 1 : 0);
            Rect viewRect = new Rect(0f, 0f,
                Mathf.Max(0f, listRect.width - 16f),
                Mathf.Max(listRect.height, rowCount * rowHeight + 4f));
            Widgets.BeginScrollView(listRect, ref targetCategoryScroll, viewRect);

            DrawTargetCategorySummaryRow(
                new Rect(0f, 0f, viewRect.width, rowHeight),
                "LillyFramework_TargetPickerAllCategories".Translate(),
                modScopedTargets,
                selectedTargetCategoryKey == AllTargetCategoriesKey,
                () =>
                {
                    selectedTargetCategoryKey = AllTargetCategoriesKey;
                    selectedTargetBodyPartKey = AllTargetBodyPartsKey;
                    targetItemScroll = Vector2.zero;
                    targetBodyPartScroll = Vector2.zero;
                },
                "LillyFramework_TargetPickerAllCategoriesTooltip".Translate().ToString());

            int firstRow = Mathf.Max(0, Mathf.FloorToInt(targetCategoryScroll.y / rowHeight) - 1);
            int lastRow = Mathf.Min(rowCount,
                Mathf.CeilToInt((targetCategoryScroll.y + listRect.height) / rowHeight) + 1);
            for (int row = firstRow; row < lastRow; row++)
            {
                float rowY = row * rowHeight;
                if (row == 0)
                    continue;

                if (row <= visibleRows.Count)
                {
                    TargetCategoryTreeRow treeRow = visibleRows[row - 1];
                    ThingCategoryDef category = categories.FirstOrDefault(item =>
                        string.Equals(DefIdentity.GetKey(item), treeRow.Key, StringComparison.Ordinal));
                    List<ThingDef> categoryTargets = modScopedTargets
                        .Where(target => HasTargetCategory(target, treeRow.Key)).ToList();
                    DrawTargetCategoryTreeRow(
                        new Rect(0f, rowY, viewRect.width, rowHeight),
                        treeRow,
                        categoryTargets,
                        selectedTargetCategoryKey == treeRow.Key,
                        allRows,
                        expandForSearch,
                        category);
                }
                else if (hasUncategorized && row == visibleRows.Count + 1)
                {
                    DrawTargetCategorySummaryRow(
                        new Rect(0f, rowY, viewRect.width, rowHeight),
                        "LillyFramework_TargetPickerUncategorized".Translate(),
                        uncategorizedTargets,
                        selectedTargetCategoryKey == UncategorizedTargetCategoryKey,
                        () =>
                        {
                            selectedTargetCategoryKey = UncategorizedTargetCategoryKey;
                            selectedTargetBodyPartKey = AllTargetBodyPartsKey;
                            targetItemScroll = Vector2.zero;
                            targetBodyPartScroll = Vector2.zero;
                        },
                        "LillyFramework_TargetPickerUncategorizedTooltip".Translate().ToString());
                }
            }

            if (rowCount == 1 && modScopedTargets.Count == 0)
            {
                Widgets.Label(new Rect(4f, rowHeight + 2f,
                    viewRect.width - 8f, 24f), "LillyFramework_NoResults".Translate());
            }
            Widgets.EndScrollView();
        }

        private List<TargetCategoryTreeRow> BuildTargetCategoryTreeRows(
            List<ModCategoryTreeNode> categoryNodes)
        {
            var childrenByParent = new Dictionary<string, List<ModCategoryTreeNode>>(
                StringComparer.Ordinal);
            foreach (ModCategoryTreeNode node in categoryNodes ?? new List<ModCategoryTreeNode>())
            {
                string parentKey = node.ParentKey ?? string.Empty;
                if (!childrenByParent.TryGetValue(parentKey, out List<ModCategoryTreeNode> children))
                    childrenByParent[parentKey] = children = new List<ModCategoryTreeNode>();
                children.Add(node);
            }

            foreach (List<ModCategoryTreeNode> children in childrenByParent.Values)
            {
                children.Sort((left, right) =>
                {
                    int label = StringComparer.OrdinalIgnoreCase.Compare(left.Label, right.Label);
                    return label != 0
                        ? label
                        : StringComparer.Ordinal.Compare(left.Key, right.Key);
                });
            }

            var rows = new List<TargetCategoryTreeRow>();
            var visited = new HashSet<string>(StringComparer.Ordinal);
            if (childrenByParent.TryGetValue(string.Empty, out List<ModCategoryTreeNode> roots))
            {
                foreach (ModCategoryTreeNode root in roots)
                    AddTargetCategoryTreeNode(root, 0, childrenByParent, visited, rows);
            }

            // Include disconnected or cyclic nodes deterministically without looping forever.
            foreach (ModCategoryTreeNode node in categoryNodes
                .Where(item => item != null && !visited.Contains(item.Key))
                .OrderBy(item => item.Label, StringComparer.OrdinalIgnoreCase)
                .ThenBy(item => item.Key, StringComparer.Ordinal))
                AddTargetCategoryTreeNode(node, 0, childrenByParent, visited, rows);

            return rows;
        }

        private void AddTargetCategoryTreeNode(
            ModCategoryTreeNode node,
            int depth,
            Dictionary<string, List<ModCategoryTreeNode>> childrenByParent,
            HashSet<string> visited,
            List<TargetCategoryTreeRow> rows)
        {
            if (node == null || !visited.Add(node.Key))
                return;

            bool hasChildren = childrenByParent.TryGetValue(node.Key,
                out List<ModCategoryTreeNode> children) && children.Count > 0;
            rows.Add(new TargetCategoryTreeRow
            {
                Key = node.Key,
                Label = node.Label,
                Depth = depth,
                HasChildren = hasChildren
            });

            if (!hasChildren)
                return;

            foreach (ModCategoryTreeNode child in children)
                AddTargetCategoryTreeNode(child, depth + 1, childrenByParent, visited, rows);
        }

        private void DrawTargetCategorySummaryRow(
            Rect rect,
            string label,
            List<ThingDef> groupTargets,
            bool activeFilter,
            Action selectFilter,
            string tooltip)
        {
            if (activeFilter)
                Widgets.DrawHighlightSelected(rect);
            else if (Mouse.IsOver(rect))
                Widgets.DrawHighlight(rect);

            DefSelectionSummary summary =
                DefSelectionUtility.GetSelectionSummary(groupTargets, selectedTargetNames);
            string rowLabel = label + " (" + summary.SelectedCount + "/" + summary.TotalCount + ")";
            Rect labelRect = new Rect(rect.x + 4f, rect.y + 2f,
                Mathf.Max(0f, rect.width - 8f), rect.height - 4f);
            Widgets.Label(labelRect, Text.ClampTextWithEllipsis(labelRect, rowLabel));
            if (Widgets.ButtonInvisible(rect))
                selectFilter?.Invoke();

            TooltipHandler.TipRegion(rect,
                tooltip + "\n" + "LillyFramework_TargetPickerSelectionTooltip"
                    .Translate(summary.SelectedCount, summary.TotalCount).ToString());
        }

        private void DrawTargetCategoryTreeRow(
            Rect rect,
            TargetCategoryTreeRow row,
            List<ThingDef> categoryTargets,
            bool activeFilter,
            List<TargetCategoryTreeRow> allRows,
            bool expandForSearch,
            ThingCategoryDef category)
        {
            if (activeFilter)
                Widgets.DrawHighlightSelected(rect);
            else if (Mouse.IsOver(rect))
                Widgets.DrawHighlight(rect);

            DefSelectionSummary summary =
                DefSelectionUtility.GetSelectionSummary(categoryTargets, selectedTargetNames);
            string rowLabel = row.Label + " (" + summary.SelectedCount + "/" + summary.TotalCount + ")";
            float indent = Mathf.Min(row.Depth * 11f, rect.width * 0.35f);
            Rect disclosureRect = new Rect(rect.x + 5f + indent, rect.y + 4f, 18f, 18f);
            bool expanded = expandForSearch
                || !targetPickerCategoryTreeState.CollapsedCategoryKeys.Contains(row.Key);

            if (row.HasChildren)
            {
                Texture2D disclosureTexture = expanded ? TexButton.Collapse : TexButton.Reveal;
                bool disclosureClicked = Widgets.ButtonImage(disclosureRect, disclosureTexture, true, null);
                if (!expandForSearch && disclosureClicked)
                {
                    if (expanded)
                    {
                        targetPickerCategoryTreeState.SetCategoryExpanded(row.Key, false);
                        if (IsTargetCategoryDescendant(allRows, row.Key, selectedTargetCategoryKey))
                        {
                            selectedTargetCategoryKey = row.Key;
                            selectedTargetBodyPartKey = AllTargetBodyPartsKey;
                            targetBodyPartScroll = Vector2.zero;
                        }
                        SoundDefOf.TabClose.PlayOneShotOnCamera(null);
                    }
                    else
                    {
                        targetPickerCategoryTreeState.SetCategoryExpanded(row.Key, true);
                        SoundDefOf.TabOpen.PlayOneShotOnCamera(null);
                    }

                    targetCategoryScroll = Vector2.zero;
                    targetItemScroll = Vector2.zero;
                }
            }

            Rect labelRect = new Rect(disclosureRect.xMax, rect.y + 2f,
                Mathf.Max(0f, rect.xMax - disclosureRect.xMax - 4f), rect.height - 4f);
            Widgets.Label(labelRect, Text.ClampTextWithEllipsis(labelRect, rowLabel));
            if (Widgets.ButtonInvisible(labelRect))
            {
                selectedTargetCategoryKey = row.Key;
                selectedTargetBodyPartKey = AllTargetBodyPartsKey;
                targetItemScroll = Vector2.zero;
                targetBodyPartScroll = Vector2.zero;
            }

            string tooltip = category == null
                ? row.Label
                : ThingCategoryHierarchyUtility.GetPath(category)
                    + "\nDefName: " + category.defName
                    + "\nPackageId: " + DefSelectionUtility.GetModGroupKey(category);
            TooltipHandler.TipRegion(rect,
                tooltip + "\n" + "LillyFramework_TargetPickerSelectionTooltip"
                    .Translate(summary.SelectedCount, summary.TotalCount).ToString());
        }

        private bool IsTargetCategoryDescendant(
            List<TargetCategoryTreeRow> rows,
            string ancestorKey,
            string candidateKey)
        {
            if (string.IsNullOrWhiteSpace(candidateKey)
                || string.Equals(ancestorKey, candidateKey, StringComparison.Ordinal))
                return false;

            int ancestorIndex = rows.FindIndex(row => row.Key == ancestorKey);
            if (ancestorIndex < 0)
                return false;

            int ancestorDepth = rows[ancestorIndex].Depth;
            for (int i = ancestorIndex + 1; i < rows.Count; i++)
            {
                if (rows[i].Depth <= ancestorDepth)
                    break;
                if (string.Equals(rows[i].Key, candidateKey, StringComparison.Ordinal))
                    return true;
            }

            return false;
        }

        private void DrawTargetBodyPartColumn(
            Rect rect,
            List<ThingDef> categoryScopedTargets,
            List<ThingDef> allTargets)
        {
            Widgets.DrawMenuSection(rect);
            Rect inner = rect.ContractedBy(4f);
            Widgets.Label(new Rect(inner.x, inner.y, inner.width, 22f),
                "LillyFramework_TargetPickerBodyParts".Translate());

            List<BodyPartGroupDef> groups = cachedTargetBodyParts
                .Where(group => categoryScopedTargets.Any(target =>
                    HasTargetBodyPart(target, DefIdentity.GetKey(group))))
                .ToList();
            List<ThingDef> uncoveredTargets = categoryScopedTargets
                .Where(HasNoTargetBodyPart).ToList();
            bool hasUncovered = uncoveredTargets.Count > 0;

            Rect listRect = new Rect(inner.x, inner.y + 24f,
                inner.width, Mathf.Max(0f, inner.height - 24f));
            const float rowHeight = 27f;
            int rowCount = 1 + groups.Count + (hasUncovered ? 1 : 0);
            Rect viewRect = new Rect(0f, 0f,
                Mathf.Max(0f, listRect.width - 16f),
                Mathf.Max(listRect.height, rowCount * rowHeight + 4f));
            Widgets.BeginScrollView(listRect, ref targetBodyPartScroll, viewRect);

            DrawTargetFilterRow(
                new Rect(0f, 0f, viewRect.width, rowHeight),
                "LillyFramework_TargetPickerAllBodyParts".Translate(),
                categoryScopedTargets,
                selectedTargetBodyPartKey == AllTargetBodyPartsKey,
                allTargets,
                () =>
                {
                    selectedTargetBodyPartKey = AllTargetBodyPartsKey;
                    targetItemScroll = Vector2.zero;
                },
                "LillyFramework_TargetPickerAllBodyPartsTooltip".Translate().ToString());

            int firstRow = Mathf.Max(0, Mathf.FloorToInt(targetBodyPartScroll.y / rowHeight) - 1);
            int lastRow = Mathf.Min(rowCount - 1,
                Mathf.CeilToInt((targetBodyPartScroll.y + listRect.height) / rowHeight) - 1);
            for (int row = firstRow; row < lastRow; row++)
            {
                float rowY = (row + 1) * rowHeight;
                if (row < groups.Count)
                {
                    BodyPartGroupDef group = groups[row];
                    string groupKey = DefIdentity.GetKey(group);
                    List<ThingDef> groupTargets = categoryScopedTargets
                        .Where(target => HasTargetBodyPart(target, groupKey)).ToList();
                    DrawTargetFilterRow(
                        new Rect(0f, rowY, viewRect.width, rowHeight),
                        group.LabelShortCap,
                        groupTargets,
                        selectedTargetBodyPartKey == groupKey,
                        allTargets,
                        () =>
                        {
                            selectedTargetBodyPartKey = groupKey;
                            targetItemScroll = Vector2.zero;
                        },
                        group.LabelCap + "\nDefName: " + group.defName
                            + "\nPackageId: " + DefSelectionUtility.GetModGroupKey(group));
                }
                else if (hasUncovered && row == groups.Count)
                {
                    DrawTargetFilterRow(
                        new Rect(0f, rowY, viewRect.width, rowHeight),
                        "LillyFramework_TargetPickerUncoveredBodyParts".Translate(),
                        uncoveredTargets,
                        selectedTargetBodyPartKey == UncoveredTargetBodyPartsKey,
                        allTargets,
                        () =>
                        {
                            selectedTargetBodyPartKey = UncoveredTargetBodyPartsKey;
                            targetItemScroll = Vector2.zero;
                        },
                        "LillyFramework_TargetPickerUncoveredBodyPartsTooltip".Translate().ToString());
                }
            }

            if (rowCount == 1 && categoryScopedTargets.Count == 0)
            {
                Widgets.Label(new Rect(4f, rowHeight + 2f,
                    viewRect.width - 8f, 24f), "LillyFramework_NoResults".Translate());
            }
            Widgets.EndScrollView();
        }

        private void EnsureTargetBodyPartCache(List<ThingDef> allTargets)
        {
            if (targetBodyPartCacheInitialized)
                return;

            targetBodyPartCacheInitialized = true;
            var groupsByKey = new Dictionary<string, BodyPartGroupDef>(StringComparer.Ordinal);
            foreach (ThingDef target in allTargets ?? new List<ThingDef>())
            {
                var keys = new HashSet<string>(StringComparer.Ordinal);
                if (target?.apparel?.bodyPartGroups != null)
                {
                    foreach (BodyPartGroupDef group in target.apparel.bodyPartGroups)
                    {
                        if (group == null) continue;
                        string key = DefIdentity.GetKey(group);
                        if (string.IsNullOrWhiteSpace(key)) continue;
                        keys.Add(key);
                        groupsByKey[key] = group;
                    }
                }
                targetBodyPartKeysByTarget[target] = keys;
            }

            cachedTargetBodyParts = groupsByKey.Values
                .OrderBy(group => group.listOrder)
                .ThenBy(group => group.LabelShortCap, StringComparer.OrdinalIgnoreCase)
                .ThenBy(group => DefIdentity.GetKey(group), StringComparer.Ordinal)
                .ToList();
        }

        private bool MatchesSelectedTargetBodyPart(ThingDef target)
        {
            if (selectedTargetBodyPartKey == AllTargetBodyPartsKey)
                return true;
            if (selectedTargetBodyPartKey == UncoveredTargetBodyPartsKey)
                return HasNoTargetBodyPart(target);
            return HasTargetBodyPart(target, selectedTargetBodyPartKey);
        }

        private bool HasNoTargetBodyPart(ThingDef target)
        {
            return !targetBodyPartKeysByTarget.TryGetValue(
                target, out HashSet<string> keys) || keys.Count == 0;
        }

        private bool HasTargetBodyPart(ThingDef target, string key)
        {
            return targetBodyPartKeysByTarget.TryGetValue(
                target, out HashSet<string> keys) && keys.Contains(key);
        }

        private void DrawTargetFilterRow(
            Rect rect,
            string label,
            List<ThingDef> groupTargets,
            bool activeFilter,
            List<ThingDef> allTargets,
            Action selectFilter,
            string tooltip)
        {
            if (activeFilter)
                Widgets.DrawHighlight(rect);

            DefSelectionSummary summary =
                DefSelectionUtility.GetSelectionSummary(groupTargets, selectedTargetNames);
            if (summary.TotalCount > 0)
            {
                Rect checkboxRect = new Rect(rect.x + 2f, rect.y + 3f, 20f, 20f);
                bool allSelected = summary.AllSelected;
                Widgets.Checkbox(checkboxRect.position, ref allSelected, 20f);
                if (summary.State == DefSelectionState.Partial)
                {
                    Widgets.DrawLineHorizontal(
                        checkboxRect.x + 5f, checkboxRect.y + 10f, 10f);
                }

                if (allSelected != summary.AllSelected)
                {
                    DefSelectionUtility.SetSelectionForVisible(
                        allTargets, groupTargets, selectedTargetNames, allSelected);
                    targetSelectionDirty = true;
                    EnsureRequiredTargetSelections();
                }
            }

            Rect labelRect = new Rect(rect.x + 26f, rect.y + 1f,
                Mathf.Max(0f, rect.width - 28f), rect.height - 2f);
            string rowLabel = label + " (" + summary.SelectedCount + "/"
                + summary.TotalCount + ")";
            Widgets.Label(labelRect, Text.ClampTextWithEllipsis(labelRect, rowLabel));
            if (Widgets.ButtonInvisible(labelRect))
                selectFilter?.Invoke();

            TooltipHandler.TipRegion(rect,
                tooltip + "\n" + "LillyFramework_TargetPickerSelectionTooltip".Translate(summary.SelectedCount, summary.TotalCount).ToString());
        }

        private void DrawTargetItemGrid(Rect rect, List<ThingDef> visibleTargets)
        {
            Widgets.DrawMenuSection(rect);
            Rect inner = rect.ContractedBy(4f);
            const float filterWidth = 190f;
            Rect headingRect = new Rect(inner.x, inner.y,
                Mathf.Max(0f, inner.width - filterWidth - 4f), 22f);
            List<ThingDef> filteredTargets = DefSelectionUtility.FilterAndSort(
                visibleTargets, null, selectedTargetNames, targetSelectionFilter);
            Widgets.Label(headingRect,
                "LillyFramework_TargetPickerItems".Translate(filteredTargets.Count));

            Rect filterRect = new Rect(inner.xMax - filterWidth, inner.y,
                filterWidth, 22f);
            ModCategoryTreeDrawer.DrawSelectionStatusFilters(
                filterRect, targetSelectionFilter, filter =>
                {
                    targetSelectionFilter = filter;
                    targetItemScroll = Vector2.zero;
                });

            Rect listRect = new Rect(inner.x, inner.y + 24f,
                inner.width, Mathf.Max(0f, inner.height - 24f));
            const float tileGap = 5f;
            const float minimumTileWidth = 96f;
            const float tileHeight = 112f;
            const float selectionRowHeight = 24f;
            float viewWidth = Mathf.Max(0f, listRect.width - 16f);
            int columns = Mathf.Max(1,
                Mathf.FloorToInt((viewWidth + tileGap) / (minimumTileWidth + tileGap)));
            float tileWidth = Mathf.Max(0f,
                (viewWidth - (columns - 1) * tileGap) / columns);
            int rows = Mathf.CeilToInt(filteredTargets.Count / (float)columns);
            float rowStride = tileHeight + tileGap;
            float contentHeight = rows > 0
                ? rows * tileHeight + (rows - 1) * tileGap
                : 0f;
            Rect viewRect = new Rect(0f, 0f, viewWidth,
                Mathf.Max(listRect.height, contentHeight));
            Widgets.BeginScrollView(listRect, ref targetItemScroll, viewRect);

            int firstRow = Mathf.Max(0, Mathf.FloorToInt(targetItemScroll.y / rowStride));
            int lastRow = Mathf.Min(rows,
                Mathf.CeilToInt((targetItemScroll.y + listRect.height) / rowStride));
            for (int row = firstRow; row < lastRow; row++)
            {
                int firstIndex = row * columns;
                int lastIndex = Mathf.Min(filteredTargets.Count, firstIndex + columns);
                for (int i = firstIndex; i < lastIndex; i++)
                {
                    ThingDef target = filteredTargets[i];
                    int column = i - firstIndex;
                    Rect tile = new Rect(column * (tileWidth + tileGap),
                        row * rowStride, tileWidth, tileHeight);
                    bool required = IsRequiredTarget(target);
                    bool selected = required || selectedTargetNames.Contains(TargetSelectionKey(target));

                    if (selected) Widgets.DrawHighlightSelected(tile);
                    else Widgets.DrawMenuSection(tile);

                    Rect checkboxRect = new Rect(tile.x + 3f, tile.y + 2f, 19f, 19f);
                    bool checkboxValue = selected;
                    Widgets.Checkbox(checkboxRect.position, ref checkboxValue, 18f);
                    if (!required && checkboxValue != selected)
                        SetTargetSelection(target, checkboxValue);

                    Rect labelRect = new Rect(tile.x + 26f, tile.y + 1f,
                        Mathf.Max(0f, tile.width - 29f), selectionRowHeight - 2f);
                    Widgets.Label(labelRect,
                        Text.ClampTextWithEllipsis(labelRect, target.LabelCap.ToString()));
                    if (!required && Widgets.ButtonInvisible(labelRect))
                        SetTargetSelection(target, !selected);

                    float iconSize = Mathf.Min(64f, tile.width - 8f);
                    Rect iconRect = new Rect(tile.x + (tile.width - iconSize) * 0.5f,
                        tile.y + selectionRowHeight + 4f, iconSize, iconSize);
                    if (!required && Widgets.ButtonInvisible(new Rect(tile.x,
                        tile.y + selectionRowHeight, tile.width, tile.height - selectionRowHeight)))
                        SetTargetSelection(target, !selected);
                    DrawTargetDefIcon(iconRect, target);

                    List<string> searchValues = GetTargetSearchValues(target)
                        .Distinct(StringComparer.Ordinal).ToList();
                    string tooltipText = target.LabelCap.ToString() + "\n"
                        + target.defName + "\n"
                        + DefSelectionUtility.GetModGroupLabel(target);
                    tooltipText += searchValues.Count > 0
                        ? "\n" + string.Join("\n", searchValues)
                        : "\n" + "LillyFramework_TargetPickerUncategorized".Translate().ToString();
                    if (required)
                        tooltipText += "\n" + "LillyFramework_TargetPickerRequiredComponentTooltip".Translate();
                    TooltipHandler.TipRegion(tile, tooltipText);
                }
            }

            if (filteredTargets.Count == 0)
                Widgets.Label(new Rect(5f, 5f, viewRect.width - 10f, 24f),
                    "LillyFramework_NoResults".Translate());
            Widgets.EndScrollView();
        }

                private void DrawTargetDefIcon(Rect iconRect, ThingDef target)
        {
            if (target == null)
                return;

            if (target.uiIcon == null || target.uiIcon == BaseContent.BadTex)
                TryRecoverTargetDefIcon(target);

            if (target.uiIcon != null && target.uiIcon != BaseContent.BadTex)
            {
                Widgets.DefIcon(iconRect, target, null, 1f, null, true);
                return;
            }

            // Some modded apparel Defs retain a valid GraphicData texture while their
            // cached BuildableDef.uiIcon remains BadTex. Draw the graphic material as a
            // safe fallback so the shared TargetPicker does not show an empty tile.
            try
            {
                Graphic graphic = target.graphic;
                if ((graphic == null || graphic == BaseContent.BadGraphic)
                    && target.graphicData != null)
                {
                    graphic = target.graphicData.Graphic;
                    target.graphic = graphic;
                }

                if (graphic == null || graphic == BaseContent.BadGraphic)
                    return;

                Graphic innerGraphic = graphic.ExtractInnerGraphicFor(null);
                Material material = innerGraphic?.MatAt(target.defaultPlacingRot, null);
                Texture texture = material?.mainTexture;
                if (texture == null || texture == BaseContent.BadTex)
                    return;

                Color previousColor = GUI.color;
                try
                {
                    GUI.color = material.color;
                    Widgets.DrawTextureFitted(iconRect, texture, 1f);
                }
                finally
                {
                    GUI.color = previousColor;
                }
            }
            catch (Exception exception)
            {
                WarnTargetIconFailure(target, exception);
            }
        }

        private void TryRecoverTargetDefIcon(ThingDef target)
        {
            if (target == null || !targetIconRecoveryAttempted.Add(target))
                return;

            try
            {
                if (!target.uiIconPath.NullOrEmpty())
                    target.uiIcon = ContentFinder<Texture2D>.Get(target.uiIconPath, true);

                if (target.uiIcon != null && target.uiIcon != BaseContent.BadTex)
                    return;

                if (target.graphicData != null)
                    target.graphic = target.graphicData.Graphic;

                ResolveThingDefIconMethod?.Invoke(target, null);
            }
            catch (Exception exception)
            {
                WarnTargetIconFailure(target, exception);
            }
        }

        private void WarnTargetIconFailure(ThingDef target, Exception exception)
        {
            // Keep a malformed third-party Def from flooding the log while scrolling
            // through hundreds of candidates.
            if (targetIconWarningLogged)
                return;

            targetIconWarningLogged = true;
            Log.Warning("[Lilly Framework] Could not recover TargetPicker icon for "
                + (target?.defName ?? "<null>") + ": " + exception);
        }

        private void EnsureTargetCategoryCache(List<ThingDef> allTargets)
        {
            if (targetCategoryCacheInitialized)
                return;

            targetCategoryCacheInitialized = true;
            Dictionary<string, ThingCategoryDef> categories =
                new Dictionary<string, ThingCategoryDef>(StringComparer.Ordinal);

            foreach (ThingDef target in allTargets ?? new List<ThingDef>())
            {
                HashSet<string> categoryKeys = new HashSet<string>(StringComparer.Ordinal);
                HashSet<string> searchValues = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                if (target?.thingCategories != null)
                {
                    foreach (ThingCategoryDef directCategory in target.thingCategories)
                    {
                        foreach (ThingCategoryDef ancestor
                            in ThingCategoryHierarchyUtility.GetAncestors(directCategory))
                        {
                            if (ancestor == null || ancestor == ThingCategoryDefOf.Root)
                                continue;

                            string key = DefIdentity.GetKey(ancestor);
                            if (string.IsNullOrWhiteSpace(key))
                                continue;

                            categoryKeys.Add(key);
                            categories[key] = ancestor;
                            string path = ThingCategoryHierarchyUtility.GetPath(ancestor);
                            if (!string.IsNullOrWhiteSpace(path))
                                searchValues.Add(path);
                            searchValues.Add(ancestor.LabelCap.ToString());
                        }
                    }
                }

                if (target?.apparel?.bodyPartGroups != null)
                {
                    foreach (BodyPartGroupDef group in target.apparel.bodyPartGroups)
                    {
                        if (group == null) continue;
                        searchValues.Add(group.LabelCap.ToString());
                        searchValues.Add(group.LabelShortCap);
                        searchValues.Add(group.defName);
                    }
                }
                targetCategoryKeysByTarget[target] = categoryKeys;
                targetCategorySearchValues[target] = searchValues.ToArray();
            }

            cachedTargetCategories = categories.Values
                .OrderBy(category => ThingCategoryHierarchyUtility.GetPath(category),
                    StringComparer.OrdinalIgnoreCase)
                .ThenBy(category => DefIdentity.GetKey(category), StringComparer.Ordinal)
                .ToList();
        }

        private IEnumerable<string> GetTargetSearchValues(ThingDef target)
        {
            return targetCategorySearchValues.TryGetValue(target, out string[] values)
                ? values
                : Enumerable.Empty<string>();
        }

        private bool MatchesSelectedTargetMod(ThingDef target)
        {
            return selectedTargetModKey == AllTargetModsKey
                || string.Equals(DefSelectionUtility.GetModGroupKey(target),
                    selectedTargetModKey, StringComparison.Ordinal);
        }

        private bool MatchesSelectedTargetCategory(ThingDef target)
        {
            if (selectedTargetCategoryKey == AllTargetCategoriesKey)
                return true;
            if (selectedTargetCategoryKey == UncategorizedTargetCategoryKey)
                return HasNoTargetCategory(target);
            return HasTargetCategory(target, selectedTargetCategoryKey);
        }

        private bool HasNoTargetCategory(ThingDef target)
        {
            return !targetCategoryKeysByTarget.TryGetValue(
                target, out HashSet<string> categoryKeys) || categoryKeys.Count == 0;
        }

        private bool HasTargetCategory(ThingDef target, string categoryKey)
        {
            return targetCategoryKeysByTarget.TryGetValue(
                target, out HashSet<string> categoryKeys)
                && categoryKeys.Contains(categoryKey);
        }

        private List<ThingDef> FilterTargets(IEnumerable<ThingDef> targets)
        {
            List<ThingDef> definitions = targets as List<ThingDef> ?? targets.ToList();
            EnsureTargetCategoryCache(definitions);
            string search = targetSearch ?? string.Empty;
            if (cachedSearchTargets != null
                && string.Equals(cachedTargetSearchText, search, StringComparison.Ordinal))
            {
                return cachedSearchTargets;
            }

            cachedTargetSearchText = search;
            cachedSearchTargets = DefSelectionUtility.FilterAndSort(
                definitions, search, selectedTargetNames, DefSelectionFilter.All, GetTargetSearchValues);
            return cachedSearchTargets;
        }

        private void DrawEditor(
            Rect rect,
            List<EquipmentSettingsTab> tabs,
            EquipmentSettingsContext context,
            List<ThingDef> targetPickerTargets)
        {
            Widgets.DrawMenuSection(rect);
            Rect inner = rect.ContractedBy(6f);
            float tabHeight = tabs.Count > 8 ? 26f : 28f;
            float tabGap = 3f;
            int columns = Mathf.Max(1, Mathf.FloorToInt((inner.width + tabGap) / 128f));
            columns = Mathf.Min(columns, tabs.Count);
            int rows = Mathf.CeilToInt(tabs.Count / (float)columns);
            float tabWidth = (inner.width - tabGap * (columns - 1)) / columns;
            float tabY = inner.y;

            for (int i = 0; i < tabs.Count; i++)
            {
                int row = i / columns;
                int column = i % columns;
                Rect tabRect = new Rect(inner.x + column * (tabWidth + tabGap),
                    tabY + row * (tabHeight + tabGap), tabWidth, tabHeight);
                bool selected = string.Equals(selectedTabId, tabs[i].Id, StringComparison.Ordinal);
                bool hovered = Mouse.IsOver(tabRect);
                if (selected)
                    Widgets.DrawBoxSolidWithOutline(tabRect, new Color(0.18f, 0.34f, 0.50f, 1f), new Color(0.72f, 0.84f, 0.96f, 1f), 2);
                else if (hovered)
                    Widgets.DrawBoxSolidWithOutline(tabRect, new Color(0.24f, 0.29f, 0.35f, 1f), new Color(0.62f, 0.69f, 0.77f, 1f));
                else
                    Widgets.DrawBoxSolidWithOutline(tabRect, new Color(0.13f, 0.15f, 0.18f, 1f), new Color(0.34f, 0.38f, 0.43f, 1f));

                bool rightClickTab = host is IEquipmentSettingsTabApplyHost
                    && Event.current.type == EventType.MouseDown
                    && Event.current.button == 1
                    && Mouse.IsOver(tabRect);
                if (rightClickTab)
                {
                    Find.WindowStack.Add(new EquipmentTabApplyChecklistWindow(host, tabs));
                    Event.current.Use();
                }
                else if (Widgets.ButtonInvisible(tabRect))
                {
                    selectedTabId = tabs[i].Id;
                }

                Color old = GUI.color;
                TextAnchor oldAnchor = Text.Anchor;
                GUI.color = selected ? Color.white : new Color(0.86f, 0.89f, 0.92f, 1f);
                Text.Anchor = TextAnchor.MiddleCenter;
                Rect tabLabelRect = tabRect.ContractedBy(2f);
                Widgets.Label(tabLabelRect, Text.ClampTextWithEllipsis(tabLabelRect, tabs[i].Label));
                string tabTooltip = tabs[i].Label;
                if (host is IEquipmentSettingsTabApplyHost)
                    tabTooltip += "\n" + "LillyFramework_TabRightClickHint".Translate();
                TooltipHandler.TipRegion(tabLabelRect, tabTooltip);
                GUI.color = old;
                Text.Anchor = oldAnchor;
            }

            EquipmentSettingsTab selectedTab = tabs.FirstOrDefault(tab => tab.Id == selectedTabId);
            if (selectedTab?.Id == EquipmentSettingsTabIds.TargetPicker)
            {
                // Target selection is a first-class Framework tab, not a permanently
                // reserved side panel. Give the three-column picker the full editor width.
                float targetPickerY = tabY + rows * tabHeight + (rows - 1) * tabGap + 5f;
                Rect targetPickerRect = new Rect(inner.x, targetPickerY, inner.width,
                    Mathf.Max(60f, inner.yMax - targetPickerY));
                DrawTargetPicker(targetPickerRect, targetPickerTargets);
                return;
            }

            float contentY = tabY + rows * tabHeight + (rows - 1) * tabGap + 5f;
            Rect contentRect = new Rect(inner.x, contentY, inner.width,
                Mathf.Max(60f, inner.yMax - contentY));
            if (!selectedTab.UseFrameworkScroll)
            {
                // Dashboard-style custom tabs can use the available area directly and
                // own their internal list scrolling without a second outer scroll view.
                selectedTab.DrawContent(contentRect, context);
                scrollByTab.Remove(selectedTab.Id);
                return;
            }

            Vector2 scroll = scrollByTab.TryGetValue(selectedTab.Id, out Vector2 oldScroll)
                ? oldScroll : Vector2.zero;
            float estimatedHeight = Mathf.Max(contentRect.height, 1200f);
            Rect viewRect = new Rect(0f, 0f, contentRect.width - 18f, estimatedHeight);
            Widgets.BeginScrollView(contentRect, ref scroll, viewRect);
            selectedTab.DrawContent(new Rect(0f, 0f, viewRect.width, viewRect.height), context);
            scrollByTab[selectedTab.Id] = scroll;
            Widgets.EndScrollView();
        }

        private float DrawCurrentTabTemplateActions(Rect rect, EquipmentSettingsTab tab)
        {
            if (tab == null
                || tab.Id == EquipmentSettingsTabIds.TargetPicker
                || !EquipmentSettingsTabRegistry.CommonTabIds.Contains(tab.Id))
                return 0f;

            const float gap = 4f;
            const float copyWidth = 120f;
            const float pasteWidth = 142f;
            const float saveWidth = 120f;
            const float loadWidth = 142f;
            const float nameWidth = 145f;
            float x = rect.x;

            Rect copyRect = new Rect(x, rect.y, copyWidth, rect.height);
            if (Widgets.ButtonText(copyRect, "LillyFramework_CopyCurrentTab".Translate()))
            {
                copiedTab = host.Profile.CreateTabSnapshot(tab.Id);
                copiedTabId = tab.Id;
            }
            x += copyWidth + gap;

            bool canPaste = copiedTab != null && copiedTabId == tab.Id;
            Rect pasteRect = new Rect(x, rect.y, pasteWidth, rect.height);
            if (Widgets.ButtonText(pasteRect,
                "LillyFramework_PasteCurrentTab".Translate(), true, true, canPaste))
            {
                host.Profile.CopyTabFrom(copiedTab, tab.Id);
                host.WriteSettings();
            }
            x += pasteWidth + gap;

            templateNameBuffer = Widgets.TextField(
                new Rect(x, rect.y, nameWidth, rect.height), templateNameBuffer);
            x += nameWidth + gap;

            Rect saveRect = new Rect(x, rect.y, saveWidth, rect.height);
            if (Widgets.ButtonText(saveRect, "LillyFramework_SaveCurrentTab".Translate()))
            {
                string name = (templateNameBuffer ?? string.Empty).Trim();
                if (name.Length == 0)
                    name = tab.Label + " " + DateTime.Now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
                if (EquipmentSettingsSaveTemplateStorage.TryGetForCurrentGame(
                    host, out EquipmentSharedTemplateLibrary saveTemplates))
                {
                    saveTemplates.SaveTabTemplate(host.Profile, tab.Id, name);
                }
                else
                {
                    List<EquipmentSettingsTemplate> templateStore =
                        host is IEquipmentSettingsPresetLibraryHost presetHost
                            ? presetHost.PresetLibrary.SharedTemplates.TabTemplates
                            : host.Profile.Templates;
                    templateStore.RemoveAll(item => item.TabId == tab.Id
                        && string.Equals(item.Name, name, StringComparison.OrdinalIgnoreCase));
                    templateStore.Add(new EquipmentSettingsTemplate
                    {
                        Name = name,
                        TabId = tab.Id,
                        Snapshot = host.Profile.CreateTabSnapshot(tab.Id)
                    });
                }
                templateNameBuffer = string.Empty;
                host.WriteSettings();
            }
            x += saveWidth + gap;

            Rect loadRect = new Rect(x, rect.y, loadWidth, rect.height);
            if (Widgets.ButtonText(loadRect, "LillyFramework_LoadCurrentTab".Translate()))
            {
                List<EquipmentSettingsTemplate> templateStore;
                if (EquipmentSettingsSaveTemplateStorage.TryGetForCurrentGame(
                    host, out EquipmentSharedTemplateLibrary saveTemplates))
                {
                    templateStore = saveTemplates.TabTemplates;
                }
                else
                {
                    templateStore = host is IEquipmentSettingsPresetLibraryHost presetHost
                        ? presetHost.PresetLibrary.SharedTemplates.TabTemplates
                        : host.Profile.Templates;
                }
                List<EquipmentSettingsTemplate> templates = templateStore
                    .Where(item => item != null && item.Snapshot != null && item.TabId == tab.Id)
                    .OrderBy(item => item.Name, StringComparer.OrdinalIgnoreCase)
                    .ToList();
                var options = new List<FloatMenuOption>();

                foreach (EquipmentSettingsTemplate template in templates)
                {
                    EquipmentSettingsTemplate capturedTemplate = template;
                    options.Add(new FloatMenuOption(capturedTemplate.Name, () =>
                    {
                        host.Profile.CopyTabFrom(capturedTemplate.Snapshot, tab.Id);
                        host.WriteSettings();
                    }));
                }

                List<EquipmentSettingsTemplateSource> otherModSources =
                    EquipmentSettingsSaveTemplateStorage.GetOtherModTemplates(host, tab.Id);
                foreach (EquipmentSettingsTemplateSource source in otherModSources)
                {
                    var sourceOptions = new List<FloatMenuOption>();
                    foreach (EquipmentSettingsTemplate template in source.Templates)
                    {
                        EquipmentSettingsTemplate capturedTemplate = template;
                        sourceOptions.Add(new FloatMenuOption(capturedTemplate.Name, () =>
                        {
                            host.Profile.CopyTabFrom(capturedTemplate.Snapshot, tab.Id);
                            host.WriteSettings();
                        }));
                    }

                    string sourceLabel = source.DisplayName + " [" + source.PackageId + "]";
                    options.Add(new EquipmentSettingsHoverSubMenuOption(sourceLabel, sourceOptions));
                }

                if (options.Count == 0)
                    options.Add(new FloatMenuOption("LillyFramework_NoTemplates".Translate(), null));
                Find.WindowStack.Add(new FloatMenu(options));
            }

            return loadRect.xMax - rect.x;
        }

        private bool CanApplyCurrentTab(EquipmentSettingsTab selectedTab)
        {
            if (selectedTab == null)
                return false;

            EquipmentSettingsFeatures feature =
                EquipmentSettingsFeatureUtility.GetFeatureForTab(selectedTab.Id);
            bool canApplyCommonTab = feature != EquipmentSettingsFeatures.None
                && (host.EnabledFeatures & feature) == feature
                && host is IEquipmentSettingsTabApplyHost;
            return canApplyCommonTab || selectedTab.ApplyContent != null;
        }

        private bool ShouldUseSingleRowFooter(float width, EquipmentSettingsTab selectedTab)
        {
            const float gap = 5f;
            const float statusMinimumWidth = 180f;
            float requiredWidth = 0f;

            if (selectedTab != null
                && selectedTab.Id != EquipmentSettingsTabIds.TargetPicker
                && EquipmentSettingsTabRegistry.CommonTabIds.Contains(selectedTab.Id))
            {
                requiredWidth += 120f + 4f + 142f + 4f + 145f + 4f + 120f + 4f + 142f;
            }

            if (host is IEquipmentSettingsPresetLibraryHost)
                requiredWidth += 136f + gap;

            float applyButtonsWidth = 0f;
            bool supportsBatchApply = host is IEquipmentSettingsTabApplyHost;
            if (supportsBatchApply)
                applyButtonsWidth += 148f;

            if (CanApplyCurrentTab(selectedTab))
                applyButtonsWidth += 132f + (supportsBatchApply ? gap : 0f);
            else if (!supportsBatchApply)
                applyButtonsWidth += 145f;

            if (host is IEquipmentSettingsApplyCancellationHost)
                applyButtonsWidth += gap + 106f;

            return width >= requiredWidth + statusMinimumWidth + gap + applyButtonsWidth + 8f;
        }

        private void DrawFooter(
            Rect rect,
            List<ThingDef> selectedTargets,
            List<ThingDef> selectedPickerTargets,
            EquipmentSettingsTab selectedTab,
            bool singleRow)
        {
            int targetCount = selectedTargets?.Count ?? 0;
            int selectedPickerTargetCount = selectedPickerTargets?.Count ?? 0;
            const float buttonGap = 5f;
            const float rowHeight = 25f;
            const float currentApplyWidth = 132f;
            const float enabledApplyWidth = 148f;
            const float legacyApplyWidth = 145f;
            const float cancelApplyWidth = 106f;
            float assignWidth = host is IEquipmentSettingsPresetLibraryHost ? 136f : 0f;

            IEquipmentSettingsTabApplyHost tabApplyHost = host as IEquipmentSettingsTabApplyHost;
            IEquipmentSettingsApplyCancellationHost cancellationHost =
                host as IEquipmentSettingsApplyCancellationHost;
            bool supportsTabApply = tabApplyHost != null;
            EquipmentSettingsFeatures currentFeature =
                EquipmentSettingsFeatureUtility.GetFeatureForTab(selectedTabId);
            bool canApplyCurrentTab = CanApplyCurrentTab(selectedTab);

            float statusStart = rect.x;
            if (singleRow)
            {
                float usedWidth = DrawCurrentTabTemplateActions(
                    new Rect(rect.x, rect.y, rect.width, rowHeight), selectedTab);
                statusStart = rect.x + usedWidth + (usedWidth > 0f ? buttonGap : 0f);

                if (host is IEquipmentSettingsPresetLibraryHost presetHost)
                {
                    Rect assignRect = new Rect(statusStart, rect.y, assignWidth, rowHeight);
                    if (Widgets.ButtonText(assignRect,
                        "LillyFramework_AssignTargetsToActivePresetShort".Translate(),
                        true, true, selectedPickerTargets != null && selectedPickerTargets.Count > 0))
                    {
                        presetHost.PresetLibrary.EnsureDefaults();
                        EquipmentPresetDefinition preset = presetHost.PresetLibrary.GetActivePreset();
                        if (preset != null)
                        {
                            foreach (ThingDef target in selectedPickerTargets ?? new List<ThingDef>())
                                presetHost.PresetLibrary.AssignTarget(target, preset.Id);
                            host.WriteSettings();
                            Messages.Message("LillyFramework_TargetsAssigned".Translate(
                                selectedPickerTargetCount, preset.Name), MessageTypeDefOf.PositiveEvent, false);
                        }
                    }
                    TooltipHandler.TipRegion(assignRect,
                        "LillyFramework_AssignTargetsToActivePresetTooltip".Translate());
                    statusStart = assignRect.xMax + buttonGap;
                }
            }
            else if (host is IEquipmentSettingsPresetLibraryHost presetHost)
            {
                Rect assignRect = new Rect(rect.xMax - assignWidth, rect.y, assignWidth, rowHeight);
                Rect tabActionsRect = new Rect(
                    rect.x, rect.y, Mathf.Max(0f, assignRect.x - rect.x - buttonGap), rowHeight);
                DrawCurrentTabTemplateActions(tabActionsRect, selectedTab);

                if (Widgets.ButtonText(assignRect,
                    "LillyFramework_AssignTargetsToActivePresetShort".Translate(),
                    true, true, selectedPickerTargets != null && selectedPickerTargets.Count > 0))
                {
                    presetHost.PresetLibrary.EnsureDefaults();
                    EquipmentPresetDefinition preset = presetHost.PresetLibrary.GetActivePreset();
                    if (preset != null)
                    {
                        foreach (ThingDef target in selectedPickerTargets ?? new List<ThingDef>())
                            presetHost.PresetLibrary.AssignTarget(target, preset.Id);
                        host.WriteSettings();
                        Messages.Message("LillyFramework_TargetsAssigned".Translate(
                            selectedPickerTargetCount, preset.Name), MessageTypeDefOf.PositiveEvent, false);
                    }
                }
                TooltipHandler.TipRegion(assignRect,
                    "LillyFramework_AssignTargetsToActivePresetTooltip".Translate());
            }
            else
            {
                DrawCurrentTabTemplateActions(
                    new Rect(rect.x, rect.y, rect.width, rowHeight), selectedTab);
            }

            Rect applyRow = new Rect(
                rect.x, rect.y + (singleRow ? 0f : 30f), rect.width, rowHeight);
            float right = applyRow.xMax;

            // Restore the original runtime snapshots while keeping profile/preset values.
            if (cancellationHost != null)
            {
                Rect cancelRect = new Rect(
                    right - cancelApplyWidth, applyRow.y, cancelApplyWidth, applyRow.height);
                right = cancelRect.x - buttonGap;
                if (Widgets.ButtonText(cancelRect, "LillyFramework_CancelApply".Translate(),
                    true, true, cancellationHost.HasAppliedChanges))
                {
                    int restoredCount = cancellationHost.CancelAppliedChanges();
                    Messages.Message("LillyFramework_ApplyCancelled".Translate(restoredCount),
                        MessageTypeDefOf.PositiveEvent, false);
                }
                TooltipHandler.TipRegion(cancelRect, "LillyFramework_CancelApplyTooltip".Translate());
            }

            if (supportsTabApply)
            {
                Rect enabledApplyRect = new Rect(
                    right - enabledApplyWidth, applyRow.y, enabledApplyWidth, applyRow.height);
                right = enabledApplyRect.x - buttonGap;
                if (Widgets.ButtonText(enabledApplyRect,
                    "LillyFramework_ApplyEnabledTabs".Translate(), true, true, true))
                {
                    host.Profile.EnsureDefaults();
                    tabApplyHost.ApplyTargetsForEnabledTabs(selectedTargets);
                    host.WriteSettings();
                    Messages.Message("LillyFramework_EnabledTabsApplyComplete".Translate(targetCount),
                        MessageTypeDefOf.PositiveEvent, false);
                }
                TooltipHandler.TipRegion(enabledApplyRect,
                    "LillyFramework_ApplyEnabledTabsTooltip".Translate());
            }

            if (canApplyCurrentTab)
            {
                Rect currentApplyRect = new Rect(
                    right - currentApplyWidth, applyRow.y, currentApplyWidth, applyRow.height);
                right = currentApplyRect.x - buttonGap;
                if (Widgets.ButtonText(currentApplyRect,
                    "LillyFramework_ApplyCurrentTab".Translate(), true, true, true))
                {
                    if (currentFeature != EquipmentSettingsFeatures.None && tabApplyHost != null)
                    {
                        tabApplyHost.ApplyTargetsForTab(selectedTargets, selectedTabId);
                        host.WriteSettings();
                        Messages.Message("LillyFramework_CurrentTabApplyComplete".Translate(
                            selectedTab.Label, targetCount), MessageTypeDefOf.PositiveEvent, false);
                    }
                    else if (selectedTab?.ApplyContent != null)
                    {
                        try
                        {
                            selectedTab.ApplyContent(new EquipmentSettingsContext(
                                host, host.Profile, selectedTargets, selectionTreeStates));
                            host.WriteSettings();
                            Messages.Message("LillyFramework_CustomTabApplyComplete".Translate(
                                selectedTab.Label), MessageTypeDefOf.PositiveEvent, false);
                        }
                        catch (Exception exception)
                        {
                            Log.Warning("[Lilly Framework] Custom tab apply callback failed ("
                                + selectedTab.Id + "): " + exception);
                        }
                    }
                }
                TooltipHandler.TipRegion(currentApplyRect,
                    "LillyFramework_ApplyCurrentTabTooltip".Translate());
            }
            else if (!supportsTabApply)
            {
                Rect applyRect = new Rect(
                    right - legacyApplyWidth, applyRow.y, legacyApplyWidth, rowHeight);
                right = applyRect.x - buttonGap;
                if (Widgets.ButtonText(applyRect,
                    "LillyFramework_Apply".Translate(), true, true, true))
                {
                    host.Profile.EnsureDefaults();
                    host.ApplyTargets(selectedTargets);
                    host.WriteSettings();
                    Messages.Message("LillyFramework_ApplyComplete".Translate(targetCount),
                        MessageTypeDefOf.PositiveEvent, false);
                }
            }

            int enabledTabCount = EquipmentSettingsFeatureUtility.CountEnabledTabs(
                host.EnabledFeatures, host.Profile.DisabledTabIds);
            float statusX = singleRow ? statusStart : applyRow.x;
            float statusWidth = Mathf.Min(320f, Mathf.Max(0f, right - statusX));
            Rect statusRect = new Rect(statusX, applyRow.y, statusWidth, applyRow.height);
            string statusText = "LillyFramework_ApplyStatus".Translate(targetCount, enabledTabCount);
            if (statusWidth > 0f)
            {
                Widgets.Label(statusRect, Text.ClampTextWithEllipsis(statusRect, statusText));
                TooltipHandler.TipRegion(statusRect, statusText);
            }
        }
    }
}