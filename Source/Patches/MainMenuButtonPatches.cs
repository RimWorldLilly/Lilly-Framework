using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using Lilly.Framework.UI;
using RimWorld;
using UnityEngine;
using Verse;

namespace Lilly.Framework.Patches
{
    /// <summary>Coordinates layout changes while the vanilla main-menu controls are drawn.</summary>
    internal static class MainMenuButtonPatchState
    {
        [ThreadStatic] internal static bool DrawingMainMenu;
        [ThreadStatic] internal static bool DrawingPrimaryList;
        [ThreadStatic] internal static bool DrawingInGameMenuPrimaryList;
        [ThreadStatic] internal static bool DrawingRegisteredButton;
        [ThreadStatic] internal static bool HasVisibleInGameMenuButtons;
        [ThreadStatic] internal static int VisibleInGameMenuButtonCount;
        [ThreadStatic] internal static float InGameMenuColumnWidth;
        [ThreadStatic] internal static float FavoritesPanelWidth;

        internal static Vector2 ScrollPosition;
        internal static Vector2 InGameScrollPosition;
        internal static float MainMenuScreenTop;
        internal static float MainMenuGroupHeight;

        internal static void BeginMainMenu()
        {
            DrawingMainMenu = true;
            DrawingPrimaryList = false;
            DrawingInGameMenuPrimaryList = false;
            List<InGameMenuButtonRegistry.Registration> visibleInGameButtons =
                Current.ProgramState == ProgramState.Playing
                    ? InGameMenuButtonRegistry.GetVisibleButtons()
                    : null;
            VisibleInGameMenuButtonCount = visibleInGameButtons == null
                ? 0
                : visibleInGameButtons.Count;
            HasVisibleInGameMenuButtons = VisibleInGameMenuButtonCount > 0;
            InGameMenuColumnWidth = HasVisibleInGameMenuButtons
                ? InGameMenuButtonRegistry.GetEffectiveColumnWidth(visibleInGameButtons)
                : InGameMenuButtonRegistry.ColumnWidth;
            FavoritesPanelWidth = Current.ProgramState == ProgramState.Playing
                && FavoriteShortcutRegistry.HasVisibleFavorites()
                    ? FavoriteShortcutRegistry.PanelWidth
                    : 0f;
        }

        internal static void EndMainMenu()
        {
            DrawingPrimaryList = false;
            DrawingInGameMenuPrimaryList = false;
            HasVisibleInGameMenuButtons = false;
            VisibleInGameMenuButtonCount = 0;
            InGameMenuColumnWidth = 0f;
            FavoritesPanelWidth = 0f;
            MainMenuScreenTop = 0f;
            MainMenuGroupHeight = 0f;
            DrawingMainMenu = false;
        }
    }

    [HarmonyPatch]
    internal static class InGameMenuWindowSizePatch
    {
        private const float AdditionalInGameMenuHeight = 120f;

        private static MethodBase TargetMethod()
        {
            return AccessTools.PropertyGetter(
                typeof(MainTabWindow_Menu),
                nameof(MainTabWindow_Menu.RequestedTabSize));
        }

        private static void Postfix(ref Vector2 __result)
        {
            if (Current.ProgramState != ProgramState.Playing)
                return;

            // MainTabWindow_Menu is anchored to the bottom-right. Increasing its
            // RequestedTabSize therefore grows the real window upward and to the left.
            __result.y += AdditionalInGameMenuHeight;

            // Reserve room for the favorites panel to the left of the option
            // column. The panel width is clamped to the available screen space
            // so the right-anchored window never leaves the screen.
            if (FavoriteShortcutRegistry.HasVisibleFavorites())
            {
                float screenLimit = Mathf.Max(
                    170f,
                    Verse.UI.screenWidth - 198f);
                float panelWidth = Mathf.Min(
                    FavoriteShortcutRegistry.PanelWidth,
                    Mathf.Max(0f, screenLimit - InGameMenuButtonRegistry.ColumnWidth));
                __result.x += panelWidth;
            }

            List<InGameMenuButtonRegistry.Registration> visibleButtons =
                InGameMenuButtonRegistry.GetVisibleButtons();
            if (visibleButtons.Count == 0)
                return;

            float effectiveColumnWidth =
                InGameMenuButtonRegistry.GetEffectiveColumnWidth(visibleButtons);
            // MainTabWindow applies its 18 px margin on both sides. The right-hand
            // vanilla links column also needs 145 px plus its 17 px gap.
            float requiredWindowWidth = effectiveColumnWidth + 198f;
            __result.x = Mathf.Max(__result.x, requiredWindowWidth);

            // RegisterBefore entries need real space above the vanilla Save row.
            // Allocate that space on the parent window, not by moving a local GUI Rect.
            if (InGameMenuButtonRegistry.ExpandUpwardForRegisteredButtons)
                __result.y += InGameMenuButtonRegistry.GetVisibleRegisteredButtonsHeight();
        }
    }

    [HarmonyPatch]
    internal static class MainMenuDrawerLayoutPatch
    {
        // Used by the layout calculation in this patch; keep it local because the
        // option-list patch's constant is private to its own class.
        private const float ScrollbarWidth = 16f;

        private static MethodBase TargetMethod()
        {
            Type type = AccessTools.TypeByName("RimWorld.MainMenuDrawer");
            return AccessTools.Method(type, "DoMainMenuControls", new[] { typeof(Rect), typeof(bool) });
        }

        private static bool columnWidthConstantFound;

        private static float GetCurrentColumnWidth()
        {
            if (Current.ProgramState == ProgramState.Entry)
                return MainMenuButtonRegistry.ColumnWidth;

            if (Current.ProgramState == ProgramState.Playing
                && MainMenuButtonPatchState.HasVisibleInGameMenuButtons)
                return MainMenuButtonPatchState.InGameMenuColumnWidth;

            return 170f;
        }

        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            MethodInfo columnWidthGetter = AccessTools.Method(
                typeof(MainMenuDrawerLayoutPatch),
                nameof(GetCurrentColumnWidth));
            bool replaced = false;

            foreach (CodeInstruction instruction in instructions)
            {
                if (!replaced
                    && instruction.opcode == OpCodes.Ldc_R4
                    && instruction.operand is float constant
                    && Mathf.Abs(constant - 170f) < 0.01f)
                {
                    yield return new CodeInstruction(OpCodes.Call, columnWidthGetter);
                    replaced = true;
                    continue;
                }

                yield return instruction;
            }

            columnWidthConstantFound = replaced;
            if (!replaced)
                Log.Warning("[Lilly Framework] Could not locate the vanilla 170px main-menu column width. The main-menu width adjustment may be incomplete for this game build.");
        }

        private static void Prefix(ref Rect rect)
        {
            MainMenuButtonPatchState.BeginMainMenu();

            if (Current.ProgramState == ProgramState.Entry)
            {
                float addedWidth = MainMenuButtonRegistry.ColumnWidth - 170f;
                if (addedWidth > 0f)
                {
                    // Extend the title-menu column to the left while preserving its right edge.
                    rect.x -= addedWidth;
                    rect.width += addedWidth;
                }

                // Keep the menu's top edge in place and use available space below it.
                // The list itself scrolls if its content exceeds this expanded viewport.
                float extraHeight = Mathf.Min(
                    MainMenuButtonRegistry.BottomExpansion,
                    Mathf.Max(0f, Verse.UI.screenHeight - rect.yMax - 20f));
                rect.height += extraHeight;
            }
            else if (Current.ProgramState == ProgramState.Playing)
            {
                // In-game Rect coordinates are local to MainTabWindow_Menu's content
                // area. The parent window has already been resized by
                // InGameMenuWindowSizePatch; do not treat these local coordinates as
                // screen coordinates or expand the child group a second time.
                if (!MainMenuButtonPatchState.HasVisibleInGameMenuButtons)
                    MainMenuButtonPatchState.InGameMenuColumnWidth = 170f;

                // Shift the whole in-game menu group right by the reserved
                // favorites panel width so the panel gets the space on the left.
                // The parent window already grew left by the same amount, so
                // the right edge (and the web-links column) stays in place.
                float favoritesPanelWidth = MainMenuButtonPatchState.FavoritesPanelWidth;
                if (favoritesPanelWidth > 0f && rect.width > favoritesPanelWidth)
                {
                    rect.x += favoritesPanelWidth;
                    rect.width -= favoritesPanelWidth;
                }
            }

            // The title-screen Rect is screen-space; the in-game menu Rect is local to
            // its right-anchored MainTabWindow_Menu parent.
            MainMenuButtonPatchState.MainMenuScreenTop =
                Current.ProgramState == ProgramState.Playing ? 0f : rect.y;
            MainMenuButtonPatchState.MainMenuGroupHeight = rect.height;
        }

        private static void Postfix()
        {
            if (Current.ProgramState == ProgramState.Playing
                && MainMenuButtonPatchState.DrawingMainMenu)
            {
                // The favorites panel occupies the reserved strip to the left
                // of the shifted option column, inside the menu window.
                float favoritesPanelWidth = MainMenuButtonPatchState.FavoritesPanelWidth;
                if (favoritesPanelWidth > 0f)
                {
                    float panelHeight = Mathf.Max(
                        0f,
                        MainMenuButtonPatchState.MainMenuGroupHeight);
                    var panelRect = new Rect(0f, 0f, favoritesPanelWidth, panelHeight);
                    FavoriteShortcutPanelDrawer.Draw(panelRect);
                }
            }

            MainMenuButtonPatchState.EndMainMenu();
        }

        private static Exception Finalizer(Exception __exception)
        {
            MainMenuButtonPatchState.EndMainMenu();
            return __exception;
        }
    }

    [HarmonyPatch]
    internal static class MainMenuOptionListingPatch
    {
        private const float ScrollbarWidth = 16f;

        private static readonly HashSet<string> MissingTargetWarnings =
            new HashSet<string>(StringComparer.Ordinal);

        private static MethodBase TargetMethod()
        {
            return AccessTools.Method(
                typeof(OptionListingUtility),
                "DrawOptionListing",
                new[] { typeof(Rect), typeof(List<ListableOption>) });
        }

        private static string NormalizeLabel(string label)
        {
            return string.IsNullOrWhiteSpace(label) ? null : label.Trim();
        }

        /// <summary>
        /// Resolves a registered target at draw time, not when the consumer registers it.
        /// Vanilla ListableOption instances expose their localized display label, so a
        /// translation key such as "Mods" must be translated using the active language
        /// immediately before matching. Already-localized labels remain valid as well.
        /// </summary>
        private static string ResolveTargetLabel(string targetLabel)
        {
            string normalized = NormalizeLabel(targetLabel);
            if (normalized == null)
                return null;

            string translated = NormalizeLabel(normalized.Translate().ToString());
            return translated ?? normalized;
        }

        private static float AvailableViewportHeight(float localTop)
        {
            float parentGroupAvailable = Mathf.Max(
                0f, MainMenuButtonPatchState.MainMenuGroupHeight - localTop);

            // The in-game menu is clipped by its actual MainTabWindow_Menu parent.
            // Its height is screen-clamped by MainTabWindow.InitialSize, so local
            // parent bounds are the authoritative viewport limit here.
            if (Current.ProgramState == ProgramState.Playing)
                return parentGroupAvailable;

            float absoluteTop = MainMenuButtonPatchState.MainMenuScreenTop + localTop;
            float screenAvailable = Mathf.Max(
                0f, Verse.UI.screenHeight - absoluteTop - 20f);
            return Mathf.Min(screenAvailable, parentGroupAvailable);
        }

        private static float GetCurrentOptionSpacing()
        {
            if (!MainMenuButtonPatchState.DrawingPrimaryList)
                return 7f;

            return MainMenuButtonPatchState.DrawingInGameMenuPrimaryList
                ? InGameMenuButtonRegistry.OptionSpacing
                : MainMenuButtonRegistry.OptionSpacing;
        }

        private static IEnumerable<CodeInstruction> Transpiler(
            IEnumerable<CodeInstruction> instructions)
        {
            MethodInfo spacingGetter = AccessTools.Method(
                typeof(MainMenuOptionListingPatch),
                nameof(GetCurrentOptionSpacing));
            bool replaced = false;

            foreach (CodeInstruction instruction in instructions)
            {
                if (!replaced
                    && instruction.opcode == OpCodes.Ldc_R4
                    && instruction.operand is float constant
                    && Mathf.Abs(constant - 7f) < 0.01f)
                {
                    yield return new CodeInstruction(OpCodes.Call, spacingGetter);
                    replaced = true;
                    continue;
                }

                yield return instruction;
            }

            if (!replaced)
                Log.Warning("[Lilly Framework] Could not locate the vanilla 7px OptionListingUtility spacing constant. Menu spacing can differ from the measured scroll content on this game build.");
        }

        private static bool ContainsLabel(
            List<ListableOption> options,
            string expectedLabel)
        {
            string expected = NormalizeLabel(expectedLabel);
            string resolvedExpected = ResolveTargetLabel(expected);
            if (options == null || (expected == null && resolvedExpected == null))
                return false;

            foreach (ListableOption option in options)
            {
                string actual = option == null ? null : NormalizeLabel(option.label);
                if (actual == null)
                    continue;

                if (string.Equals(actual, expected, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(actual, resolvedExpected, StringComparison.OrdinalIgnoreCase))
                    return true;
            }

            return false;
        }

        /// <summary>
        /// Adds the visible Framework registrations to an option list while preserving
        /// the registration order for buttons sharing the same target label.
        /// This method is also the integration point for third-party custom renderers.
        /// </summary>
        internal static int InsertRegisteredButtons(List<ListableOption> options)
        {
            if (options == null)
                return 0;

            List<MainMenuButtonRegistry.MainMenuButtonRegistration> registrations =
                MainMenuButtonRegistry.GetVisibleButtons();

            // Always rebuild from the original non-Framework options. Main-menu option
            // lists can be retained and reused by other mods over multiple GUI frames.
            var originalOptions = new List<ListableOption>(options.Count);
            foreach (ListableOption option in options)
            {
                if (!(option is RegisteredMainMenuListableOption))
                    originalOptions.Add(option);
            }

            if (registrations.Count == 0)
            {
                options.Clear();
                options.AddRange(originalOptions);
                return 0;
            }

            var registrationsBeforeTargets =
                new Dictionary<string, List<MainMenuButtonRegistry.MainMenuButtonRegistration>>(
                    StringComparer.OrdinalIgnoreCase);
            var registrationsAfterTargets =
                new Dictionary<string, List<MainMenuButtonRegistry.MainMenuButtonRegistration>>(
                    StringComparer.OrdinalIgnoreCase);
            var appendRegistrations =
                new List<MainMenuButtonRegistry.MainMenuButtonRegistration>();

            foreach (MainMenuButtonRegistry.MainMenuButtonRegistration registration in registrations)
            {
                // Resolve translation keys against the language active now. Registrations
                // may be created before menu translations are ready or before a language
                // change; caching the translated label at registration time is unsafe.
                string target = ResolveTargetLabel(registration.TargetButtonLabel);
                if (target == null)
                {
                    appendRegistrations.Add(registration);
                    continue;
                }

                Dictionary<string, List<MainMenuButtonRegistry.MainMenuButtonRegistration>> targetMap =
                    registration.InsertAfterTarget ? registrationsAfterTargets : registrationsBeforeTargets;
                List<MainMenuButtonRegistry.MainMenuButtonRegistration> targetRegistrations;
                if (!targetMap.TryGetValue(target, out targetRegistrations))
                {
                    targetRegistrations =
                        new List<MainMenuButtonRegistry.MainMenuButtonRegistration>();
                    targetMap.Add(target, targetRegistrations);
                }

                targetRegistrations.Add(registration);
            }

            var result = new List<ListableOption>(
                originalOptions.Count + registrations.Count);
            var matchedBeforeTargets = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var matchedAfterTargets = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (ListableOption option in originalOptions)
            {
                string label = option == null ? null : NormalizeLabel(option.label);
                List<MainMenuButtonRegistry.MainMenuButtonRegistration> matchingRegistrations;
                if (label != null
                    && registrationsBeforeTargets.TryGetValue(label, out matchingRegistrations)
                    && matchedBeforeTargets.Add(label))
                {
                    foreach (MainMenuButtonRegistry.MainMenuButtonRegistration registration
                        in matchingRegistrations)
                    {
                        result.Add(new RegisteredMainMenuListableOption(registration.Button));
                    }
                }

                result.Add(option);

                if (label != null
                    && registrationsAfterTargets.TryGetValue(label, out matchingRegistrations)
                    && matchedAfterTargets.Add(label))
                {
                    foreach (MainMenuButtonRegistry.MainMenuButtonRegistration registration
                        in matchingRegistrations)
                    {
                        result.Add(new RegisteredMainMenuListableOption(registration.Button));
                    }
                }
            }

            // Missing target labels do not make a registered action disappear. Append
            // those buttons in their declared order and emit one diagnostic per button.
            foreach (MainMenuButtonRegistry.MainMenuButtonRegistration registration in registrations)
            {
                string target = ResolveTargetLabel(registration.TargetButtonLabel);
                if (target == null)
                    continue;

                bool targetFound = registration.InsertAfterTarget
                    ? matchedAfterTargets.Contains(target)
                    : matchedBeforeTargets.Contains(target);
                if (targetFound)
                    continue;

                result.Add(new RegisteredMainMenuListableOption(registration.Button));
                WarnMissingTarget(registration);
            }

            foreach (MainMenuButtonRegistry.MainMenuButtonRegistration registration in appendRegistrations)
                result.Add(new RegisteredMainMenuListableOption(registration.Button));

            options.Clear();
            options.AddRange(result);
            return registrations.Count;
        }

        private static void WarnMissingTarget(
            MainMenuButtonRegistry.MainMenuButtonRegistration registration)
        {
            lock (MissingTargetWarnings)
            {
                if (!MissingTargetWarnings.Add(registration.Button.Id))
                    return;
            }

            string originalTarget = NormalizeLabel(registration.TargetButtonLabel);
            string resolvedTarget = ResolveTargetLabel(originalTarget);
            string targetDescription = string.Equals(
                originalTarget, resolvedTarget, StringComparison.Ordinal)
                    ? "'" + originalTarget + "'"
                    : "'" + originalTarget + "' (resolved in the active language to '"
                        + resolvedTarget + "')";

            Log.Warning(
                "[Lilly Framework] Main-menu target " +
                targetDescription +
                " was not found for button '" +
                registration.Button.Id +
                "'. The button was appended to the primary list.");
        }

        private static bool IsPrimaryMainMenuList(
            List<ListableOption> options,
            List<MainMenuButtonRegistry.MainMenuButtonRegistration> registrations)
        {
            // NewColony is the normal vanilla marker. A currently registered target
            // is a second marker for game builds or other mods that alter the list.
            if (ContainsLabel(options, "NewColony".Translate().ToString()))
                return true;

            if (ContainsLabel(options, "Mods".Translate().ToString()))
                return true;

            foreach (MainMenuButtonRegistry.MainMenuButtonRegistration registration in registrations)
            {
                if (ContainsLabel(options, registration.TargetButtonLabel))
                    return true;
            }

            return false;
        }

        private static void UpdateWebLinksColumn()
        {
            // The vanilla drawer initializes webRect immediately before the option
            // listing. Move it with the Framework-owned button column so widening the
            // button area cannot leave the link column overlapping it.
            FieldInfo webRectField = AccessTools.Field(
                typeof(MainMenuDrawer),
                "webRect");
            if (webRectField == null || webRectField.FieldType != typeof(Rect))
                return;

            try
            {
                Rect webRect = (Rect)webRectField.GetValue(null);
                float targetX = MainMenuButtonRegistry.ColumnWidth + 17f;
                if (Mathf.Abs(webRect.x - targetX) < 0.1f)
                    return;

                webRect.x = targetX;
                webRectField.SetValue(null, webRect);
            }
            catch (Exception exception)
            {
                Log.Warning(
                    "[Lilly Framework] Could not align the main-menu web-links column: " +
                    exception.Message);
            }
        }

        private static bool IsInGameMenuList(List<ListableOption> options)
        {
            if (!ContainsLabel(options, "Options".Translate().ToString()))
                return false;

            string[] markers =
            {
                "Save", "LoadGame", "ReviewScenario", "SaveAndQuitToMainMenu",
                "SaveAndQuitToOS", "QuitToMainMenu", "QuitToOS"
            };

            foreach (string marker in markers)
            {
                if (ContainsLabel(options, marker.Translate().ToString()))
                    return true;
            }

            return false;
        }

        [HarmonyPriority(Priority.First)]
        private static void Prefix(ref Rect rect, List<ListableOption> optList)
        {
            if (optList == null)
                return;

            if (Current.ProgramState == ProgramState.Entry)
            {
                List<MainMenuButtonRegistry.MainMenuButtonRegistration> registrations =
                    MainMenuButtonRegistry.GetVisibleButtons();
                if (!IsPrimaryMainMenuList(optList, registrations))
                    return;

                // Keep the primary title list inside a scroll view even when no
                // Framework actions are registered. This prevents the vanilla
                // options from running past the screen on compact displays.
                InsertRegisteredButtons(optList);
                UpdateWebLinksColumn();

                Rect viewport = rect;
                viewport.width = MainMenuButtonRegistry.ColumnWidth;

                float viewWidth = Mathf.Max(0f, viewport.width - ScrollbarWidth);
                float contentHeight = 1f;
                foreach (ListableOption option in optList)
                {
                    if (option == null)
                        continue;

                    if (option is RegisteredMainMenuListableOption registeredOption)
                    {
                        // Use the same measured height as the registered option's DrawOption.
                        contentHeight += registeredOption.GetDrawHeight(viewWidth);
                    }
                    else
                    {
                        float labelHeight = Text.CalcHeight(option.label ?? string.Empty, viewWidth);
                        float naturalHeight = Mathf.Max(option.minHeight, labelHeight);
                        contentHeight += naturalHeight * MainMenuButtonRegistry.VanillaButtonHeightScale;
                    }

                    contentHeight += MainMenuButtonRegistry.OptionSpacing;
                }

                float availableTitleViewportHeight = AvailableViewportHeight(viewport.y);
                float desiredViewportHeight = Mathf.Max(viewport.height, contentHeight);
                viewport.height = Mathf.Min(desiredViewportHeight, availableTitleViewportHeight);
                contentHeight = Mathf.Max(viewport.height, contentHeight);
                var viewRect = new Rect(0f, 0f, viewWidth, contentHeight);

                Widgets.BeginScrollView(viewport, ref MainMenuButtonPatchState.ScrollPosition, viewRect);
                rect = new Rect(0f, 0f, viewRect.width, viewRect.height);
                MainMenuButtonPatchState.DrawingPrimaryList = true;
                return;
            }

            if (Current.ProgramState != ProgramState.Playing
                || !MainMenuButtonPatchState.DrawingMainMenu
                || !IsInGameMenuList(optList))
                return;

            // The vanilla in-game menu also receives a bounded viewport even when
            // no consumer mod currently contributes an extra action.
            InGameMenuButtonRegistry.InsertRegisteredButtons(optList);

            float columnWidth = MainMenuButtonPatchState.HasVisibleInGameMenuButtons
                ? MainMenuButtonPatchState.InGameMenuColumnWidth
                : Mathf.Max(170f, rect.width);
            float viewWidthInGame = Mathf.Max(0f, columnWidth - ScrollbarWidth);
            float contentHeightInGame = 1f;
            foreach (ListableOption option in optList)
            {
                if (option == null)
                    continue;

                RegisteredInGameMenuListableOption registeredOption =
                    option as RegisteredInGameMenuListableOption;
                if (registeredOption != null)
                {
                    contentHeightInGame += registeredOption.GetDrawHeight(viewWidthInGame);
                }
                else
                {
                    contentHeightInGame += InGameMenuButtonRegistry.GetRegisteredButtonHeight();
                }

                contentHeightInGame += InGameMenuButtonRegistry.OptionSpacing;
            }

            contentHeightInGame = Mathf.Max(1f, contentHeightInGame);
            // The local rect is clipped by MainMenuDrawer's outer GUI group. Limit
            // the scroll viewport by both that group's remaining height and the
            // actual screen space below the group's screen-space origin.
            float availableInGameViewportHeight = AvailableViewportHeight(rect.y);
            float viewportHeight = Mathf.Min(
                contentHeightInGame,
                Mathf.Min(
                    InGameMenuButtonRegistry.MaximumVisibleHeight,
                    availableInGameViewportHeight));

            Rect inGameViewport = new Rect(rect.x, rect.y, columnWidth, viewportHeight);
            var inGameViewRect = new Rect(0f, 0f, viewWidthInGame, contentHeightInGame);
            Widgets.BeginScrollView(
                inGameViewport,
                ref MainMenuButtonPatchState.InGameScrollPosition,
                inGameViewRect);
            rect = new Rect(0f, 0f, inGameViewRect.width, inGameViewRect.height);
            MainMenuButtonPatchState.DrawingPrimaryList = true;
            MainMenuButtonPatchState.DrawingInGameMenuPrimaryList = true;
        }

        /// <summary>
        /// Allows another mod that replaces OptionListingUtility with its own renderer
        /// to insert Framework registrations into the same option list before drawing.
        /// </summary>
        internal static int PrepareCustomOptionList(List<ListableOption> options)
        {
            return InsertRegisteredButtons(options);
        }

        private static Exception Finalizer(Exception __exception)
        {
            if (MainMenuButtonPatchState.DrawingPrimaryList)
            {
                MainMenuButtonPatchState.DrawingPrimaryList = false;
                MainMenuButtonPatchState.DrawingInGameMenuPrimaryList = false;
                Widgets.EndScrollView();
            }

            return __exception;
        }
    }

    [HarmonyPatch(typeof(ListableOption), nameof(ListableOption.DrawOption))]
    internal static class MainMenuVanillaOptionSpacingPatch
    {
        /// <summary>
        /// Computes the height before vanilla constructs the button Rect. For the
        /// in-game menu, use exactly the registered-button height so the Rect and
        /// DrawOption return value are produced from one identical value.
        /// </summary>
        internal static float GetMenuOptionHeight(float minimumHeight, float textHeight)
        {
            float naturalHeight = Mathf.Max(minimumHeight, textHeight);
            if (!MainMenuButtonPatchState.DrawingPrimaryList)
                return naturalHeight;

            if (MainMenuButtonPatchState.DrawingInGameMenuPrimaryList)
                return InGameMenuButtonRegistry.GetRegisteredButtonHeight();

            return naturalHeight * MainMenuButtonRegistry.VanillaButtonHeightScale;
        }

        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            var code = new List<CodeInstruction>(instructions);
            MethodInfo vanillaMax = AccessTools.Method(
                typeof(Mathf),
                nameof(Mathf.Max),
                new[] { typeof(float), typeof(float) });
            MethodInfo sharedHeight = AccessTools.Method(
                typeof(MainMenuVanillaOptionSpacingPatch),
                nameof(GetMenuOptionHeight));

            int matchCount = 0;
            int matchIndex = -1;
            for (int i = 0; i < code.Count; i++)
            {
                CodeInstruction instruction = code[i];
                if (instruction.opcode == OpCodes.Call
                    && Equals(instruction.operand, vanillaMax))
                {
                    matchCount++;
                    matchIndex = i;
                }
            }

            if (matchCount != 1)
            {
                Log.Error("[Lilly Framework] Could not safely replace the single ListableOption.DrawOption height calculation. Expected one Mathf.Max(float, float) call, found "
                    + matchCount + ". Vanilla menu button heights were left unchanged.");
                return code;
            }

            var replacement = new CodeInstruction(OpCodes.Call, sharedHeight);
            replacement.labels.AddRange(code[matchIndex].labels);
            replacement.blocks.AddRange(code[matchIndex].blocks);
            code[matchIndex] = replacement;
            return code;
        }
    }


    internal sealed class RegisteredInGameMenuListableOption : ListableOption
    {
        private readonly InGameMenuButton button;
        internal string ButtonLabel => button.DisplayLabel;

        internal RegisteredInGameMenuListableOption(InGameMenuButton button)
            : base(button.DisplayLabel, () => InGameMenuButtonRegistry.Invoke(button), null)
        {
            this.button = button;
        }

        internal float GetDrawHeight(float width)
        {
            return InGameMenuButtonRegistry.GetRegisteredButtonHeight();
        }

        public override float DrawOption(Vector2 pos, float width)
        {
            float height = GetDrawHeight(width);
            var rect = new Rect(pos.x, pos.y, width, height);
            bool enabled = InGameMenuButtonRegistry.IsButtonEnabled(button);

            MainMenuButtonPatchState.DrawingRegisteredButton = true;
            try
            {
                if (Widgets.ButtonText(rect, button.DisplayLabel, true, true, enabled) && enabled)
                    InGameMenuButtonRegistry.Invoke(button);
            }
            finally
            {
                MainMenuButtonPatchState.DrawingRegisteredButton = false;
            }

            if (!string.IsNullOrWhiteSpace(button.DisplayTooltip))
                TooltipHandler.TipRegion(rect, button.DisplayTooltip);

            return height;
        }
    }

    internal sealed class RegisteredMainMenuListableOption : ListableOption
    {
        private readonly MainMenuButton button;

        internal RegisteredMainMenuListableOption(MainMenuButton button)
            : base(button.DisplayLabel, () => MainMenuButtonRegistry.Invoke(button), null)
        {
            this.button = button;
        }

        internal float GetDrawHeight(float width)
        {
            // Vanilla ListableOption uses max(minHeight, CalcHeight(label, width)),
            // then the shared title-menu height postfix applies the configured scale.
            float labelHeight = Text.CalcHeight(button.DisplayLabel ?? string.Empty, width);
            float naturalHeight = Mathf.Max(
                MainMenuButtonRegistry.RegisteredButtonHeight,
                labelHeight);
            return naturalHeight * MainMenuButtonRegistry.VanillaButtonHeightScale;
        }

        public override float DrawOption(Vector2 pos, float width)
        {
            float height = GetDrawHeight(width);
            var rect = new Rect(pos.x, pos.y, width, height);

            bool enabled = MainMenuButtonRegistry.IsButtonEnabled(button);
            MainMenuButtonPatchState.DrawingRegisteredButton = true;
            try
            {
                if (Widgets.ButtonText(rect, button.DisplayLabel, true, true, enabled) && enabled)
                    MainMenuButtonRegistry.Invoke(button);
            }
            finally
            {
                MainMenuButtonPatchState.DrawingRegisteredButton = false;
            }

            if (!string.IsNullOrWhiteSpace(button.DisplayTooltip))
                TooltipHandler.TipRegion(rect, button.DisplayTooltip);

            return height;
        }
    }
}
