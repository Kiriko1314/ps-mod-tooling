using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BetterDoctor;

/// <summary>
/// 博士柜台完全接管：JACKSON3 解锁后由本类独家摆货。
/// 周一 = 超科技专场（七样全可重复、铺满一屏）。
/// 周二~周日 = 机器材料+模组 → 水培种子 → 杂物。
/// 由 Patches.cs 的 PlaceStockPatch / PlaceInvPatch 用 Prefix 拦下原版摆货后调用 Deliver()。
/// </summary>
internal static class DailyStock
{
    private static readonly List<GameItem> QualityPool = new List<GameItem>();

    public static void Deliver()
    {
        int weekday = StoreStation.GetDayCounter() % 7;
        if (weekday == 1) HypertechMonday();
        else RegularDay();
    }

    private static void Add(string id) => PlayerStore.Instance.AddDirectSellingItemToTable(id);
    private static void AddItem(GameItem it) { if (it != null) PlayerStore.Instance.AddDirectSellingItemToTable(it); }
    private static void Spawn(string id, int n) { for (int i = 0; i < n; i++) AddItem(ItemSpawner.Spawn(id)); }

    // ---------- 周一：超科技专场（全可重复、铺满） ----------
    private static void HypertechMonday()
    {
        for (int i = 0; i < 4; i++) Add("hypertech_bay");
        for (int i = 0; i < 4; i++) Add("system_uncapped_neural_core");
        for (int i = 0; i < 4; i++) Add("mind_reprogrammer");
        for (int i = 0; i < 4; i++)
        {
            var reactor = DirectoryMaster.Item("makeshift_reactor", true);
            if (reactor != null) { reactor.unitValue = 150L; AddItem(reactor); }
        }
        Spawn("hypertech_electronic", 8);
        Spawn("energy_credit_hyp", 8);
        Spawn("turbo_booster_hypertech", 8);
    }

    // ---------- 周二~周日：常规日 ----------
    private static void RegularDay()
    {
        // ① 机器材料 + 七种随机模组（原版特供精简：去掉大仓储/进料出料斗/加密模块/高级模块提取器/高级助熔剂）
        Add("machine_bay_ext");
        Add("energy_credit_breeder"); Add("energy_credit_breeder");
        Add("energy_credit_dis");    Add("energy_credit_dis");
        for (int i = 0; i < CurrentConverterHelper.GetJacksonStockCount(); i++) Add("current_converter");
        Add("module_bay_expansion_kit"); Add("module_bay_expansion_kit");
        Add("turbo_booster_adv");       Add("turbo_booster_adv");
        Spawn("random_node", 5);
        Spawn("random_performance_module", 5);
        Spawn("random_efficiency_module", 5);
        Spawn("random_quality_module", 5);
        Spawn("random_overclock_module", 5);
        Spawn("random_eco_module", 5);
        Spawn("random_fineness_module", 5);
        // 高数值品质模组 ×5（并入模组批）
        for (int i = 0; i < 5; i++) AddItem(PopQuality());

        // ② 水培种子（已学水培才摆，与原版门控一致）
        if (Tier3State.HasLearned("hydro")) Seeds();

        // ③ 杂物：随机节点 + 六种数值模组 + 植物 DNA 盘 + 空白钥匙卡
        Add("random_node");
        Add("random_performance_module");
        Add("random_efficiency_module");
        Add("random_quality_module");
        Add("random_overclock_module");
        Add("random_eco_module");
        Add("random_fineness_module");
        if (NetworkUpgrade.IsPlantDnaUnlocked())
        {
            Add("plant_dna_disk"); Add("plant_dna_disk");
        }
        Add("blank_keycard"); Add("blank_keycard");
    }

    private static void Seeds()
    {
        Add("dream_cap_seed"); Add("dream_cap_seed"); Add("dream_cap_seed");
        Add("kotton_seed"); Add("kotton_seed"); Add("kotton_seed");
        Add("coffee_bean"); Add("coffee_bean");
        Add("nutrient_tablet"); Add("nutrient_tablet"); Add("nutrient_tablet");
        Add("fillerweed_seed"); Add("fillerweed_seed");
        Add("hydroreed_seed"); Add("hydroreed_seed");
        if (NetworkUpgrade.IsRetiredFarmerUnlocked())
        {
            Add("bloomberry_seed"); Add("bloomberry_seed");
        }
        AddItem(PreBuiltItemHelper.FullNutrifruitSeedPacket());
    }

    // ---------- 高数值品质模组池（80 样本取前 15% 档，取空才补） ----------
    private static GameItem PopQuality()
    {
        if (QualityPool.Count == 0) RebuildPool();
        if (QualityPool.Count == 0) return null;
        int idx = UnityEngine.Random.Range(0, QualityPool.Count);
        var item = QualityPool[idx];
        QualityPool.RemoveAt(idx);
        return item;
    }

    private static void RebuildPool()
    {
        try
        {
            var samples = new List<GameItem>();
            for (int i = 0; i < 80; i++)
            {
                var m = PreBuiltItemHelper.RandomQualityModule();
                if (m != null) samples.Add(m);
            }
            if (samples.Count == 0) return;
            long max = samples.Max(x => (long)x.unitBaseValue);
            long threshold = max * 85 / 100;
            foreach (var s in samples.Where(x => (long)x.unitBaseValue >= threshold)) QualityPool.Add(s);
            if (QualityPool.Count == 0 && samples.Count > 0) QualityPool.Add(samples[samples.Count - 1]);
        }
        catch (Exception e)
        {
            Debug.LogError("[BetterDoctor] 品质模组池重建失败: " + e.Message);
        }
    }
}