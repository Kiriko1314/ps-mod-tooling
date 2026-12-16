using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace BetterDoctor;

// ============ 1. 特供事件常态化（每天）：保证买了第四档后博士天天营业、柜台每天有货 ============
[HarmonyPatch(typeof(VanillaAfterhourEvents), "RegisterAll", MethodType.Normal)]
internal static class EventSchedulePatch
{
    public static void Postfix()
    {
        foreach (var def in AllDefinitions())
        {
            if (def != null && def.id == "special_stock")
                def.weekdays = new List<AfterhourWeekday> { AfterhourWeekday.Sunday, AfterhourWeekday.Monday, AfterhourWeekday.Tuesday, AfterhourWeekday.Wednesday, AfterhourWeekday.Thursday, AfterhourWeekday.Friday, AfterhourWeekday.Saturday };
        }
    }

    private static IEnumerable<AfterhourEventDefinition> AllDefinitions()
    {
        try
        {
            foreach (var f in typeof(AfterhourEvents).GetFields(BindingFlags.NonPublic | BindingFlags.Static))
            {
                if (f.FieldType.IsGenericType &&
                    f.FieldType.GetGenericTypeDefinition() == typeof(Dictionary<,>) &&
                    f.FieldType.GenericTypeArguments[1] == typeof(AfterhourEventDefinition))
                {
                    if (f.GetValue(null) is System.Collections.IDictionary dict)
                        return dict.Values.OfType<AfterhourEventDefinition>();
                }
            }
        }
        catch { }
        return Enumerable.Empty<AfterhourEventDefinition>();
    }
}

// ============ 2. 特供加价 150% -> 50%（仅博士地点、仅已购第四档） ============
[HarmonyPatch(typeof(AfterhourLocation), "GetModifier")]
internal static class PricePatch
{
    public static void Postfix(string key, ref float __result)
    {
        if (key == "inventor_sell_price" && __result > 100f && Tier3State.Unlocked)
            __result = 50f;
    }
}

// ============ 3. 退休商人免登门（已购第四档：货由博士代送，本人不出现） ============
internal static class VisitSuppressor
{
    public static bool Active;
    private static readonly HashSet<string> RetiredIds = new HashSet<string>
    {
        "retired_farmer", "retired_gunsmith", "retired_rancher", "retired_aquafarmer",
        "retired_water_merchant", "retired_winemaker", "retired_chemist", "retired_junker",
    };

    [HarmonyPatch(typeof(StoreClientManager), "HandleContentUnlockClient")]
    public static class ScheduleWrap
    {
        public static void Prefix() => Active = Tier3State.Unlocked;
        public static void Postfix() => Active = false;
    }

    [HarmonyPatch(typeof(StoreClientManager), "AddClient")]
    public static class AddClientPatch
    {
        public static bool Prefix(StoreClient storeClient)
        {
            if (!Active || storeClient == null) return true;
            return !RetiredIds.Contains(storeClient.identifier);
        }
    }
}

// ============ 4. 接管博士柜台摆货：已购第四档时，原版特供 / 常规摆货一律跳过，由 DailyStock 独家出账 ============
[HarmonyPatch(typeof(StoreClientList), "PlaceInventorSpecialStock")]
internal static class PlaceStockPatch
{
    public static bool Prefix()
    {
        try
        {
            if (Tier3State.Unlocked)
            {
                DailyStock.Deliver();
                return false;
            }
        }
        catch (Exception e)
        {
            Debug.LogError("[BetterDoctor] 柜台摆货失败，回退原版: " + e.Message);
        }
        return true;
    }
}

[HarmonyPatch(typeof(StoreClientList), "PlaceInventorInventory")]
internal static class PlaceInvPatch
{
    public static bool Prefix()
    {
        try
        {
            if (Tier3State.Unlocked)
            {
                DailyStock.Deliver();
                return false;
            }
        }
        catch (Exception e)
        {
            Debug.LogError("[BetterDoctor] 柜台摆货失败，回退原版: " + e.Message);
        }
        return true;
    }
}