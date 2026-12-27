using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

// Hover-submenu interaction and FloatMenu distance handling are adapted from
// FloatSubMenu by kathanon (BSD 3-Clause); see THIRD_PARTY_NOTICES.txt.
namespace Lilly.Framework.UI
{
    /// <summary>
    /// A hover-opened child menu used by the common template loader.
    /// It keeps the parent FloatMenu alive while the pointer moves between menu levels.
    /// </summary>
    internal sealed class EquipmentSettingsHoverSubMenuOption : FloatMenuOption
    {
        private const float ArrowWidth = 16f;
        private const float ArrowOffset = 4f;
        private const float ArrowAlpha = 0.6f;
        private static readonly Vector2 MenuOffset = new Vector2(-1f, 0f);

        private readonly List<FloatMenuOption> subOptions;
        private ChildFloatMenu subMenu;
        private Action parentCloseCallback;
        private bool parentSetUp;
        private bool subMenuOptionChosen;

        public EquipmentSettingsHoverSubMenuOption(
            string label,
            IEnumerable<FloatMenuOption> options)
            : base(label, NoAction, MenuOptionPriority.Default,
                null, null, ArrowWidth, null, null)
        {
            subOptions = (options ?? Enumerable.Empty<FloatMenuOption>()).ToList();
        }

        private static void NoAction() { }

        private bool IsOpen => subMenu != null && subMenu.IsOpen;

        public override bool DoGUI(Rect rect, bool colonistOrdering, FloatMenu floatMenu)
        {
            if (floatMenu == null)
                return base.DoGUI(rect, colonistOrdering, floatMenu);

            SetupParent(floatMenu);

            MouseArea mouseArea = FindMouseArea(rect, floatMenu);
            if (mouseArea == (IsOpen ? MouseArea.Menu : MouseArea.Option))
                MouseAction(rect, !IsOpen, floatMenu);

            Vector2 mouse = Event.current.mousePosition;
            if (IsOpen && mouseArea == MouseArea.Outside)
                Event.current.mousePosition = new Vector2(rect.x + 2f, rect.y + 2f);

            bool chosen = base.DoGUI(rect, colonistOrdering, floatMenu);
            DrawArrow(rect);
            Event.current.mousePosition = mouse;

            if (subMenuOptionChosen)
            {
                subMenuOptionChosen = false;
                floatMenu.PreOptionChosen(this);
                return true;
            }

            return chosen;
        }

        private static void DrawArrow(Rect rect)
        {
            Rect arrowRect = new Rect(rect.xMax - ArrowWidth - ArrowOffset,
                rect.y, ArrowWidth, rect.height);
            GameFont previousFont = Text.Font;
            TextAnchor previousAnchor = Text.Anchor;
            Color previousColor = GUI.color;

            Text.Font = GameFont.Tiny;
            Text.Anchor = TextAnchor.MiddleRight;
            GUI.color = new Color(
                previousColor.r, previousColor.g, previousColor.b,
                previousColor.a * ArrowAlpha);
            Widgets.Label(arrowRect, ">");

            Text.Font = previousFont;
            Text.Anchor = previousAnchor;
            GUI.color = previousColor;
        }

        private void SetupParent(FloatMenu parent)
        {
            if (parentSetUp || parent is ChildFloatMenu)
                return;

            parentSetUp = true;
            parentCloseCallback = parent.onCloseCallback;
            parent.onCloseCallback = OnParentClose;
        }

        private void OnParentClose()
        {
            CloseSubMenu();
            parentCloseCallback?.Invoke();
        }

        private enum MouseArea
        {
            Option,
            Menu,
            Outside
        }

        private static MouseArea FindMouseArea(Rect option, FloatMenu menu)
        {
            option.height -= 1f;
            if (Mouse.IsOver(option))
                return MouseArea.Option;

            return Mouse.IsOver(menu.windowRect.AtZero())
                ? MouseArea.Menu
                : MouseArea.Outside;
        }

        private void MouseAction(Rect rect, bool enter, FloatMenu parentMenu)
        {
            if (enter)
                OpenSubMenu(parentMenu, rect);
            else
                CloseSubMenu();
        }

        private void OpenSubMenu(FloatMenu parentMenu, Rect optionRect)
        {
            if (IsOpen || subOptions.Count == 0)
                return;

            Vector2 submenuPosition = new Vector2(optionRect.xMax, optionRect.yMin) + MenuOffset;
            Vector2 mouseOffset = submenuPosition - Event.current.mousePosition;
            subMenu = new ChildFloatMenu(
                this, subOptions, mouseOffset, parentMenu.vanishIfMouseDistant);
            Find.WindowStack.Add(subMenu);
            MenuGroup.Open(parentMenu, subMenu);
        }

        private void CloseSubMenu()
        {
            if (!IsOpen)
                return;

            Find.WindowStack.TryRemove(subMenu, doCloseSound: false);
            subMenu = null;
        }

        private sealed class ChildFloatMenu : FloatMenu
        {
            private readonly EquipmentSettingsHoverSubMenuOption parent;
            private readonly List<FloatMenuOption> childOptions;
            private readonly Vector2 mouseOffset;

            public ChildFloatMenu(
                EquipmentSettingsHoverSubMenuOption parent,
                List<FloatMenuOption> options,
                Vector2 mouseOffset,
                bool vanishIfMouseDistant)
                : base(options)
            {
                this.parent = parent;
                childOptions = options;
                this.mouseOffset = mouseOffset;
                onlyOneOfTypeAllowed = false;
                this.vanishIfMouseDistant = vanishIfMouseDistant;
            }

            protected override void SetInitialSizeAndPosition()
            {
                Vector2 position = Verse.UI.MousePositionOnUIInverted + mouseOffset;
                Vector2 size = InitialSize;
                float x = Mathf.Min(position.x, Verse.UI.screenWidth - size.x);
                float y = Mathf.Min(position.y, Verse.UI.screenHeight - size.y);
                windowRect = new Rect(x, y, size.x, size.y);
            }

            public override void PreOptionChosen(FloatMenuOption option)
            {
                parent.subMenuOptionChosen = true;
                base.PreOptionChosen(option);
            }

            public override void PreClose()
            {
                foreach (EquipmentSettingsHoverSubMenuOption child in
                    childOptions.OfType<EquipmentSettingsHoverSubMenuOption>())
                    child.CloseSubMenu();

                MenuGroup.Close(this);
                base.PreClose();
            }
        }

        private sealed class MenuGroup
        {
            private static readonly Dictionary<FloatMenu, MenuGroup> Groups =
                new Dictionary<FloatMenu, MenuGroup>();

            private readonly List<FloatMenu> menus = new List<FloatMenu>();
            private readonly List<Rect> menuRects = new List<Rect>();
            private bool distanceCacheValid;
            private Vector2 cachedMousePosition;
            private float cachedMinimumDistance;

            private MenuGroup(FloatMenu parent, FloatMenu child)
            {
                Add(parent);
                Add(child);
            }

            private void Add(FloatMenu menu)
            {
                if (!menus.Contains(menu))
                {
                    menus.Add(menu);
                    menuRects.Add(menu.windowRect.ContractedBy(-5f));
                }

                Groups[menu] = this;
                distanceCacheValid = false;
            }

            private void RemoveAt(int index)
            {
                Groups.Remove(menus[index]);
                menus.RemoveAt(index);
                menuRects.RemoveAt(index);
                distanceCacheValid = false;
            }

            private void Remove(FloatMenu menu)
            {
                int index = menus.IndexOf(menu);
                if (index < 0)
                    return;
                if (index > 0)
                    RemoveAt(index);

                if (menus.Count == 1 || index == 0)
                {
                    for (int i = menus.Count - 1; i >= 0; i--)
                        RemoveAt(i);
                }
            }

            public static void Open(FloatMenu parent, FloatMenu child)
            {
                if (Groups.TryGetValue(parent, out MenuGroup group))
                    group.Add(child);
                else
                    new MenuGroup(parent, child);
            }

            public static void Close(FloatMenu menu)
            {
                if (Groups.TryGetValue(menu, out MenuGroup group))
                    group.Remove(menu);
            }

            public static bool TryGetMinimumDistance(FloatMenu menu, out float distance)
            {
                if (Groups.TryGetValue(menu, out MenuGroup group))
                {
                    distance = group.MinimumDistance;
                    return true;
                }

                distance = 0f;
                return false;
            }

            private float MinimumDistance
            {
                get
                {
                    Vector2 mousePosition = Verse.UI.MousePositionOnUIInverted;
                    if (!distanceCacheValid || mousePosition != cachedMousePosition)
                    {
                        distanceCacheValid = true;
                        cachedMousePosition = mousePosition;
                        cachedMinimumDistance = menuRects.Min(rect =>
                            GenUI.DistFromRect(rect, mousePosition));
                    }

                    return cachedMinimumDistance;
                }
            }
        }

        internal static bool ShouldReplaceDistanceFor(FloatMenu menu, ref float distance)
        {
            if (!MenuGroup.TryGetMinimumDistance(menu, out float minimumDistance))
                return false;

            distance = minimumDistance;
            return true;
        }
    }

    [HarmonyPatch(typeof(FloatMenu), "UpdateBaseColor")]
    internal static class EquipmentSettingsFloatMenuDistancePatch
    {
        private static bool replaceDistance;
        private static float replacementDistance;

        [HarmonyPrefix]
        private static void Prefix(FloatMenu __instance)
        {
            replaceDistance = EquipmentSettingsHoverSubMenuOption
                .ShouldReplaceDistanceFor(__instance, ref replacementDistance);
        }

        [HarmonyPostfix]
        private static void Postfix()
        {
            replaceDistance = false;
        }

        internal static bool TryGet(out float distance)
        {
            distance = replacementDistance;
            return replaceDistance;
        }
    }

    [HarmonyPatch(typeof(GenUI), nameof(GenUI.DistFromRect))]
    internal static class EquipmentSettingsFloatMenuDistanceCalculationPatch
    {
        [HarmonyPrefix]
        private static bool Prefix(ref float __result)
        {
            if (!EquipmentSettingsFloatMenuDistancePatchState.TryGet(out float distance))
                return true;

            __result = distance;
            return false;
        }
    }

    internal static class EquipmentSettingsFloatMenuDistancePatchState
    {
        public static bool TryGet(out float distance)
        {
            return EquipmentSettingsFloatMenuDistancePatch.TryGet(out distance);
        }
    }
}
