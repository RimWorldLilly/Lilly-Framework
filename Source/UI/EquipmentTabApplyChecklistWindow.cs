using System;
using System.Collections.Generic;
using System.Linq;
using Lilly.Framework.Integration;
using UnityEngine;
using Verse;

namespace Lilly.Framework.UI
{
    /// <summary>
    /// Checklist opened by right-clicking a tab. Checked common tabs participate in batch application.
    /// </summary>
    public sealed class EquipmentTabApplyChecklistWindow : Window
    {
        private readonly IEquipmentSettingsHost host;
        private readonly List<EquipmentSettingsTab> commonTabs;
        private Vector2 scrollPosition;

        public EquipmentTabApplyChecklistWindow(
            IEquipmentSettingsHost host,
            IEnumerable<EquipmentSettingsTab> tabs)
        {
            this.host = host ?? throw new ArgumentNullException(nameof(host));
            this.host.Profile?.EnsureDefaults();

            commonTabs = (tabs ?? Enumerable.Empty<EquipmentSettingsTab>())
                .Where(tab => tab != null
                    && tab.Id != EquipmentSettingsTabIds.TargetPicker
                    && EquipmentSettingsTabRegistry.CommonTabIds.Contains(tab.Id))
                .ToList();

            forcePause = false;
            absorbInputAroundWindow = true;
            closeOnClickedOutside = true;
            doCloseX = true;
            doCloseButton = false;
            draggable = true;
            resizeable = false;
            preventCameraMotion = true;
        }

        public override Vector2 InitialSize =>
            new Vector2(360f, Mathf.Clamp(36f + commonTabs.Count * 27f + 24f, 300f, 430f));

        protected override float Margin => 0f;

        public override void DoWindowContents(Rect inRect)
        {
            if (host.Profile == null)
            {
                Widgets.Label(inRect, "LillyFramework_NoProfile".Translate());
                return;
            }

            host.Profile.EnsureDefaults();
            Widgets.DrawMenuSection(inRect);
            Rect inner = inRect.ContractedBy(8f);
            Rect titleRect = new Rect(inner.x, inner.y, inner.width, 28f);
            Widgets.Label(titleRect, "LillyFramework_ApplyTabChecklistTitle".Translate());
            TooltipHandler.TipRegion(titleRect, "LillyFramework_ApplyTabChecklistTooltip".Translate());

            Rect listRect = new Rect(inner.x, titleRect.yMax + 4f,
                inner.width, Mathf.Max(0f, inner.yMax - titleRect.yMax - 4f));
            const float rowHeight = 27f;
            float viewHeight = Mathf.Max(listRect.height, commonTabs.Count * rowHeight);
            Rect viewRect = new Rect(0f, 0f, Mathf.Max(0f, listRect.width - 16f), viewHeight);

            Widgets.BeginScrollView(listRect, ref scrollPosition, viewRect);
            for (int i = 0; i < commonTabs.Count; i++)
            {
                EquipmentSettingsTab tab = commonTabs[i];
                Rect rowRect = new Rect(0f, i * rowHeight, viewRect.width, rowHeight);
                bool wasEnabled = host.Profile.IsTabEnabled(tab.Id);
                bool isEnabled = wasEnabled;

                Rect checkboxRect = new Rect(rowRect.x + 2f, rowRect.y + 1f, 24f, 24f);
                Widgets.Checkbox(new Vector2(checkboxRect.x, checkboxRect.y), ref isEnabled);

                Rect labelRect = new Rect(checkboxRect.xMax + 5f, rowRect.y,
                    Mathf.Max(0f, rowRect.width - checkboxRect.width - 9f), rowHeight);
                Widgets.Label(labelRect, Text.ClampTextWithEllipsis(labelRect, tab.Label));
                TooltipHandler.TipRegion(rowRect, tab.Label);

                if (isEnabled != wasEnabled)
                {
                    host.Profile.SetTabEnabled(tab.Id, isEnabled);
                    host.WriteSettings();
                }
            }
            Widgets.EndScrollView();
        }
    }
}
