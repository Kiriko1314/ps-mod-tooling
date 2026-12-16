# ps-mod-tooling

Unity 游戏《Probably Stolen》的自研 mod 源码、逆向工具链与排查记录。

这个仓库卖的不是"我做了多少个 mod"，而是**在没有源码、只有编译产物的前提下，怎么定位、怎么改、怎么验证、失败了怎么退**。所有内容都可以用仓库自带的脚本重算一遍，不需要游戏、不需要第三方 mod、不需要我的机器。

---

## 这个仓库是什么 / 不是什么

**是**：三件我自己写的 mod 的完整 C# 源码；一套把"崩溃、扫描器拒绝、版本兼容断裂"这类问题做成可复算证据的工具脚本；六篇工程笔记，记录判据和踩过的坑。

**不是**：第三方 mod 的分发渠道。仓库里没有任何第三方 mod 的源码、二进制或本地化文本。我对三个工坊 mod 的改动以**可回放的变更清单**（`manifest/tweaks.json`）描述，配合我自己写的补丁源码体现，不搬运他人作品。

---

## 目录结构

```
mods/        三件自研 mod 源码（唯一真源，可直接 dotnet build）
tools/       逆向与验证工具链 + 仓库自带复算器
manifest/    mod 元数据、变更清单、现算指标
docs/        工程笔记（判据、排查过程、机制分析）
```

---

## 三件自研 mod

### 1. `local.zhb_tweaks` — 数值定制包（补丁 mod）

不修改任何第三方 mod 的文件，而是用 Harmony 在运行时定点改掉它们的数值：香水消除罪证的额度、贴牌/巡检被揭穿的声望惩罚、偷窃地点的声望扣除、小偷等级阈值、终端投钱经验、警戒上限区间、酒窖出货池构成。

技术上最有价值的两点：

- **桩程序集（`stub/`）**：补丁要引用第三方 mod 里的类型形状，但运行时必须解析到真实程序集。做法是建一个程序集名与目标 mod 完全一致、只声明类型形状的桩项目，仅编译期引用、不随 mod 分发。这样既不需要反射，也不碰扫描器红线。
- **IL 邻域级替换（`TranspilerKit`）**：改 `Random.Range(30, 61)` 成 `Random.Range(100, 151)` 时，只认"Range 调用前两个 ldc 指令"这个上下文；改酒窖警戒 40 时只在 Range 指令邻域外按精确常量替换。同一个数字在方法里出现多次，靠上下文而不是靠数值本身定位，保证幂等可重挂。

### 2. `local.better_doctor` — 博士第四档（JACKSON3）

给游戏的网络升级树新增第四档供应商升级，并接管 NPC 柜台的摆货：走官方 `NetworkUpgrade.RegisterModUpgrade` 注册（而不是自己塞显示列表），用 Prefix 拦下原版两个摆货方法后由 `DailyStock` 独家出账，实现"周一超科技专场铺满柜台 / 其余日按机器材料→种子→杂物的层次供货"。

### 3. `local.better_turbo` — 涡轮增压器一次到底

原版每按一次只推进一个工作日并扣一次增压储备。这件 mod 让它在命中水培舱 / DNA 编辑器 / 净水器时连跑剩余工作日直到完工（40 圈硬上限，净水器按污染残留判停），只扣一次储备。

---

## 工具链

| 脚本 | 解决什么问题 |
| --- | --- |
| `mod_compat_check.py` | 从每个 mod 的 IL `ldstr` 里抽出 Harmony patch 目标（类型全名+方法名），在当前游戏程序集里验证目标是否还存在，并输出多 mod 重叠 patch 矩阵——重叠区就是崩溃高发区 |
| `residual_audit.py` | 把"我重建的源码"和"官方反编译件"做 hunk 级配对，归一化掉机械差异（限定名、ref/out、`op_Implicit`、隐式布尔）后只留语义偏差给人审 |
| `dmp_stack.py` / `dmp_sym.py` / `dmp_cmp.py` | 直接解析 Windows minidump 流表，拿崩溃线程栈、模块基址与异常地址，把"哪个模块的哪个偏移"落到具体文件 |
| `build_all.ps1` | 从源码构建三件 mod 并部署（桩程序集必须先出） |
| `recount.py` | 仓库自带复算器：只读本仓库，重算下面每一个数字并与 `manifest/repo-metrics.json` 比对 |

---

## 指标与复算口径

下表全部由 `manifest/repo-metrics.json` 承载，复算方式统一为：

```bash
python tools/recount.py
```

| 指标 | 值 | 口径（recount.py 里的算法） |
| --- | --- | --- |
| 自研 mod 数 | 3 | `mods/` 下子目录数 |
| 自研 C# 文件数 | 11 | `mods/**/*.cs` |
| 自研 C# 代码行数 | 925 | 上述文件行数求和 |
| Harmony 补丁点 | 20 | 源码里 `[HarmonyPatch(` 出现次数（平衡括号解析，`typeof(X),"m"`、`"Ns.Type","m"`、`typeof(X),nameof(X.M)` 三种写法都认） |
| 唯一「类型+方法」目标 | 20 | 上述补丁点按目标去重 |
| 唯一被挂类型 | 13 | 目标里的类型名去重 |
| 工具脚本数 | 7 | `tools/` 文件数 |
| 工具脚本行数 | 562 | 上述文件行数求和 |
| 变更清单条目数 | 13 | `manifest/tweaks.json` 条目 |
| 变更清单对账一致 | 12 | 逐条验：impl 类名在源码存在 且 to 数值字面量在源码出现 |
| 变更清单对账不一致 | 0 | 同上，期望恒为 0 |
| 仅记录不复算条目 | 1 | 属第三方 mod 自身字段（版本号），仓库不含该 mod |
| 酒池重配款数 | 38 | `TweakData.cs` 里 `WineWeights` 条目数 |
| 酒池权重合计 | 1000000 | 上述权重求和，必须等于原总权重 |
| 仓库文件总数 | 42 | 全仓库文件数（不含 `.git/` 与指标文件自身） |

**rebuild 一致 12 / 不一致 0** 是本仓库的"可回放"承诺：变更清单里每条都能指回源码里真实存在的补丁类和数值字面量，改代码不改清单会直接对账失败。

---

## 环境与构建

```bash
# 前置：dotnet SDK 8；PS_GAME_DIR 指向游戏根目录（含 Probably Stolen_Data\Managed）
export PS_GAME_DIR="/path/to/Probably Stolen"
pwsh -File tools/build_all.ps1
```

首次激活需在游戏的模组页批准指纹变化并通过安全扫描；改动过 mod 目录后必须重新批准。

`mod_compat_check.py` 额外依赖 `dnfile`（`pip install dnfile`）与 `ilspycmd`。

---

## 工程笔记

- [docs/crash-triage-matrix.md](docs/crash-triage-matrix.md) — 进存档必崩：用对照矩阵把嫌疑收敛到单个 mod，以及为什么"源码审计看不出、IL 层才暴露"
- [docs/mod-scanner-redlines.md](docs/mod-scanner-redlines.md) — 安全扫描器三类硬拒与唯一可行的规避路线
- [docs/harmony-cross-mod-patching.md](docs/harmony-cross-mod-patching.md) — 跨 mod 打补丁的三种写法，以及错签名如何连坐整包加载失败
- [docs/version-parse-pitfall.md](docs/version-parse-pitfall.md) — 一个 `-zhb1` 后缀如何引发链式禁用与存档崩溃
- [docs/dna-manipulator-mechanics.md](docs/dna-manipulator-mechanics.md) — 原版 DNA 编辑器的完整机制逆向（复杂度/热度/成功率公式、提取与写入、四个模块）
- [docs/doctor-counter-takeover.md](docs/doctor-counter-takeover.md) — 接管 NPC 柜台摆货的设计与取舍（为什么不换滚动组件）
- [docs/rebuild.md](docs/rebuild.md) — 从源码到可运行 mod 的完整重建路径

---

## 归属与许可

- **本仓库不含 LICENSE 文件。** 公开仅用于作品集展示，未授予任何开源许可；无 LICENSE 即默认保留版权。
- 仓库涉及的第三方 mod 均为 Steam 创意工坊订阅内容，其作者分别已在 `manifest/tweaks.json` 的 `author` 字段署名。**这些 mod 本体、其反编译产物与本地化文本一律未随本仓库分发。**
- 游戏本体《Probably Stolen – Cyberpunk Shopkeeper Sim》（中文译名《深空当铺》）由 **Questing Goose Studio** 开发（开发者 Bei Ning，网名 Amba）、**tinyBuild** 发行，版权归其权利人。本仓库关于游戏机制的全部内容均为对公开发行版本的逆向研究记录，不含游戏本体代码、美术资源或本地化文本。
- 仓库里唯一的图片资产 `mods/better_doctor/Textures/Items/jt3_icon.png` 是我自己程序化生成的 8 色调色板像素稿（256×256 / 1090 字节 / 无 tEXt·iTXt·eXIf 元数据），非取自游戏资源包；可在游戏安装目录内做全量 png 哈希比对自证（无同哈希文件）。
- 若任一原作者认为本仓库的补丁描述或机制分析不宜公开，联系即删。
- 归属可验证：提交邮箱使用 GitHub noreply 地址（带用户数字 ID 前缀），不伪造提交日期。

---

## 已知不足（逐条是决定，不是遗漏）

1. **不放截图与演示视频。** 柜台溢出、崩溃栈、扫描器拒绝这三类现象在静态图里证明不了任何方法，而游戏内截图会连带暴露我的存档进度。判断依据写在笔记里，读者可以自行复核逻辑。
2. **不含第三方 mod 本体与反编译件。** 他人作品与逆向产物，法律与归属上都不该出现在我的仓库里。代价是仓库版 `zhb_tweaks` 的文案覆盖段是空实现——数值逻辑完整，但香水描述与告示的文本改写需要读者自备目标 mod 才能生效。
3. **不含"重建第三方 mod"的完整迭代管线。** 那段流程依赖他人源码，仓库版 `build_all.ps1` 只覆盖自研三件。
4. **没有自动化单元测试。** 被测对象是 Unity 运行时与游戏程序集，脱离游戏进程无法实例化。替代方案是把验证固化成脚本：patch 目标存在性检查、变更清单与源码逐条对账、minidump 解析、指标复算。这四件事都能在 CI 里跑，但我没有为它们搭 CI。
5. **崩溃根因是"对照矩阵 + IL 层推断"，不是符号级证据。** mono 内部偏移用导出表符号化无效，我拿到的是栈上落在哪个模块的哪个偏移，以及排除法收敛到的责任件。这一点在 `crash-triage-matrix.md` 里如实标注了证据强度。
