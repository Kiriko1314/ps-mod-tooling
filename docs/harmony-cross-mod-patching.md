# 跨 mod 打补丁：三种写法，只有一种能活

场景：A mod 要改 B mod 的一个方法。B 是第三方订阅内容，源码不可得，只有 dll。

## 三种写法的实测结果

### ① 字面量属性类（唯一可行）

```csharp
[HarmonyPatch("BrewingExpansion.Formal.RemainingConsumables", "ReduceCrime")]
internal static class BrewReduceCrimePatch
{
    private static void Prefix(PlayerStore store, ref int amount) { /* ... */ }
}
```

类型名和方法名都是**字符串字面量**。扫描器看到的是常量，属于它的"干净区"；运行时由 Harmony 按名字解析到目标。

### ② 计算式反射（被扫描器拒）

```csharp
var m = AccessTools.Method(modName + "." + typeName, methodName);   // 名字是拼出来的
var t = someType.GetTypeInfo().GetMethod(fieldName);                // 类型是变量
```

功能上完全等价，但扫描器判定为 `reflection-external`，**整包拒绝激活**。而且这个能力申报了也不豁免（见 `mod-scanner-redlines.md`）。

### ③ 动态挂钩 + 自管 PatchAll（两种死法都会碰上）

把自己写的 `Harmony.PatchAll(assembly)` 和手工挂钩混用，会同时暴露②的反射问题和下面的签名问题。

**结论**：加载器已经会在 `Init()` 之前对每个 mod 程序集自动跑一次 `PatchAll`。所以 mod 入口里**什么都不用做**，只写属性类；自管 PatchAll 是纯粹的额外风险。

## 签名错位的三种报错（都见过）

跨 mod 补丁最脆的地方是：签名必须逐字对上目标方法的真实签名。对不上时的报错各不相同，后果都一样严重。

| 报错 | 成因 | 真实案例 |
| --- | --- | --- |
| `Undefined target method ...` | 方法名写错 | 我按直觉写了 `RegisterEvents`，真名叫 `RegisterAll` |
| `Parameter 'client' not found` | 注入参数名与目标形参名不一致 | 目标形参叫 `storeClient`，我写成 `client` |
| `... Prefix(System.Int32&)` 无法解析 | 前缀参数表缺项/多参 | 目标是 `ReduceCrime(PlayerStore store, int amount)`，我的前缀只写了 `ref int amount`，漏了 `PlayerStore store` |

**后果不是"这个补丁失效"，而是整包加载失败**：加载器在自动 PatchAll 阶段抛异常，`Init()` 根本不执行，于是用户看到的是"改了的东西一点没有"——所有补丁一起消失。这就是"连坐"。

## 因此流程上必须做的两件事

1. **签名从反编译件逐字 pin 死**。先反编译目标 mod，把目标方法的完整签名（含参数名、`ref`/`out`）抄下来，再写补丁。凭印象写必错。
2. **把"目标还存在"做成脚本**。仓库里的 `mod_compat_check.py` 就是干这个：从每个 mod 的 IL `ldstr` 里抽出 patch 目标（类型全名 + 方法名），在当前游戏程序集里逐个验证存在，并输出多 mod 重叠 patch 矩阵。游戏或上游一更新，先跑它再进游戏。

## 挂钩时机：本体类和 mod 类要分阶段

mod 之间的加载顺序不保证，所以在 `Init()` 时别的 mod 类型可能还没就绪。做法：

| 阶段 | 挂什么 |
| --- | --- |
| `Init()` | 游戏本体类型（一定已加载） |
| `OnModAssetsLoaded` / `OnGameLoadedInit` | 第三方 mod 类型，带 `try/catch` 与重试 |

并且**所有补丁必须幂等可重挂**——分阶段挂钩意味着同一补丁可能被触发多次。

## 让 transpiler 天然幂等

改 IL 时不要按"第几条指令"定位，要按**上下文**定位：

```csharp
// 只认"Random.Range 调用前的两个 ldc"这个形状
if (IsCall(il, "Range") && Ldc(il[i-2]) == 30 && Ldc(il[i-1]) == 61) { ... }
```

同一方法里数字 `40` 可能出现多次，靠数值本身定位会误伤；靠调用邻域定位，重复执行结果一致。

## 卸载

这个游戏的 `0Harmony` **没有 `UnpatchSelf`**。卸载要用带 id 的 `UnpatchAll("<自己的 id>")`，并且给每个补丁带上自己的 id，否则无法只撤自己的。

## 桩程序集：跨 mod 补丁的编译期解法

补丁要引用第三方 mod 的类型（比如返回一个它的 `LootProbabilityPool`），但：

- 把第三方 dll 打进我的产物 → 分发他人二进制，不可；
- 用反射绕过 → 触发 `reflection-external`，不可。

解法是**同名桩程序集**：建一个 `AssemblyName` 与目标 mod 完全一致、只声明类型形状（字段/方法签名，无实现）的桩项目，**仅编译期引用、不随 mod 分发**。运行时 CLR 按程序集名解析到真实的第三方程序集，类型对得上，零反射。

代价：桩的形状必须和真实形状一致，第三方更新后桩会漂。所以桩项目也要纳入"更新后体检"的范围。
