using System;
using HarmonyLib;
using Verse;

namespace ArchitectCategoryScroll
{
    [StaticConstructorOnStartup]
    public static class ArchitectCategoryScrollMod
    {
        static ArchitectCategoryScrollMod()
        {
            if (!ArchitectPatchCache.EnsureInitialized(out string error))
            {
                Log.Error("[ArchitectCategoryScroll] RimWorld 1.7 patch targets changed; mod disabled. " + error);
                return;
            }

            try
            {
                var harmony = new Harmony("Makeshiftname.ArchitectCategoryScroll");
                // Harmony 3 on .NET 10: always pass the assembly explicitly.
                harmony.PatchAll(typeof(ArchitectCategoryScrollMod).Assembly);
                Log.Message("[ArchitectCategoryScroll] patches applied.");
            }
            catch (Exception exception)
            {
                Log.Error("[ArchitectCategoryScroll] Failed to apply patches; the vanilla Architect window remains unchanged. " + exception);
            }
        }
    }
}
