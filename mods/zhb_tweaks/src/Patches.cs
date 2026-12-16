using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;
using UnityEngine.Localization;
using UpperDistrict.Native.Core;

namespace ZhbTweaks;

// 注意：本文件只有 [HarmonyPatch] 属性类（字面量类型名/方法名，扫描器认可的形式），
// 没有任何动态反射（AccessTools.Method/Type.GetMethod 传变量），由游戏加载器自动 PatchAll 挂载。

/// <summary>文案：游戏本体 ModHelper.GetLocalized 覆盖酿酒描述与上层区酒窖告示。</summary>
[HarmonyPatch(typeof(ModHelper), "GetLocalized", new Type[] { typeof(string), typeof(string), typeof(object[]) })]
internal static class TextPatches
{
    private static string NormLocale(string code)
    {
        if (string.IsNullOrEmpty(code)) return "en";
        if (code == "zh") return "zh";
        if (code.StartsWith("zh", StringComparison.OrdinalIgnoreCase)) return "zh_TW";
        return code;
    }

    private static void Postfix(string modId, string key, object[] args, ref string __result)
    {
        if (!ModEntry.On || __result == null) return;
        if (modId == "brewing_expansion" && TweakData.PerfumeDesc.TryGetValue(key, out var locs))
        {
            Locale locale = ModHelper.GetCurrentLocale();
            string code = locale == null ? "en" : locale.Identifier.Code;
            if (locs.TryGetValue(NormLocale(code), out var s)) __result = s;
        }
        else if (modId == "upperdistrict" && key == "wine_notice")
        {
            Locale locale = ModHelper.GetCurrentLocale();
            string code = locale == null ? "en" : locale.Identifier.Code;
            if (TweakData.WineNotice.TryGetValue(NormLocale(code), out var s)) __result = s;
        }
    }
}

/// <summary>酿酒：香水消罪证 20000→66666、2000→6666。目标签名 ReduceCrime(PlayerStore store, int amount)。</summary>
[HarmonyPatch("BrewingExpansion.Formal.RemainingConsumables", "ReduceCrime")]
internal static class BrewReduceCrimePatch
{
    [HarmonyPrefix]
    private static void Prefix(PlayerStore store, ref int amount)
    {
        if (!ModEntry.On) return;
        if (amount == 20000) amount = 66666;
        else if (amount == 2000) amount = 6666;
    }
}

/// <summary>酿酒：魅惑香水 ±20→±30。目标签名 TradeFeature(GameItem item, bool clientArea)。</summary>
[HarmonyPatch("BrewingExpansion.Formal.RemainingConsumables", "TradeFeature")]
internal static class BrewTradeFeaturePatch
{
    [HarmonyPostfix]
    private static void Postfix(GameItem item, bool clientArea)
    {
        if (!ModEntry.On || item == null || item.itemFeatures == null) return;
        foreach (ItemFeature f in item.itemFeatures)
        {
            if (f == null) continue;
            if (f.identifier == "be_trade_perfume_selling")
                f.SetValueModifier(30).SetPreExposedValueMod(30, true);
            else if (f.identifier == "be_trade_perfume_buying")
                f.SetValueModifier(-30).SetPreExposedValueMod(-30, true);
        }
    }
}

/// <summary>香烟：贴牌被揭穿 -10→0。目标 Overlabels.InspectSale。</summary>
[HarmonyPatch("TobaccoExpansion.Overlabels", "InspectSale")]
internal static class TobaccoInspectSalePatch
{
    [HarmonyTranspiler]
    private static IEnumerable<CodeInstruction> T(IEnumerable<CodeInstruction> i) =>
        TranspilerKit.ReplaceLdcBeforeCall(i, "ModReputationRaw", -10, 0);
}

/// <summary>香烟：区域巡检识破 -2→0。目标 RegionalInspection.Expose。</summary>
[HarmonyPatch("TobaccoExpansion.RegionalInspection", "Expose")]
internal static class TobaccoExposePatch
{
    [HarmonyTranspiler]
    private static IEnumerable<CodeInstruction> T(IEnumerable<CodeInstruction> i) =>
        TranspilerKit.ReplaceLdcBeforeCall(i, "ModReputationRaw", -2, 0);
}

/// <summary>上层区：入场声望归零。目标 ExpeditionRules.Quote。</summary>
[HarmonyPatch("UpperDistrict.Native.Core.ExpeditionRules", "Quote")]
internal static class UpperQuotePatch
{
    [HarmonyTranspiler]
    private static IEnumerable<CodeInstruction> T(IEnumerable<CodeInstruction> i) =>
        TranspilerKit.NeutralizeReputationCost(i);
}

/// <summary>上层区：小偷阈值 15/50/100/170。目标 DistrictRules.ThiefLevel(int experience)。</summary>
[HarmonyPatch("UpperDistrict.Native.Core.DistrictRules", "ThiefLevel")]
internal static class UpperThiefLevelPatch
{
    [HarmonyPostfix]
    private static void Postfix(int experience, ref int __result)
    {
        if (!ModEntry.On) return;
        if (experience < 170)
        {
            if (experience < 100)
            {
                if (experience < 50)
                {
                    __result = experience >= 15 ? 1 : 0;
                    return;
                }
                __result = 2;
                return;
            }
            __result = 3;
            return;
        }
        __result = 4;
    }
}

/// <summary>上层区：警戒 100-150、酒窖 250。目标 ModEntry.Arrive。</summary>
[HarmonyPatch("UpperDistrict.Native.ModEntry", "Arrive")]
internal static class UpperArrivePatch
{
    [HarmonyTranspiler]
    private static IEnumerable<CodeInstruction> T(IEnumerable<CodeInstruction> i)
    {
        var il = TranspilerKit.ReplaceRangeArgs(i, 30, 61, 100, 151).ToList();
        return TranspilerKit.ReplaceLdcExactly(il, 40, 250);
    }
}

/// <summary>上层区：工厂警戒 100-150。目标 ModEntry.ArriveFactory。</summary>
[HarmonyPatch("UpperDistrict.Native.ModEntry", "ArriveFactory")]
internal static class UpperArriveFactoryPatch
{
    [HarmonyTranspiler]
    private static IEnumerable<CodeInstruction> T(IEnumerable<CodeInstruction> i) =>
        TranspilerKit.ReplaceRangeArgs(i, 30, 61, 100, 151);
}

/// <summary>上层区：终端投钱经验 +5→+15。目标 ModEntry.Deposit。</summary>
[HarmonyPatch("UpperDistrict.Native.ModEntry", "Deposit")]
internal static class UpperDepositPatch
{
    [HarmonyTranspiler]
    private static IEnumerable<CodeInstruction> T(IEnumerable<CodeInstruction> i) =>
        TranspilerKit.ReplaceLdcBeforeExperience(i, 5, 15);
}

/// <summary>上层区：酒池 38 款。目标 LootProbabilityCatalog.Get(string key)。</summary>
[HarmonyPatch("UpperDistrict.Native.Core.LootProbabilityCatalog", "Get")]
internal static class UpperWinePoolPatch
{
    [HarmonyPostfix]
    private static void Postfix(string key, ref LootProbabilityPool __result)
    {
        if (!ModEntry.On || key != "wine") return;
        try
        {
            if (_winePool == null)
            {
                var entries = new LootProbabilityEntry[TweakData.WineWeights.Count];
                int i = 0;
                foreach (var kv in TweakData.WineWeights)
                {
                    entries[i++] = new LootProbabilityEntry(kv.Key, kv.Value);
                }
                _winePool = new LootProbabilityPool(entries);
            }
            __result = _winePool;
        }
        catch (Exception e)
        {
            Debug.LogError("[zhb_tweaks] 酒池覆盖失败（保持原版酒池）：" + e.Message);
        }
    }

    private static LootProbabilityPool _winePool;
}

internal static class TranspilerKit
{
    internal static int? Ldc(CodeInstruction ci)
    {
        if (ci == null) return null;
        // 无操作数的短 ldc（ldc.i4.0~ldc.i4.8、ldc.i4.m1）必须优先按 opcode 判定：
        // 它们的 operand 是 null，若先查 operand 会把它们误判成“不匹配”（如终端经验 +5 的 ldc.i4.5）。
        if (ci.opcode == OpCodes.Ldc_I4_M1) return -1;
        if (ci.opcode == OpCodes.Ldc_I4_0) return 0;
        if (ci.opcode == OpCodes.Ldc_I4_1) return 1;
        if (ci.opcode == OpCodes.Ldc_I4_2) return 2;
        if (ci.opcode == OpCodes.Ldc_I4_3) return 3;
        if (ci.opcode == OpCodes.Ldc_I4_4) return 4;
        if (ci.opcode == OpCodes.Ldc_I4_5) return 5;
        if (ci.opcode == OpCodes.Ldc_I4_6) return 6;
        if (ci.opcode == OpCodes.Ldc_I4_7) return 7;
        if (ci.opcode == OpCodes.Ldc_I4_8) return 8;
        if (ci.operand == null) return null;
        if (ci.opcode == OpCodes.Ldc_I4) return (int)ci.operand;
        if (ci.opcode == OpCodes.Ldc_I4_S) return (sbyte)ci.operand;
        return null;
    }

    private static bool IsCall(CodeInstruction ci, string name)
    {
        if (ci == null || ci.operand == null) return false;
        if (ci.opcode != OpCodes.Call && ci.opcode != OpCodes.Callvirt) return false;
        return (ci.operand as MethodBase)?.Name == name;
    }

    private static bool MentionsMember(CodeInstruction ci, string frag)
    {
        if (ci?.operand is MethodBase mb) return mb.Name.Contains(frag);
        if (ci?.operand is FieldInfo fi) return fi.Name.Contains(frag);
        return false;
    }

    /// <summary>把紧邻某调用之前的 ldc 常量 old 换成 nw（找不到则原样返回，天然幂等）。</summary>
    internal static IEnumerable<CodeInstruction> ReplaceLdcBeforeCall(IEnumerable<CodeInstruction> src, string callName, int old, int nw)
    {
        var il = src.ToList();
        for (int i = 0; i < il.Count; i++)
        {
            if (!IsCall(il[i], callName)) continue;
            for (int j = i - 1; j >= 0 && j >= i - 4; j--)
            {
                if (Ldc(il[j]) == old)
                {
                    il[j].operand = nw;
                    il[j].opcode = OpCodes.Ldc_I4;
                    break;
                }
            }
        }
        return il;
    }

    /// <summary>Random.Range(a,b) 调用前的两个 ldc 换成 (na,nb)。</summary>
    internal static IEnumerable<CodeInstruction> ReplaceRangeArgs(IEnumerable<CodeInstruction> src, int a, int b, int na, int nb)
    {
        var il = src.ToList();
        for (int i = 2; i < il.Count; i++)
        {
            if (IsCall(il[i], "Range") && Ldc(il[i - 2]) == a && Ldc(il[i - 1]) == b)
            {
                il[i - 2].operand = na;
                il[i - 2].opcode = OpCodes.Ldc_I4;
                il[i - 1].operand = nb;
                il[i - 1].opcode = OpCodes.Ldc_I4;
            }
        }
        return il;
    }

    /// <summary>把方法体内所有 ldc 常量 old 换成 nw（用于唯一常量的场景，如 Arrive 内酒窖 40）。</summary>
    internal static IEnumerable<CodeInstruction> ReplaceLdcExactly(IEnumerable<CodeInstruction> src, int old, int nw)
    {
        var il = src.ToList();
        for (int i = 0; i < il.Count; i++)
        {
            if (Ldc(il[i]) == old)
            {
                il[i].operand = nw;
                il[i].opcode = OpCodes.Ldc_I4;
            }
        }
        return il;
    }

    /// <summary>Experience 自增处的 ldc 常量替换（终端投钱经验 +5→+15）。</summary>
    internal static IEnumerable<CodeInstruction> ReplaceLdcBeforeExperience(IEnumerable<CodeInstruction> src, int old, int nw)
    {
        var il = src.ToList();
        for (int i = 0; i + 2 < il.Count; i++)
        {
            if (Ldc(il[i]) != old) continue;
            if (MentionsMember(il[i + 1], "Experience") || MentionsMember(il[i + 2], "Experience"))
            {
                il[i].operand = nw;
                il[i].opcode = OpCodes.Ldc_I4;
            }
        }
        return il;
    }

    /// <summary>入场声望：把 ReputationCost(...) 调用原位改成 pop×3 + ldc 0（保留 labels/branches）。</summary>
    internal static IEnumerable<CodeInstruction> NeutralizeReputationCost(IEnumerable<CodeInstruction> src)
    {
        var outp = new List<CodeInstruction>();
        foreach (var ci in src)
        {
            if (IsCall(ci, "ReputationCost"))
            {
                ci.opcode = OpCodes.Pop;
                ci.operand = null;
                outp.Add(ci);
                outp.Add(new CodeInstruction(OpCodes.Pop));
                outp.Add(new CodeInstruction(OpCodes.Pop));
                outp.Add(new CodeInstruction(OpCodes.Ldc_I4_0));
                continue;
            }
            outp.Add(ci);
        }
        return outp;
    }
}