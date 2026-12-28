using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace ArchitectCategoryScroll
{
    internal sealed class DrawContext
    {
        public ScrollState State;
        public List<ArchitectCategoryTab> SavedPanels;
        public List<ArchitectCategoryTab> Slice;
        public ArchitectScrollPlan Plan;
        public float WindowWidth;
        public string SearchTextBefore;
        public bool SearchActiveBefore;
    }

    /// <summary>
    /// Resolves and validates every private 1.7 member once at startup. Patch callbacks
    /// only use these cached accessors, never per-event reflection.
    /// </summary>
    internal static class ArchitectPatchCache
    {
        public static bool Ready { get; private set; }
        public static AccessTools.FieldRef<MainTabWindow_Architect, List<ArchitectCategoryTab>> DesPanels;
        public static AccessTools.FieldRef<MainTabWindow_Architect, QuickSearchWidget> QuickSearch;
        public static Action<MainTabWindow_Architect> CacheSearchState;
        public static Action<MainTabWindow> SetInitialSizeAndPosition;
        public static MethodInfo DoWindowContents;
        public static MethodInfo WinHeightGetter;
        public static MethodInfo PreOpen;

        public static bool EnsureInitialized(out string error)
        {
            if (Ready)
            {
                error = null;
                return true;
            }

            try
            {
                FieldInfo desField = AccessTools.Field(typeof(MainTabWindow_Architect), "desPanelsCached");
                FieldInfo quickField = AccessTools.Field(typeof(MainTabWindow_Architect), "quickSearchWidget");
                FieldInfo filterField = AccessTools.Field(typeof(QuickSearchWidget), "filter");
                if (desField == null || !typeof(List<ArchitectCategoryTab>).IsAssignableFrom(desField.FieldType))
                {
                    error = "MainTabWindow_Architect.desPanelsCached not found or has an unexpected type.";
                    return false;
                }

                if (quickField == null || quickField.FieldType != typeof(QuickSearchWidget))
                {
                    error = "MainTabWindow_Architect.quickSearchWidget not found or has an unexpected type.";
                    return false;
                }

                if (filterField == null || filterField.FieldType != typeof(QuickSearchFilter))
                {
                    error = "QuickSearchWidget.filter not found or has an unexpected type.";
                    return false;
                }

                DoWindowContents = AccessTools.Method(
                    typeof(MainTabWindow_Architect),
                    nameof(MainTabWindow_Architect.DoWindowContents),
                    new[] { typeof(Rect) });
                WinHeightGetter = AccessTools.PropertyGetter(
                    typeof(MainTabWindow_Architect),
                    nameof(MainTabWindow_Architect.WinHeight));
                PreOpen = AccessTools.Method(
                    typeof(MainTabWindow_Architect),
                    nameof(MainTabWindow_Architect.PreOpen),
                    Type.EmptyTypes);
                MethodInfo cacheSearchMethod = AccessTools.Method(
                    typeof(MainTabWindow_Architect),
                    "CacheSearchState",
                    Type.EmptyTypes);
                MethodInfo setInitialMethod = AccessTools.Method(
                    typeof(MainTabWindow),
                    "SetInitialSizeAndPosition",
                    Type.EmptyTypes);
                FieldInfo selectedField = AccessTools.Field(typeof(MainTabWindow_Architect), "selectedDesPanel");
                FieldInfo windowRectField = AccessTools.Field(typeof(Window), "windowRect");

                if (DoWindowContents == null || WinHeightGetter == null || PreOpen == null)
                {
                    error = "MainTabWindow_Architect DoWindowContents/get_WinHeight/PreOpen not found.";
                    return false;
                }

                if (cacheSearchMethod == null || setInitialMethod == null)
                {
                    error = "MainTabWindow_Architect.CacheSearchState or Window.SetInitialSizeAndPosition not found.";
                    return false;
                }

                if (selectedField == null || windowRectField == null)
                {
                    error = "selectedDesPanel or windowRect field not found.";
                    return false;
                }

                DesPanels = AccessTools.FieldRefAccess<MainTabWindow_Architect, List<ArchitectCategoryTab>>("desPanelsCached");
                QuickSearch = AccessTools.FieldRefAccess<MainTabWindow_Architect, QuickSearchWidget>("quickSearchWidget");
                CacheSearchState = (Action<MainTabWindow_Architect>)Delegate.CreateDelegate(
                    typeof(Action<MainTabWindow_Architect>),
                    cacheSearchMethod);
                SetInitialSizeAndPosition = (Action<MainTabWindow>)Delegate.CreateDelegate(
                    typeof(Action<MainTabWindow>),
                    setInitialMethod);
                Ready = true;
                error = null;
                return true;
            }
            catch (Exception exception)
            {
                error = exception.GetType().Name + ": " + exception.Message;
                return false;
            }
        }
    }

    [HarmonyPatch]
    internal static class ArchitectWinHeightPatch
    {
        [HarmonyPrepare]
        private static bool Prepare()
        {
            return ArchitectPatchCache.EnsureInitialized(out _);
        }

        [HarmonyTargetMethod]
        private static MethodBase TargetMethod()
        {
            ArchitectPatchCache.EnsureInitialized(out _);
            return ArchitectPatchCache.WinHeightGetter;
        }

        [HarmonyPostfix]
        private static void Postfix(ref float __result)
        {
            if (!ArchitectPatchCache.Ready)
            {
                return;
            }

            __result = ArchitectScrollLayout.ClampWinHeight(__result, UI.screenHeight);
        }
    }

    [HarmonyPatch(typeof(MainTabWindow_Architect), nameof(MainTabWindow_Architect.PreOpen))]
    internal static class ArchitectPreOpenPatch
    {
        [HarmonyPrepare]
        private static bool Prepare()
        {
            return ArchitectPatchCache.EnsureInitialized(out _);
        }

        [HarmonyPostfix]
        private static void Postfix(MainTabWindow_Architect __instance)
        {
            if (!ArchitectPatchCache.Ready)
            {
                return;
            }

            ScrollState state = ScrollStateTable.Get(__instance);
            state.PendingRevealSelected = true;
            state.PendingRevealRow = -1;
            state.SearchDirty = false;

            QuickSearchWidget widget = ArchitectPatchCache.QuickSearch(__instance);
            QuickSearchFilter filter = widget?.filter;
            state.SeenSearchText = filter?.Text ?? string.Empty;
            state.SeenSearchActive = filter != null && filter.Active;
        }
    }

    [HarmonyPatch]
    internal static class ArchitectWindowContentsPatch
    {
        private const float WindowHeightEpsilon = 0.01f;

        [HarmonyPrepare]
        private static bool Prepare()
        {
            return ArchitectPatchCache.EnsureInitialized(out _);
        }

        [HarmonyTargetMethod]
        private static MethodBase TargetMethod()
        {
            ArchitectPatchCache.EnsureInitialized(out _);
            return ArchitectPatchCache.DoWindowContents;
        }

        [HarmonyPrefix]
        [HarmonyPriority(Priority.Last)]
        private static void Prefix(MainTabWindow_Architect __instance, ref Rect inRect, out DrawContext __state)
        {
            __state = null;
            if (!ArchitectPatchCache.Ready)
            {
                return;
            }

            List<ArchitectCategoryTab> panels = ArchitectPatchCache.DesPanels(__instance);
            if (panels == null)
            {
                return;
            }

            ArchitectScrollPlan plan = ArchitectScrollLayout.Create(panels.Count, UI.screenHeight);
            if (!plan.HasOverflow)
            {
                return;
            }

            ScrollState state = ScrollStateTable.Get(__instance);
            QuickSearchWidget quickSearch = ArchitectPatchCache.QuickSearch(__instance);
            QuickSearchFilter filter = quickSearch?.filter;
            string filterText = filter?.Text ?? string.Empty;
            bool filterActive = filter != null && filter.Active;

            // A search edit happens inside the vanilla window while desPanelsCached is
            // sliced, so any changed search state is recalculated here on the real list
            // before choosing which matching row to reveal.
            bool searchChangedOutside = !string.Equals(filterText, state.SeenSearchText, StringComparison.Ordinal)
                || filterActive != state.SeenSearchActive;
            if (state.SearchDirty || searchChangedOutside)
            {
                ArchitectPatchCache.CacheSearchState(__instance);
                state.SearchDirty = false;
                state.SeenSearchText = filterText;
                state.SeenSearchActive = filterActive;
                state.PendingRevealRow = filterActive
                    ? FindRevealRow(panels, __instance.selectedDesPanel)
                    : -1;
            }

            state.RowPosition = ArchitectScrollLayout.ClampRowPosition(state.RowPosition, plan);

            if (state.PendingRevealSelected)
            {
                int selectedRow = RowOf(panels, __instance.selectedDesPanel);
                if (selectedRow >= 0)
                {
                    state.RowPosition = ArchitectScrollLayout.EnsureRowVisible(state.RowPosition, selectedRow, plan);
                }

                state.PendingRevealSelected = false;
            }

            if (state.PendingRevealRow >= 0)
            {
                state.RowPosition = ArchitectScrollLayout.EnsureRowVisible(state.RowPosition, state.PendingRevealRow, plan);
                state.PendingRevealRow = -1;
            }

            // Reposition immediately if the screen or UI scale changed while the tab stayed open.
            if (Mathf.Abs(__instance.windowRect.height - plan.WinHeight) > WindowHeightEpsilon)
            {
                ArchitectPatchCache.SetInitialSizeAndPosition(__instance);
            }

            Event currentEvent = Event.current;
            Rect wheelArea = new Rect(0f, 0f, inRect.width, ArchitectScrollLayout.ViewportHeight(plan));
            if (currentEvent != null
                && currentEvent.type == EventType.ScrollWheel
                && wheelArea.Contains(currentEvent.mousePosition))
            {
                float nextPosition = state.RowPosition
                    + currentEvent.delta.y * ArchitectScrollLayout.ScrollRowsPerNotch;
                state.RowPosition = ArchitectScrollLayout.ClampRowPosition(nextPosition, plan);
                currentEvent.Use();
            }

            int firstRow = ArchitectScrollLayout.FirstRowFor(state.RowPosition, plan);
            PanelSlice bounds = ArchitectScrollLayout.SliceFor(panels.Count, firstRow, plan);
            var slice = new List<ArchitectCategoryTab>(bounds.Count);
            for (int i = 0; i < bounds.Count; i++)
            {
                slice.Add(panels[bounds.StartIndex + i]);
            }

            float windowWidth = inRect.width;
            ArchitectPatchCache.DesPanels(__instance) = slice;
            inRect.width = ArchitectScrollLayout.ContentWidth(windowWidth);

            __state = new DrawContext
            {
                State = state,
                SavedPanels = panels,
                Slice = slice,
                Plan = plan,
                WindowWidth = windowWidth,
                SearchTextBefore = filterText,
                SearchActiveBefore = filterActive,
            };
        }

        [HarmonyPostfix]
        private static void Postfix(MainTabWindow_Architect __instance, DrawContext __state)
        {
            if (__state == null || !ArchitectPatchCache.Ready)
            {
                return;
            }

            // Restore only if our slice is still installed. If another Postfix (for
            // example Tab-sorting) already restored the full list, leave that result alone.
            if (ReferenceEquals(ArchitectPatchCache.DesPanels(__instance), __state.Slice))
            {
                ArchitectPatchCache.DesPanels(__instance) = __state.SavedPanels;
            }

            QuickSearchWidget quickSearch = ArchitectPatchCache.QuickSearch(__instance);
            QuickSearchFilter filter = quickSearch?.filter;
            string filterTextAfter = filter?.Text ?? string.Empty;
            bool filterActiveAfter = filter != null && filter.Active;
            if (!string.Equals(filterTextAfter, __state.SearchTextBefore, StringComparison.Ordinal)
                || filterActiveAfter != __state.SearchActiveBefore)
            {
                __state.State.SearchDirty = true;
            }

            Rect scrollbarRect = new Rect(
                ArchitectScrollLayout.ScrollbarX(__state.WindowWidth),
                0f,
                ArchitectScrollLayout.ScrollbarWidth,
                ArchitectScrollLayout.ViewportHeight(__state.Plan));
            float updated = GUI.VerticalScrollbar(
                scrollbarRect,
                __state.State.RowPosition,
                __state.Plan.VisibleRows,
                0f,
                __state.Plan.TotalRows);
            __state.State.RowPosition = ArchitectScrollLayout.ClampRowPosition(updated, __state.Plan);
        }

        [HarmonyFinalizer]
        private static Exception Finalizer(Exception __exception, MainTabWindow_Architect __instance, DrawContext __state)
        {
            if (__state != null
                && ArchitectPatchCache.Ready
                && ReferenceEquals(ArchitectPatchCache.DesPanels(__instance), __state.Slice))
            {
                ArchitectPatchCache.DesPanels(__instance) = __state.SavedPanels;
            }

            return __exception;
        }

        private static int RowOf(List<ArchitectCategoryTab> panels, ArchitectCategoryTab selected)
        {
            if (selected == null)
            {
                return -1;
            }

            int index = panels.IndexOf(selected);
            return index >= 0 ? index / ArchitectScrollLayout.ColumnCount : -1;
        }

        private static int FindRevealRow(List<ArchitectCategoryTab> panels, ArchitectCategoryTab selected)
        {
            int selectedIndex = selected != null ? panels.IndexOf(selected) : -1;
            if (selectedIndex >= 0 && panels[selectedIndex].AnySearchMatches)
            {
                return selectedIndex / ArchitectScrollLayout.ColumnCount;
            }

            for (int i = 0; i < panels.Count; i++)
            {
                if (panels[i].AnySearchMatches)
                {
                    return i / ArchitectScrollLayout.ColumnCount;
                }
            }

            return -1;
        }
    }
}
