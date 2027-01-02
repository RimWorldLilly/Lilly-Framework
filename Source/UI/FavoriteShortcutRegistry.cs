using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;

namespace Lilly.Framework.UI
{
    /// <summary>
    /// Describes an action button contributed to the favorites panel.
    /// The panel is drawn in the empty area to the left of the in-game menu
    /// option list (inside the expanded MainTabWindow_Menu) whenever at least
    /// one visible registered shortcut exists.
    /// Register entries through <see cref="FavoriteShortcutRegistry"/>.
    /// </summary>
    public sealed class FavoriteShortcut
    {
        public string Id { get; }
        public string Label { get; }
        /// <summary>Resolves a translation key using the language active when the entry is drawn.</summary>
        public string DisplayLabel => Label.Translate().ToString();
        public Action Action { get; }
        public string Tooltip { get; }
        /// <summary>Resolves a tooltip translation key using the language active when the entry is drawn.</summary>
        public string DisplayTooltip => string.IsNullOrWhiteSpace(Tooltip) ? Tooltip : Tooltip.Translate().ToString();
        public int Order { get; }
        public Func<bool> IsVisible { get; }
        public Func<bool> IsEnabled { get; }

        public FavoriteShortcut(
            string id,
            string label,
            Action action,
            string tooltip = null,
            int order = 0,
            Func<bool> isVisible = null,
            Func<bool> isEnabled = null)
        {
            if (string.IsNullOrWhiteSpace(id))
                throw new ArgumentException("A non-empty favorite shortcut ID is required.", nameof(id));
            if (string.IsNullOrWhiteSpace(label))
                throw new ArgumentException("A non-empty favorite shortcut label is required.", nameof(label));
            if (action == null)
                throw new ArgumentNullException(nameof(action));

            Id = id;
            Label = label;
            Action = action;
            Tooltip = tooltip;
            Order = order;
            IsVisible = isVisible;
            IsEnabled = isEnabled;
        }
    }

    /// <summary>
    /// Registers favorite shortcut buttons shown in a dedicated panel to the
    /// left of the in-game menu option list. The panel occupies the otherwise
    /// empty space inside the expanded <c>MainTabWindow_Menu</c> and appears
    /// while at least one registered shortcut is visible, including when none
    /// has been selected as a favorite yet so the user can enter manage mode.
    /// A shortcut becomes a "favorite" either by setting <see cref="IsFavoriteByDefault"/>
    /// on registration or by the user toggling its checkbox in the panel;
    /// the user's choice is persisted in the Framework mod settings.
    /// Registration is process-wide and should normally happen during mod
    /// initialization, exactly like <see cref="InGameMenuButtonRegistry"/>.
    /// </summary>
    public static class FavoriteShortcutRegistry
    {
        internal sealed class Registration
        {
            internal FavoriteShortcut Shortcut;
            internal long Sequence;
        }

        private static readonly object Sync = new object();
        private static readonly List<Registration> Registrations = new List<Registration>();
        private static readonly HashSet<string> CallbackWarnings =
            new HashSet<string>(StringComparer.Ordinal);
        private static long nextSequence;

        private static float panelWidth = 260f;
        private static bool showPanelHeader = true;
        private static bool showManageMode = true;

        /// <summary>
        /// Width in pixels of the favorites panel. Defaults to 260. The panel
        /// expands left from the in-game menu option column while preserving
        /// the menu window's right edge, and is clamped to the screen.
        /// </summary>
        public static float PanelWidth
        {
            get => panelWidth;
            set => panelWidth = IsFinite(value) ? Mathf.Clamp(value, 150f, 420f) : 260f;
        }

        /// <summary>Shows the "Favorites" header row at the top of the panel. Defaults to true.</summary>
        public static bool ShowPanelHeader
        {
            get => showPanelHeader;
            set => showPanelHeader = value;
        }

        /// <summary>
        /// Enables the manage mode (gear button) that reveals checkboxes for
        /// toggling which shortcuts are favorites. Defaults to true.
        /// </summary>
        public static bool ShowManageMode
        {
            get => showManageMode;
            set => showManageMode = value;
        }

        /// <summary>
        /// Registers a favorite shortcut. Entries registered with
        /// <paramref name="isFavoriteByDefault"/> = true are shown in the panel
        /// until the user unchecks them; entries registered with false are
        /// hidden from the panel until the user checks them in manage mode.
        /// Repeated registration of the same ID replaces the existing entry
        /// and keeps its registration sequence (hence its tie-break position).
        /// </summary>
        public static void Register(FavoriteShortcut shortcut, bool isFavoriteByDefault = true)
        {
            if (shortcut == null)
                throw new ArgumentNullException(nameof(shortcut));

            lock (Sync)
            {
                Registration existing = Registrations.FirstOrDefault(registration =>
                    string.Equals(registration.Shortcut.Id, shortcut.Id, StringComparison.Ordinal));
                if (existing != null)
                {
                    existing.Shortcut = shortcut;
                }
                else
                {
                    Registrations.Add(new Registration
                    {
                        Shortcut = shortcut,
                        Sequence = nextSequence++
                    });
                }
            }

            // A consumer may update its default during same-ID re-registration.
            // Explicit saved user choices still win in IsFavorite.
            LillyFrameworkFavoriteSettings.NoteDefault(shortcut.Id, isFavoriteByDefault);
        }

        /// <summary>Convenience overload for registering a favorite shortcut.</summary>
        public static void Register(
            string id,
            string label,
            Action action,
            string tooltip = null,
            int order = 0,
            Func<bool> isVisible = null,
            Func<bool> isEnabled = null,
            bool isFavoriteByDefault = true)
        {
            Register(new FavoriteShortcut(id, label, action, tooltip, order, isVisible, isEnabled),
                isFavoriteByDefault);
        }

        /// <summary>Removes the registration with the supplied ID.</summary>
        public static bool Unregister(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
                return false;

            lock (Sync)
            {
                int index = Registrations.FindIndex(registration =>
                    string.Equals(registration.Shortcut.Id, id, StringComparison.Ordinal));
                if (index < 0)
                    return false;

                Registrations.RemoveAt(index);
                return true;
            }
        }

        /// <summary>
        /// True when the user has marked the shortcut with the supplied ID as
        /// a favorite (or it has no stored user choice and its registration
        /// default is favorite).
        /// </summary>
        public static bool IsFavorite(string id)
        {
            return !string.IsNullOrWhiteSpace(id)
                && LillyFrameworkFavoriteSettings.IsFavorite(id);
        }

        /// <summary>
        /// Sets whether the shortcut with the supplied ID appears in the
        /// favorites panel and persists the choice immediately.
        /// </summary>
        public static void SetFavorite(string id, bool isFavorite)
        {
            if (string.IsNullOrWhiteSpace(id))
                return;

            LillyFrameworkFavoriteSettings.SetFavorite(id, isFavorite);
        }

        internal static bool HasVisibleShortcuts()
        {
            return GetAllVisible().Count > 0;
        }

        /// <summary>
        /// Calculates the width reserved for the favorites panel without
        /// pushing the right-anchored in-game menu beyond the screen.
        /// </summary>
        internal static float GetEffectivePanelWidth(float optionColumnWidth)
        {
            if (!HasVisibleShortcuts())
                return 0f;

            const float reservedRightWidth = 198f;
            const float minimumUsablePanelWidth = 80f;
            float availableWidth = Verse.UI.screenWidth
                - reservedRightWidth
                - Mathf.Max(170f, optionColumnWidth);

            if (availableWidth < minimumUsablePanelWidth)
                return 0f;

            return Mathf.Min(PanelWidth, availableWidth);
        }

        internal static List<Registration> GetVisibleFavorites()
        {
            List<Registration> snapshot;
            lock (Sync)
            {
                snapshot = Registrations
                    .OrderBy(registration => registration.Shortcut.Order)
                    .ThenBy(registration => registration.Sequence)
                    .ToList();
            }

            var visible = new List<Registration>(snapshot.Count);
            foreach (Registration registration in snapshot)
            {
                if (!Evaluate(registration.Shortcut.IsVisible, true,
                    registration.Shortcut.Id, "visibility"))
                    continue;

                if (!LillyFrameworkFavoriteSettings.IsFavorite(registration.Shortcut.Id))
                    continue;

                visible.Add(registration);
            }

            return visible;
        }

        internal static List<Registration> GetAllVisible()
        {
            List<Registration> snapshot;
            lock (Sync)
            {
                snapshot = Registrations
                    .OrderBy(registration => registration.Shortcut.Order)
                    .ThenBy(registration => registration.Sequence)
                    .ToList();
            }

            var visible = new List<Registration>(snapshot.Count);
            foreach (Registration registration in snapshot)
            {
                if (Evaluate(registration.Shortcut.IsVisible, true,
                    registration.Shortcut.Id, "visibility"))
                    visible.Add(registration);
            }

            return visible;
        }

        internal static bool IsShortcutEnabled(FavoriteShortcut shortcut)
        {
            return shortcut != null
                && Evaluate(shortcut.IsEnabled, true, shortcut.Id, "enabled state");
        }

        internal static void Invoke(FavoriteShortcut shortcut)
        {
            if (shortcut == null || !IsShortcutEnabled(shortcut))
                return;

            try
            {
                shortcut.Action();
            }
            catch (Exception exception)
            {
                Log.Error("[Lilly Framework] Favorite shortcut '" + shortcut.Id
                    + "' failed: " + exception);
            }
        }

        private static bool Evaluate(
            Func<bool> callback,
            bool fallback,
            string shortcutId,
            string callbackName)
        {
            if (callback == null)
                return fallback;

            try
            {
                return callback();
            }
            catch (Exception exception)
            {
                string warningKey = shortcutId + "\n" + callbackName;
                bool shouldLog;
                lock (CallbackWarnings)
                    shouldLog = CallbackWarnings.Add(warningKey);

                if (shouldLog)
                {
                    Log.Warning("[Lilly Framework] Favorite shortcut '" + shortcutId
                        + "' " + callbackName + " callback failed: " + exception);
                }
                return false;
            }
        }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }
    }

    /// <summary>
    /// Draws the favorites panel inside the in-game menu window, to the left
    /// of the vanilla option column. Called by the MainMenuDrawer patch while
    /// the in-game menu is being drawn.
    /// </summary>
    internal static class FavoriteShortcutPanelDrawer
    {
        private const float RowHeight = 30f;
        private const float RowSpacing = 7f;
        private const float HeaderHeight = 24f;
        private const float ScrollbarWidth = 16f;
        private const float ManageButtonWidth = 56f;
        private const float CheckboxSize = 24f;

        private static bool manageMode;
        private static Vector2 scrollPosition;

        internal static bool IsManageMode => manageMode;

        internal static void Draw(Rect panelRect)
        {
            if (panelRect.width < 60f || panelRect.height < RowHeight)
                return;

            float innerX = panelRect.x + 10f;
            float innerWidth = Mathf.Max(0f, panelRect.width - 20f);
            float cursorY = panelRect.y + 8f;

            List<FavoriteShortcutRegistry.Registration> rows = manageMode
                ? FavoriteShortcutRegistry.GetAllVisible()
                : FavoriteShortcutRegistry.GetVisibleFavorites();

            if (!FavoriteShortcutRegistry.ShowManageMode)
                manageMode = false;

            bool showHeaderRow = FavoriteShortcutRegistry.ShowPanelHeader
                || FavoriteShortcutRegistry.ShowManageMode;
            float headerSpace = showHeaderRow ? HeaderHeight + 4f : 0f;
            float contentHeight = rows.Count == 0 ? RowHeight : 0f;
            foreach (FavoriteShortcutRegistry.Registration registration in rows)
                contentHeight += RowHeight + RowSpacing;

            float usedHeight = Mathf.Min(
                panelRect.height,
                8f + headerSpace + contentHeight + 8f);
            Widgets.DrawMenuSection(new Rect(panelRect.x, panelRect.y, panelRect.width, usedHeight));

            if (showHeaderRow)
            {
                if (FavoriteShortcutRegistry.ShowPanelHeader)
                {
                    Text.Font = GameFont.Small;
                    Text.Anchor = TextAnchor.MiddleLeft;
                    float labelWidth = innerWidth;
                    if (FavoriteShortcutRegistry.ShowManageMode)
                        labelWidth = Mathf.Max(0f, innerWidth - ManageButtonWidth - 6f);
                    var headerRect = new Rect(innerX, cursorY, labelWidth, HeaderHeight);
                    Widgets.Label(headerRect, "LillyFramework_Favorites".Translate());
                    Text.Anchor = TextAnchor.UpperLeft;
                }

                if (FavoriteShortcutRegistry.ShowManageMode)
                {
                    var manageRect = new Rect(
                        panelRect.xMax - 10f - ManageButtonWidth,
                        cursorY,
                        ManageButtonWidth,
                        HeaderHeight);
                    string manageLabel = manageMode
                        ? "LillyFramework_FavoritesDone".Translate()
                        : "LillyFramework_FavoritesManage".Translate();
                    if (Widgets.ButtonText(manageRect, manageLabel))
                    {
                        manageMode = !manageMode;
                        scrollPosition = Vector2.zero;
                    }
                    TooltipHandler.TipRegion(
                        manageRect,
                        "LillyFramework_FavoritesManageHint".Translate());
                }

                cursorY += HeaderHeight + 4f;
            }

            if (rows.Count == 0)
            {
                Text.Font = GameFont.Small;
                Widgets.Label(
                    new Rect(innerX, cursorY, innerWidth, RowHeight),
                    manageMode
                        ? "LillyFramework_FavoritesManageEmpty".Translate()
                        : "LillyFramework_FavoritesEmpty".Translate());
                return;
            }

            float availableBottom = panelRect.y + usedHeight - 8f;
            float availableHeight = Mathf.Max(0f, availableBottom - cursorY);
            contentHeight = Mathf.Max(1f, contentHeight);

            var listRect = new Rect(innerX, cursorY, innerWidth, availableHeight);
            float viewWidth = Mathf.Max(0f, innerWidth - ScrollbarWidth);
            var viewRect = new Rect(0f, 0f, viewWidth, contentHeight);
            Widgets.BeginScrollView(listRect, ref scrollPosition, viewRect);

            float y = 0f;
            foreach (FavoriteShortcutRegistry.Registration registration in rows)
            {
                FavoriteShortcut shortcut = registration.Shortcut;
                bool enabled = FavoriteShortcutRegistry.IsShortcutEnabled(shortcut);
                var rowRect = new Rect(0f, y, viewWidth, RowHeight);

                float buttonX = rowRect.x;
                float buttonWidth = viewWidth;
                if (manageMode)
                {
                    bool isFavorite = LillyFrameworkFavoriteSettings.IsFavorite(shortcut.Id);
                    var checkboxRect = new Rect(
                        rowRect.x,
                        rowRect.y + (RowHeight - CheckboxSize) / 2f,
                        CheckboxSize,
                        CheckboxSize);
                    bool next = isFavorite;
                    Widgets.Checkbox(checkboxRect.position, ref next, CheckboxSize);
                    if (next != isFavorite)
                        LillyFrameworkFavoriteSettings.SetFavorite(shortcut.Id, next);

                    buttonX = rowRect.x + CheckboxSize + 6f;
                    buttonWidth = Mathf.Max(0f, rowRect.width - CheckboxSize - 6f);
                }

                var buttonRect = new Rect(buttonX, rowRect.y, buttonWidth, RowHeight);
                if (Widgets.ButtonText(buttonRect, shortcut.DisplayLabel, true, true, enabled) && enabled)
                {
                    FavoriteShortcutRegistry.Invoke(shortcut);
                    manageMode = false;
                }

                if (!string.IsNullOrWhiteSpace(shortcut.DisplayTooltip))
                    TooltipHandler.TipRegion(buttonRect, shortcut.DisplayTooltip);

                y += RowHeight + RowSpacing;
            }

            Widgets.EndScrollView();
        }

        internal static void ResetManageMode()
        {
            manageMode = false;
        }
    }
}
