using System;
using ArchitectCategoryScroll;

internal static class Program
{
    private static int failures;

    private static void Check(bool condition, string name)
    {
        if (condition)
        {
            return;
        }

        failures++;
        Console.WriteLine("FAIL: " + name);
    }

    private static void Near(float actual, float expected, string name)
    {
        Check(Math.Abs(actual - expected) < 0.001f, name + " (expected " + expected + ", got " + actual + ")");
    }

    private static void CheckPlan(
        int panels,
        int screenHeight,
        int rows,
        int capacity,
        int visible,
        bool overflow,
        float winHeight,
        float infoTop,
        int maxFirst)
    {
        ArchitectScrollPlan plan = ArchitectScrollLayout.Create(panels, screenHeight);
        string tag = "plan(" + panels + "," + screenHeight + ")";
        Check(plan.TotalRows == rows, tag + " rows");
        Check(plan.Capacity == capacity, tag + " capacity");
        Check(plan.VisibleRows == visible, tag + " visible");
        Check(plan.HasOverflow == overflow, tag + " overflow");
        Near(plan.WinHeight, winHeight, tag + " winHeight");
        Near(ArchitectScrollLayout.InfoTop(plan, screenHeight), infoTop, tag + " infoTop");
        Check(plan.MaxFirstRow == maxFirst, tag + " maxFirstRow");
    }

    private static int Main()
    {
        CheckPlan(46, 1080, 23, 23, 23, false, 764f, 11f, 0);
        CheckPlan(48, 1080, 24, 23, 23, true, 764f, 11f, 1);
        CheckPlan(80, 1080, 40, 23, 23, true, 764f, 11f, 17);
        CheckPlan(40, 720, 20, 11, 11, true, 380f, 35f, 9);
        CheckPlan(44, 1080, 22, 23, 22, false, 732f, 43f, 0);
        CheckPlan(48, 373, 24, 1, 1, true, 60f, 8f, 23);
        CheckPlan(0, 1080, 0, 23, 0, false, 28f, 747f, 0);

        ArchitectScrollPlan tiny = ArchitectScrollLayout.Create(48, 200);
        Check(tiny.Capacity == 1, "tiny screen still keeps one row");
        Check(tiny.VisibleRows == 1, "tiny screen visible rows");

        Near(ArchitectScrollLayout.ClampWinHeight(796f, 1080), 764f, "clamp 796 at 1080");
        Near(ArchitectScrollLayout.ClampWinHeight(764f, 1080), 764f, "clamp exact 764");
        Near(ArchitectScrollLayout.ClampWinHeight(732f, 1080), 732f, "keep 732");
        Near(ArchitectScrollLayout.ClampWinHeight(380f, 720), 380f, "keep 380 at 720");
        Near(ArchitectScrollLayout.ClampWinHeight(412f, 720), 380f, "clamp 412 at 720");

        ArchitectScrollPlan tall = ArchitectScrollLayout.Create(80, 1080);
        Near(ArchitectScrollLayout.ClampRowPosition(-5f, tall), 0f, "clamp negative scroll");
        Near(ArchitectScrollLayout.ClampRowPosition(50f, tall), 17f, "clamp scroll high");
        Near(ArchitectScrollLayout.ClampRowPosition(float.NaN, tall), 0f, "clamp NaN scroll");
        Check(ArchitectScrollLayout.FirstRowFor(16.4f, tall) == 16, "first row rounds down");
        Check(ArchitectScrollLayout.FirstRowFor(16.6f, tall) == 17, "first row rounds up");
        Check(ArchitectScrollLayout.FirstRowFor(20f, tall) == 17, "first row clamps high");

        Near(ArchitectScrollLayout.EnsureRowVisible(0f, 22, tall), 0f, "row 22 already visible");
        Near(ArchitectScrollLayout.EnsureRowVisible(0f, 23, tall), 1f, "row 23 just below viewport");
        Near(ArchitectScrollLayout.EnsureRowVisible(17f, 5, tall), 5f, "row 5 above viewport");
        Near(ArchitectScrollLayout.EnsureRowVisible(17f, 22, tall), 17f, "row 22 inside lower viewport");
        Near(ArchitectScrollLayout.EnsureRowVisible(10f, 35, tall), 13f, "row 35 far below viewport");
        Near(ArchitectScrollLayout.EnsureRowVisible(10f, -1, tall), 10f, "invalid row keeps position");

        PanelSlice even = ArchitectScrollLayout.SliceFor(48, 1, tall);
        Check(even.StartIndex == 2 && even.Count == 46, "even slice at row 1");
        PanelSlice odd = ArchitectScrollLayout.SliceFor(47, 1, tall);
        Check(odd.StartIndex == 2 && odd.Count == 45, "odd slice at row 1");
        PanelSlice single = ArchitectScrollLayout.SliceFor(1, 0, tall);
        Check(single.StartIndex == 0 && single.Count == 1, "single panel slice");
        PanelSlice none = ArchitectScrollLayout.SliceFor(0, 0, tall);
        Check(none.StartIndex == 0 && none.Count == 0, "empty slice");

        Near(ArchitectScrollLayout.ScrollbarX(200f), 184f, "scrollbar x");
        Near(ArchitectScrollLayout.ContentWidth(200f), 184f, "content width");
        Near(ArchitectScrollLayout.ViewportHeight(tall), 736f, "viewport height");

        if (failures > 0)
        {
            Console.WriteLine(failures + " layout test(s) failed.");
            return 1;
        }

        Console.WriteLine("All layout tests passed.");
        return 0;
    }
}
