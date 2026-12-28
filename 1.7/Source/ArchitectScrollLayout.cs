using System;

namespace ArchitectCategoryScroll
{
    public readonly struct ArchitectScrollPlan
    {
        public readonly int PanelCount;
        public readonly int TotalRows;
        public readonly int Capacity;
        public readonly int VisibleRows;
        public readonly bool HasOverflow;
        public readonly float WinHeight;
        public readonly int MaxFirstRow;

        public ArchitectScrollPlan(
            int panelCount,
            int totalRows,
            int capacity,
            int visibleRows,
            bool hasOverflow,
            float winHeight,
            int maxFirstRow)
        {
            PanelCount = panelCount;
            TotalRows = totalRows;
            Capacity = capacity;
            VisibleRows = visibleRows;
            HasOverflow = hasOverflow;
            WinHeight = winHeight;
            MaxFirstRow = maxFirstRow;
        }
    }

    public readonly struct PanelSlice
    {
        public readonly int StartIndex;
        public readonly int Count;

        public PanelSlice(int startIndex, int count)
        {
            StartIndex = startIndex;
            Count = count;
        }
    }

    /// <summary>
    /// Pure layout math for the 1.7 Architect category window. Keep this file free of
    /// UnityEngine/Verse so the layout tests can compile it without the game assembly.
    /// </summary>
    public static class ArchitectScrollLayout
    {
        public const int ColumnCount = 2;
        public const float RowHeight = 32f;
        public const float SearchHeight = 28f;
        public const float InfoHeight = 270f;
        public const float BottomBarHeight = 35f;
        public const float ScrollbarWidth = 16f;
        public const float TopMargin = 8f;
        public const float ScrollRowsPerNotch = 2f;

        public static int CapacityForScreen(int screenHeight)
        {
            float rowSpace = screenHeight
                - BottomBarHeight
                - InfoHeight
                - TopMargin
                - SearchHeight;
            int capacity = (int)Math.Floor(rowSpace / RowHeight);
            return Math.Max(1, capacity);
        }

        public static ArchitectScrollPlan Create(int panelCount, int screenHeight)
        {
            if (panelCount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(panelCount));
            }

            int totalRows = (panelCount + ColumnCount - 1) / ColumnCount;
            int capacity = CapacityForScreen(screenHeight);
            int visibleRows = Math.Min(totalRows, capacity);
            bool hasOverflow = totalRows > capacity;
            float winHeight = visibleRows * RowHeight + SearchHeight;
            int maxFirstRow = Math.Max(0, totalRows - visibleRows);
            return new ArchitectScrollPlan(
                panelCount,
                totalRows,
                capacity,
                visibleRows,
                hasOverflow,
                winHeight,
                maxFirstRow);
        }

        public static float ClampWinHeight(float requestedWinHeight, int screenHeight)
        {
            float maximum = CapacityForScreen(screenHeight) * RowHeight + SearchHeight;
            return requestedWinHeight > maximum ? maximum : requestedWinHeight;
        }

        public static float InfoTop(ArchitectScrollPlan plan, int screenHeight)
        {
            return screenHeight - BottomBarHeight - plan.WinHeight - InfoHeight;
        }

        public static float ViewportHeight(ArchitectScrollPlan plan)
        {
            return plan.VisibleRows * RowHeight;
        }

        public static float ClampRowPosition(float rowPosition, ArchitectScrollPlan plan)
        {
            if (float.IsNaN(rowPosition) || float.IsInfinity(rowPosition))
            {
                return 0f;
            }

            if (rowPosition <= 0f || plan.MaxFirstRow <= 0)
            {
                return 0f;
            }

            if (rowPosition >= plan.MaxFirstRow)
            {
                return plan.MaxFirstRow;
            }

            return rowPosition;
        }

        public static int FirstRowFor(float rowPosition, ArchitectScrollPlan plan)
        {
            float clamped = ClampRowPosition(rowPosition, plan);
            int rounded = (int)Math.Floor(clamped + 0.5f);
            return Math.Min(plan.MaxFirstRow, Math.Max(0, rounded));
        }

        public static float EnsureRowVisible(float rowPosition, int targetRow, ArchitectScrollPlan plan)
        {
            float clamped = ClampRowPosition(rowPosition, plan);
            if (targetRow < 0 || targetRow >= plan.TotalRows || plan.VisibleRows <= 0)
            {
                return clamped;
            }

            int firstRow = FirstRowFor(clamped, plan);
            if (targetRow < firstRow)
            {
                return ClampRowPosition(targetRow, plan);
            }

            int lastVisibleRow = firstRow + plan.VisibleRows - 1;
            if (targetRow > lastVisibleRow)
            {
                return ClampRowPosition(targetRow - plan.VisibleRows + 1, plan);
            }

            return clamped;
        }

        public static PanelSlice SliceFor(int panelCount, int firstRow, ArchitectScrollPlan plan)
        {
            if (panelCount <= 0 || plan.VisibleRows <= 0)
            {
                return new PanelSlice(0, 0);
            }

            int row = Math.Max(0, Math.Min(firstRow, plan.MaxFirstRow));
            int start = row * ColumnCount;
            int end = Math.Min(panelCount, start + plan.VisibleRows * ColumnCount);
            return new PanelSlice(start, Math.Max(0, end - start));
        }

        public static float ScrollbarX(float windowWidth)
        {
            return windowWidth - ScrollbarWidth;
        }

        public static float ContentWidth(float windowWidth)
        {
            return Math.Max(0f, windowWidth - ScrollbarWidth);
        }
    }
}
