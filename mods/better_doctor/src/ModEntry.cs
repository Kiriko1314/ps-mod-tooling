using UnityEngine;

namespace BetterDoctor;

public class ModEntry : IMod
{
    public const string ModId = "local.better_doctor";

    public void Init(ModManifest manifest)
    {
        // 所有 [HarmonyPatch] 属性类由游戏加载器自动 PatchAll 挂载；这里只做升级注册。
        DoctorTier3Registry.TryInject();
        new ModLog(manifest).Log((object)"更好的博士已加载。");
    }

    public void OnEnable()  { DoctorTier3Registry.TryInject(); }

    public void OnDisable() { }
}