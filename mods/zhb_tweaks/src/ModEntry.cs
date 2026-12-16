using System;
using HarmonyLib;

namespace ZhbTweaks;

public class ModEntry : IMod
{
    public const string ModId = "local.zhb_tweaks";
    private static Harmony _harmony;
    internal static ModConfig Config;
    internal static ConfigEntry<bool> Enabled;

    public void Init(ModManifest manifest)
    {
        Config = ModHelper.GetConfig(ModId);
        Enabled = Config.Define("zt_enabled", true, "数值定制总开关",
            () => "关闭后全部定制失效，恢复三个原 mod 的原版数值",
            tooltip: () => "香水消罪/免声望/上层区数值/酒池");
        _harmony = new Harmony("zhb.zhb_tweaks");
        // 所有钩子都写成 [HarmonyPatch] 属性类（在 Patches.cs），游戏加载器会自动 PatchAll 挂载。
        new ModLog(manifest).Log("zhb 数值定制包已加载。");
    }

    public void OnEnable() { }

    public void OnDisable()
    {
        _harmony?.UnpatchAll("zhb.zhb_tweaks");
    }

    internal static bool On => Enabled != null && Enabled.Value;
}