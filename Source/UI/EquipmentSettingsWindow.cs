using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Lilly.Framework.Application;
using Lilly.Framework.Integration;
using Lilly.Framework.Settings;
using RimWorld;
using UnityEngine;
using Verse;

namespace Lilly.Framework.UI
{
    public sealed class EquipmentSettingsWindow : Window
    {
        private readonly IEquipmentSettingsHost host;
        private readonly Dictionary<string, Vector2> scrollByTab = new Dictionary<string, Vector2>(StringComparer.Ordinal);
        private readonly HashSet<string> selectedTargetNames = new HashSet<string>(StringComparer.Ordinal);
        private readonly Dictionary<string, string> targetSearchByWindow = new Dictionary<string, string>(StringComparer.Ordinal);
        private readonly string clipboardId = Guid.NewGuid().ToString("N");
        private List<ThingDef> cachedAllTargets;
        private string selectedTabId;
        private string targetSearch = string.Empty;
        private string templateNameBuffer = string.Empty;
        private EquipmentSettingsProfile copiedTab;
        private string copiedTabId;
        private bool targetSelectionInitialized;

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
        }

        public override Vector2 InitialSize =>
            new Vector2(
                Mathf.Clamp(global::Verse.UI.screenWidth * 0.94f, 980f, 1700f),
                Mathf.Clamp(global::Verse.UI.screenHeight * 0.88f, 650f, 1150f));

        protected override float Margin => 0f;

        public override void PreClose()
        {
            host.WriteSettings();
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
            Rect titleRect = new Rect(content.x, content.y, content.width, 26f);
            Widgets.Label(titleRect, host.WindowTitle);
            if (host is IEquipmentSettingsPresetLibraryHost presetHost)
            {
                presetHost.PresetLibrary.EnsureDefaults();
                EquipmentPresetDefinition activePreset = presetHost.PresetLibrary.GetActivePreset();
                float manageWidth = 116f;
                float activeWidth = Mathf.Min(230f, content.width * 0.26f);
                Rect manageRect = new Rect(content.xMax - manageWidth, content.y, manageWidth, 25f);
                Rect activeRect = new Rect(manageRect.x - activeWidth - 5f, content.y, activeWidth, 25f);
                if (Widgets.ButtonText(activeRect,
                    "LillyFramework_ActivePreset".Translate(activePreset?.Name ?? string.Empty)))
                {
                    List<FloatMenuOption> options = presetHost.PresetLibrary.Presets.Select(preset =>
                        new FloatMenuOption(preset.Name, () =>
                        {
                            presetHost.ActivePresetId = preset.Id;
                            host.WriteSettings();
                        })).ToList();
                    Find.WindowStack.Add(new FloatMenu(options));
                }
                if (Widgets.ButtonText(manageRect, "LillyFramework_ManagePresets".Translate()))
                    Find.WindowStack.Add(new EquipmentPresetLibraryWindow(presetHost));
            }

            if (cachedAllTargets == null)
            {
                cachedAllTargets = (host.GetTargets() ?? Enumerable.Empty<ThingDef>())
                    .Where(def => def != null)
                    .Distinct()
                    .OrderBy(def => def.modContentPack?.Name ?? "Core", StringComparer.OrdinalIgnoreCase)
                    .ThenBy(def => def.label ?? def.defName, StringComparer.OrdinalIgnoreCase)
                    .ToList();
            }
            List<ThingDef> allTargets = cachedAllTargets;

            bool showTargetPicker = (host.EnabledFeatures & EquipmentSettingsFeatures.TargetPicker) != 0;
            InitializeTargetSelection(allTargets);

            List<ThingDef> selectedTargets = showTargetPicker
                ? allTargets.Where(def => selectedTargetNames.Contains(TargetSelectionKey(def))).ToList()
                : allTargets;

            var context = new EquipmentSettingsContext(host, host.Profile, selectedTargets);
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

            float footerHeight = 34f;
            float bodyY = content.y + 32f;
            Rect body = new Rect(content.x, bodyY, content.width, content.height - 32f - footerHeight);
            Rect footer = new Rect(content.x, body.yMax + 4f, content.width, footerHeight);

            if (showTargetPicker)
            {
                float targetWidth = Mathf.Clamp(body.width * 0.25f, 220f, 360f);
                Rect targetRect = new Rect(body.x, body.y, targetWidth, body.height);
                Rect editorRect = new Rect(targetRect.xMax + 7f, body.y,
                    Mathf.Max(100f, body.width - targetWidth - 7f), body.height);
                DrawTargetPicker(targetRect, allTargets);
                DrawEditor(editorRect, tabs, context);
            }
            else
            {
                DrawEditor(body, tabs, context);
            }

            DrawFooter(footer, selectedTargets);
        }

        private string TargetSelectionKey(ThingDef target)
        {
            if (target == null)
                return string.Empty;
            return host is IEquipmentSettingsPresetLibraryHost
                ? EquipmentPresetLibrary.GetTargetKey(target)
                : target.defName;
        }

        private void InitializeTargetSelection(List<ThingDef> allTargets)
        {
            if (targetSelectionInitialized)
                return;

            foreach (ThingDef target in allTargets)
                selectedTargetNames.Add(TargetSelectionKey(target));
            targetSelectionInitialized = true;
        }

        private void DrawTargetPicker(Rect rect, List<ThingDef> allTargets)
        {
            Widgets.DrawMenuSection(rect);
            Rect inner = rect.ContractedBy(6f);
            Widgets.Label(new Rect(inner.x, inner.y, inner.width, 24f),
                "LillyFramework_Targets".Translate(allTargets.Count));

            float y = inner.y + 26f;
            Widgets.Label(new Rect(inner.x, y, 45f, 24f), "LillyFramework_Search".Translate());
            targetSearch = Widgets.TextField(new Rect(inner.x + 48f, y, inner.width - 48f, 24f), targetSearch);
            y += 28f;

            float buttonGap = 4f;
            float buttonWidth = (inner.width - buttonGap) * 0.5f;
            if (Widgets.ButtonText(new Rect(inner.x, y, buttonWidth, 24f), "LillyFramework_SelectAll".Translate()))
            {
                foreach (ThingDef target in FilterTargets(allTargets))
                    selectedTargetNames.Add(TargetSelectionKey(target));
            }
            if (Widgets.ButtonText(new Rect(inner.x + buttonWidth + buttonGap, y, buttonWidth, 24f),
                "LillyFramework_Clear".Translate()))
            {
                foreach (ThingDef target in FilterTargets(allTargets))
                    selectedTargetNames.Remove(TargetSelectionKey(target));
            }
            y += 29f;

            Rect listRect = new Rect(inner.x, y, inner.width, inner.yMax - y);
            List<ThingDef> visible = FilterTargets(allTargets);
            int modGroups = visible.Select(def => def.modContentPack?.PackageId ?? "Core")
                .Distinct(StringComparer.OrdinalIgnoreCase).Count();
            float viewHeight = Mathf.Max(listRect.height, visible.Count * 25f + modGroups * 22f + 8f);
            Rect viewRect = new Rect(0f, 0f, listRect.width - 16f, viewHeight);
            Vector2 scroll = targetScroll;
            Widgets.BeginScrollView(listRect, ref scroll, viewRect);
            targetScroll = scroll;

            float rowY = 0f;
            string previousMod = null;
            foreach (ThingDef target in visible)
            {
                string modName = target.modContentPack?.Name ?? "Core";
                if (!string.Equals(previousMod, modName, StringComparison.Ordinal))
                {
                    Widgets.Label(new Rect(0f, rowY, viewRect.width, 22f), modName);
                    rowY += 22f;
                    previousMod = modName;
                }

                bool selected = selectedTargetNames.Contains(TargetSelectionKey(target));
                Widgets.CheckboxLabeled(new Rect(4f, rowY, viewRect.width - 6f, 24f),
                    target.LabelCap + " [" + target.defName + "]", ref selected);
                if (selected)
                    selectedTargetNames.Add(TargetSelectionKey(target));
                else
                    selectedTargetNames.Remove(TargetSelectionKey(target));
                TooltipHandler.TipRegion(new Rect(4f, rowY, viewRect.width - 6f, 24f),
                    target.LabelCap + "\n" + target.defName + "\n" + modName);
                rowY += 25f;
            }

            if (visible.Count == 0)
                Widgets.Label(new Rect(4f, 4f, viewRect.width - 8f, 24f), "LillyFramework_NoResults".Translate());

            Widgets.EndScrollView();
        }

        private Vector2 targetScroll;

        private List<ThingDef> FilterTargets(IEnumerable<ThingDef> targets)
        {
            string search = (targetSearch ?? string.Empty).Trim();
            if (search.Length == 0)
                return targets.ToList();

            return targets.Where(def =>
                Contains(def.label, search) || Contains(def.defName, search)
                || Contains(def.modContentPack?.Name, search)
                || Contains(def.modContentPack?.PackageId, search)).ToList();
        }

        private static bool Contains(string value, string search)
        {
            return !string.IsNullOrEmpty(value)
                && value.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private void DrawEditor(Rect rect, List<EquipmentSettingsTab> tabs, EquipmentSettingsContext context)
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

                if (Widgets.ButtonInvisible(tabRect))
                    selectedTabId = tabs[i].Id;

                Color old = GUI.color;
                TextAnchor oldAnchor = Text.Anchor;
                GUI.color = selected ? Color.white : new Color(0.86f, 0.89f, 0.92f, 1f);
                Text.Anchor = TextAnchor.MiddleCenter;
                Widgets.Label(tabRect.ContractedBy(2f), tabs[i].Label);
                GUI.color = old;
                Text.Anchor = oldAnchor;
            }

            float actionY = tabY + rows * tabHeight + (rows - 1) * tabGap + 5f;
            Rect actionRect = new Rect(inner.x, actionY, inner.width, 25f);
            EquipmentSettingsTab selectedTab = tabs.FirstOrDefault(tab => tab.Id == selectedTabId);
            DrawTabActions(actionRect, selectedTab);

            float contentY = actionRect.yMax + 5f;
            Rect contentRect = new Rect(inner.x, contentY, inner.width,
                Mathf.Max(60f, inner.yMax - contentY));
            Vector2 scroll = scrollByTab.TryGetValue(selectedTab.Id, out Vector2 oldScroll)
                ? oldScroll : Vector2.zero;
            float estimatedHeight = Mathf.Max(contentRect.height, 1200f);
            Rect viewRect = new Rect(0f, 0f, contentRect.width - 18f, estimatedHeight);
            Widgets.BeginScrollView(contentRect, ref scroll, viewRect);
            selectedTab.DrawContent(new Rect(0f, 0f, viewRect.width, viewRect.height), context);
            scrollByTab[selectedTab.Id] = scroll;
            Widgets.EndScrollView();
        }

        private void DrawTabActions(Rect rect, EquipmentSettingsTab tab)
        {
            if (tab == null || !EquipmentSettingsTabRegistry.CommonTabIds.Contains(tab.Id))
                return;

            float gap = 4f;
            float buttonWidth = 72f;
            float x = rect.x;
            if (Widgets.ButtonText(new Rect(x, rect.y, buttonWidth, rect.height),
                "LillyFramework_Copy".Translate()))
            {
                copiedTab = host.Profile.CreateTabSnapshot(tab.Id);
                copiedTabId = tab.Id;
            }
            x += buttonWidth + gap;

            bool canPaste = copiedTab != null && copiedTabId == tab.Id;
            if (Widgets.ButtonText(new Rect(x, rect.y, buttonWidth, rect.height),
                "LillyFramework_Paste".Translate(), true, true, canPaste))
            {
                host.Profile.CopyTabFrom(copiedTab, tab.Id);
                host.WriteSettings();
            }
            x += buttonWidth + gap;

            float remaining = Mathf.Max(120f, rect.xMax - x);
            float nameWidth = Mathf.Min(180f, remaining * 0.42f);
            templateNameBuffer = Widgets.TextField(new Rect(x, rect.y, nameWidth, rect.height), templateNameBuffer);
            x += nameWidth + gap;

            float saveWidth = 72f;
            if (Widgets.ButtonText(new Rect(x, rect.y, saveWidth, rect.height),
                "LillyFramework_SaveTemplate".Translate()))
            {
                string name = (templateNameBuffer ?? string.Empty).Trim();
                if (name.Length == 0)
                    name = tab.Label + " " + DateTime.Now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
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
                templateNameBuffer = string.Empty;
                host.WriteSettings();
            }
            x += saveWidth + gap;

            if (Widgets.ButtonText(new Rect(x, rect.y, Mathf.Max(58f, rect.xMax - x), rect.height),
                "LillyFramework_LoadTemplate".Translate()))
            {
                List<EquipmentSettingsTemplate> templateStore =
                    host is IEquipmentSettingsPresetLibraryHost presetHost
                        ? presetHost.PresetLibrary.SharedTemplates.TabTemplates
                        : host.Profile.Templates;
                List<EquipmentSettingsTemplate> templates = templateStore
                    .Where(item => item.TabId == tab.Id).ToList();
                List<FloatMenuOption> options = templates.Select(item =>
                    new FloatMenuOption(item.Name, () =>
                    {
                        host.Profile.CopyTabFrom(item.Snapshot, tab.Id);
                        host.WriteSettings();
                    })).ToList();
                if (options.Count == 0)
                    options.Add(new FloatMenuOption("LillyFramework_NoTemplates".Translate(), null));
                Find.WindowStack.Add(new FloatMenu(options));
            }
        }

        private void DrawFooter(Rect rect, List<ThingDef> selectedTargets)
        {
            int targetCount = selectedTargets?.Count ?? 0;
            const float buttonGap = 5f;
            const float applyWidth = 145f;
            float assignWidth = host is IEquipmentSettingsPresetLibraryHost ? 190f : 0f;

            Rect applyRect = new Rect(rect.xMax - applyWidth, rect.y, applyWidth, rect.height);
            if (Widgets.ButtonText(applyRect, "LillyFramework_Apply".Translate(), true, true, true))
            {
                host.Profile.EnsureDefaults();
                host.ApplyTargets(selectedTargets);
                host.WriteSettings();
                Messages.Message("LillyFramework_ApplyComplete".Translate(selectedTargets.Count),
                    MessageTypeDefOf.PositiveEvent, false);
            }

            if (host is IEquipmentSettingsPresetLibraryHost presetHost)
            {
                Rect assignRect = new Rect(applyRect.x - assignWidth - buttonGap,
                    rect.y, assignWidth, rect.height);
                if (Widgets.ButtonText(assignRect,
                    "LillyFramework_AssignTargetsToActivePreset".Translate(),
                    true, true, selectedTargets != null && selectedTargets.Count > 0))
                {
                    presetHost.PresetLibrary.EnsureDefaults();
                    EquipmentPresetDefinition preset = presetHost.PresetLibrary.GetActivePreset();
                    if (preset != null)
                    {
                        foreach (ThingDef target in selectedTargets ?? new List<ThingDef>())
                            presetHost.PresetLibrary.AssignTarget(target, preset.Id);
                        host.WriteSettings();
                        Messages.Message("LillyFramework_TargetsAssigned".Translate(
                            selectedTargets.Count, preset.Name), MessageTypeDefOf.PositiveEvent, false);
                    }
                }
            }

            float statusWidth = rect.width - applyWidth - assignWidth
                - buttonGap * (assignWidth > 0f ? 2f : 1f);
            Widgets.Label(new Rect(rect.x, rect.y, Mathf.Max(100f, statusWidth), rect.height),
                "LillyFramework_SelectedTargetCount".Translate(targetCount));
        }
    }
}