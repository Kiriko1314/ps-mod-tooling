using HarmonyLib;
using UnityEngine;

namespace BetterDoctor;

/// <summary>地图地点面板（外出→博士标签）追加"今日供货"一行。BuildPanel 为原版地点卡构建入口。</summary>
[HarmonyPatch(typeof(AfterhourLocation), "BuildPanel")]
internal static class MapTabPatch
{
    public static void Postfix(AfterhourLocation __instance, CustomUIBuilder builder)
    {
        try
        {
            if (!Tier3State.Unlocked || builder == null) return;
            if (__instance.Id != "dr_jackson") return;
            int weekday = StoreStation.GetDayCounter() % 7;
            string key = (weekday == 1) ? "bd_monday_line" : "bd_regular_line";
            builder.AddLabel(ModHelper.GetLocalized(ModEntry.ModId, key));
        }
        catch
        {
            // 标签行失败不影响地点卡与主功能
        }
    }
}