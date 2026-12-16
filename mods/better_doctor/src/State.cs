using System;
using UnityEngine;

namespace BetterDoctor;

internal static class Tier3State
{
    public static bool Unlocked
    {
        get
        {
            try
            {
                var store = PlayerStore.Instance;
                if (store == null) return false;
                if (store.networkUpgrade != null &&
                    store.networkUpgrade.TryGetValue(DoctorTier3Registry.UpgradeId, out var up) &&
                    up.IsUnlocked())
                    return true;
                // 兜底：直读游戏公开 API（缺键返回 false，不抛异常，已核对原版）
                return NetworkUpgrade.IsUnlocked(DoctorTier3Registry.UpgradeId);
            }
            catch (Exception e)
            {
                Debug.LogError("[BetterDoctor] 状态查询失败: " + e.Message);
                return false;
            }
        }
    }

    public static bool HasLearned(string vendorKey)
    {
        try
        {
            var store = PlayerStore.Instance;
            if (store == null) return false;
            return vendorKey switch
            {
                "hydro" => store.IsFarmerStart() || NetworkUpgrade.IsRetiredFarmerUnlocked(),
                "aqua"  => NetworkUpgrade.IsAquacultureUnlocked(),
                "chem"  => store.IsChemistStart() || NetworkUpgrade.IsRetiredChemistUnlocked(),
                "gun"   => store.IsGunsmithStart() || NetworkUpgrade.IsRetiredGunsmithUnlocked(),
                "ranch" => store.IsRancherStart() || NetworkUpgrade.IsRetiredRancherUnlocked(),
                "water" => store.IsWaterMerchantStart() || NetworkUpgrade.IsWaterTraderUnlocked(),
                "wine"  => NetworkUpgrade.IsWinemakerUnlocked(),
                "junk"  => store.IsJunkerStart() || NetworkUpgrade.IsRuinedMachineUnlocked(),
                _ => false,
            };
        }
        catch (Exception e)
        {
            Debug.LogError("[BetterDoctor] 职业判定失败(" + vendorKey + "): " + e.Message);
            return false;
        }
    }
}