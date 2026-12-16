using System;
using System.Collections.Generic;
using UnityEngine;

namespace BetterDoctor;

/// <summary>JACKSON3（博士第四档）升级注册：走游戏官方接口 RegisterModUpgrade，自动进显示列表与运行时字典。</summary>
internal static class DoctorTier3Registry
{
    public const string UpgradeId = "JACKSON3";

    public static void TryInject()
    {
        try
        {
            NetworkUpgrade.RegisterModUpgrade(Build(), null);
        }
        catch (Exception e)
        {
            Debug.LogError("[BetterDoctor] JACKSON3 注册失败: " + e.Message);
        }
    }

    private static NetworkUpgrade Build()
    {
        return new NetworkUpgrade(UpgradeId)
        {
            subtitle = "Supplier",
            cost = 8888,
            state = 1,
            prerequisite = new List<string> { "JACKSON_SPECIAL_STOCK" },
            lockInDemo = true,
            iconKey = "JACKSON2",
            source = ModEntry.ModId,
            titleProvider = () => ModHelper.GetLocalized(ModEntry.ModId, "bd_upgrade_name"),
            descriptionProvider = () => ModHelper.GetLocalized(ModEntry.ModId, "bd_upgrade_desc"),
        };
    }
}