# 从源码到可运行 mod

## 前置

| 依赖 | 用途 | 必需性 |
| --- | --- | --- |
| dotnet SDK 8 | 编译 netstandard2.1 类库 | 必需 |
| `PS_GAME_DIR` 环境变量 | 指向游戏根目录（内含 `Probably Stolen_Data\Managed`） | 必需（csproj 要引用游戏程序集） |
| `ilspycmd` | 反编译，取签名与做兼容性体检 | 强烈建议 |
| `dnfile`（`pip install dnfile`） | 从 PE 元数据抽 patch 目标 | 跑体检脚本时需要 |

```bash
export PS_GAME_DIR="/path/to/Probably Stolen"
```

## 构建顺序（有依赖，不能乱）

```bash
pwsh -File tools/build_all.ps1
```

脚本内部顺序是有原因的：

```
1. mods/zhb_tweaks/stub/UpperDistrictStubs.csproj   ← 桩程序集必须最先
2. mods/zhb_tweaks/src/ZhbTweaks.csproj             ← 引用桩的产物
3. mods/better_doctor/src/BetterDoctor.csproj
4. mods/better_turbo/src/BetterTurbo.csproj
```

桩程序集的 `AssemblyName` 与目标第三方 mod 完全同名，只声明类型形状、不含实现，**编译期引用、不随 mod 分发**。运行时 CLR 按程序集名解析到真实的那个程序集，类型对得上，因此不需要反射（也就不碰扫描器的计算式反射红线）。

## csproj 的三个关键点

```xml
<TargetFramework>netstandard2.1</TargetFramework>
<GameDir Condition="'$(GameDir)'==''">$(PS_GAME_DIR)</GameDir>
<ManagedDir>$(GameDir)\Probably Stolen_Data\Managed</ManagedDir>
```

1. **`Private=false`**：引用游戏程序集时不让它把 dll 复制进产物。否则你的 mod 目录里会出现别人的二进制——既是分发问题，也会触发扫描器的 payload 红线。
2. **netstandard2.1**：与游戏运行时兼容的目标框架，且不需要任何 NuGet 依赖。
3. **白名单编译**：不要用 SDK 默认的递归 glob 收 `.cs`。我踩过——工程目录下的验证副本、反编译件会被一起编进去，产生重复类型定义，报错还很难读。显式列出参与编译的文件。

## 部署

产物只放三样：`dll` + `manifest.xml` + `Localization/*.csv`（以及自研的贴图资源）。

**mod 目录内不得有任何多余可执行内容**，包括 `.dll.bak` 和 `_backup_*` 目录——扫描器不判断内容、只看存在性，直接硬拒激活。备份一律放工程目录之外。

## 激活与验证闭环

```
1. 启动游戏 → 模组页批准指纹变化（改过 dll 一定要重新批）
2. 过安全扫描
3. 控制台执行  mod-scan <modid>     ← 复扫，不用重启整局
4. 读日志确认 mod 标签出现、无 Init failed
5. 进游戏做定点验证（数值/文案/行为逐项对）
```

第 4 步很关键：**加载器在 `Init()` 之前会自动跑一次 PatchAll**。任何一个补丁的签名对不上，异常会让整包 `Init` 不执行——表现为"改了的东西一点没有"，而不是"某条改动没生效"。看到整包失效，先查补丁签名，不要先查业务逻辑。

## 游戏或上游 mod 更新后

先跑体检再进游戏：

```bash
python tools/mod_compat_check.py <mod dll 列表...>
```

它做三件事：从每个 mod 的 IL `ldstr` 抽 patch 目标（类型全名 + 方法名）→ 在当前游戏程序集里验证目标是否还存在 → 输出多 mod 重叠 patch 矩阵（重叠区是崩溃高发区）。

输出里的"缺失目标"就是更新打断的挂钩点，逐个按新签名重写即可。

## 回退

删掉 `Mods/` 下对应目录即回到工坊订阅版。

但要注意**信任状态连锁**：来源从本地变回工坊会触发重新批准；未批准的 mod 不运行，而它可能被别的 mod 做前置校验，引发链式自我禁用，症状是"某些物品全变成问号"。挪动目录之后第一件事是去模组页重新批准，而不是怀疑代码。

## 仓库版与工地的差异（重要）

本仓库是**可复算的子集**，不是我的完整工作环境。差异三处：

1. 游戏安装路径参数化为 `PS_GAME_DIR` / `$(PS_GAME_DIR)`；
2. 第三方 mod 的本地化文本载体已剥离——`TweakData.cs` 里两个文本字典是空实现，所以香水描述与告示的**文案**改写需要读者自备目标 mod 才生效，数值逻辑不受影响；
3. 完整迭代管线里"重建第三方 mod"那一段不在仓库（依赖他人源码）。

这三处在 README 的「已知不足」里逐条标注了理由。
