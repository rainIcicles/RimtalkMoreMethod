using HarmonyLib;
using System;
using Verse;

namespace RimtalkMoreMethod
{
    [StaticConstructorOnStartup]
    public static class Patcher
    {
        static Patcher()
        {
            try
            {
                var harmony = new Harmony("rimtalk.more.method");
                harmony.PatchAll();
                Log.Message("[RimtalkMoreMethod] Harmony patches applied successfully");
            }
            catch (Exception ex)
            {
                Log.Error($"[RimtalkMoreMethod] Failed to apply patches: {ex}");
            }
        }
    }

}
