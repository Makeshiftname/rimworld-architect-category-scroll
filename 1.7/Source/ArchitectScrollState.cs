using System.Runtime.CompilerServices;
using RimWorld;

namespace ArchitectCategoryScroll
{
    internal sealed class ScrollState
    {
        public float RowPosition;
        public bool PendingRevealSelected = true;
        public int PendingRevealRow = -1;
        public bool SearchDirty;
        public string SeenSearchText = string.Empty;
        public bool SeenSearchActive;
    }

    internal static class ScrollStateTable
    {
        private static readonly ConditionalWeakTable<MainTabWindow_Architect, ScrollState> States =
            new ConditionalWeakTable<MainTabWindow_Architect, ScrollState>();

        public static ScrollState Get(MainTabWindow_Architect window)
        {
            return States.GetValue(window, _ => new ScrollState());
        }
    }
}
