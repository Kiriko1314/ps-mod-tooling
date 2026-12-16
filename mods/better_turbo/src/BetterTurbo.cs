using System;
using HarmonyLib;
using UnityEngine;

namespace BetterTurbo;

public class ModEntry : IMod
{
    public const string ModId = "local.better_turbo";
    private static Harmony _harmony;
    internal static ModConfig Config;
    internal static ConfigEntry<bool> Enabled;

    public void Init(ModManifest manifest)
    {
        Config = ModHelper.GetConfig(ModId);
        Enabled = Config.Define("bt_enabled", true, "涡轮增压增强", () => "启用一次增压全流程", tooltip: () => "关闭后恢复原版：一次增压=一个工作日");
        _harmony = new Harmony("zhb.better_turbo");
        _harmony.PatchAll(typeof(ModEntry).Assembly);
        new ModLog(manifest).Log("更好的涡轮增压器已加载：水培舱/DNA编辑器/净水器一次增压全流程。");
    }
    public void OnEnable() { }
    public void OnDisable() { _harmony?.UnpatchAll("zhb.better_turbo"); }
}

internal static class BetterTurboCore
{
    // 白名单：只增强这三台机器；其余保持原版一次一个周期
    private static bool Targeted(GameItem m) =>
        m.IsID("hydroponic") || m.IsID("plant_dna_manipulator") || m.IsID("water_purifier");

    [HarmonyPatch(typeof(MachineTurboBoosterAdv), nameof(MachineTurboBoosterAdv.BoostMachine))]
    private static class BoostPatch
    {
        // 原版先行（跑第一个周期、扣一次储备），我们负责把剩余周期连跑完
        public static void Postfix(GameItem machine)
        {
            if (machine == null || ModEntry.Enabled == null || !ModEntry.Enabled.Value || !Targeted(machine)) return;
            try
            {
                for (int i = 0; i < 40; i++)
                {
                    if (DoneFor(machine)) return;
                    MachineTurboBoosterAdv.BoostMachine(machine); // 原版方法已打补丁但受白名单保护，不会递归
                    if (Stalled(machine)) return;                 // 断电/缺水/已到纯度上限：安全退出
                }
            }
            catch (Exception e)
            {
                Debug.LogError("[BetterTurbo] 连跑中断: " + e.Message);
            }
        }
    }

    // 完成判定：槽位无在制品，或进度机已不在工作中（净水器无进度状态，不触发此条）
    private static bool DoneFor(GameItem m)
    {
        if (m.GetIncompleteSlotInInventory() == null) return true;
        if (m.IsID("water_purifier")) return false;
        return MachineProgressHelper.GetMachineState(m) != "STATE_WORKING";
    }

    // 停滞判定：周期回调没再产生实质工作（电不够/水够纯）
    private static bool Stalled(GameItem m)
    {
        if (m.IsID("water_purifier"))
            return m.GetTagReadonly("TOTAL_CONTAMINANT_REMOVED_TAG").GetInt() == 0;
        return m.GetIncompleteSlotInInventory() == null
            || MachineProgressHelper.GetMachineState(m) != "STATE_WORKING";
    }
}

// 增压器 tooltip 追加一行说明（走官方本地化，跟随游戏语言）
[HarmonyPatch(typeof(MachineTurboBoosterAdv), nameof(MachineTurboBoosterAdv.CreateMachineTooltip))]
internal static class TooltipPatch
{
    public static void Postfix(RichTextBuilder builder, GameItem item)
    {
        if (item == null || ModEntry.Enabled == null || !ModEntry.Enabled.Value || (!item.IsTag("TURBO_BOOST_HYPERTECH") && !item.IsTag("TURBO_BOOST_ADV"))) return;
        builder.AddLine(ModHelper.GetLocalized(ModEntry.ModId, "bt_zhb_tooltip"), ignoreEmpty: true,
            RenderHandler.ColorPalette.LightCyan);
    }
}
