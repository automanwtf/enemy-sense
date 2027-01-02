# EnemySense（战术感知装置）

SPT 5.0.1 客户端 + 服务器一体化 mod。克隆 Steiner DBAL-PL 战术装置，做成一个专用的「敌人高亮」开关装备：**打开装置 → 高亮视野内敌人，关闭 → 熄灭**，用法和你平时开手电完全一样。

> 适配：SPT 5.0.1（客户端 `1.3.5.1.48982`，BepInEx 6 / .NET 10）。不兼容 SPT 4.x。

> Compatible with SPT 5.0.1 (client `1.3.5.1.48982`, BepInEx 6 / .NET 10). Not compatible with SPT 4.x.

---

## 效果预览 / Screenshots

![游戏内敌人描边高亮效果](screenshots/outline-in-game.png)

> 上图为开启战术感知装置后，敌人被分阵营染色并叠加荧光轮廓描边的实机效果。

---

## 更新日志 / Changelog

### v1.1.0

- ✨ **新增描边**：在原有的半透明染色高亮基础上，叠加了一层**轮廓描边线**（Inverted Hull 背面描边），敌人全身外缘会有清晰的荧光轮廓，外亮内暗，昏暗场景中更醒目。描边粗细可在游戏内配置管理器（F12）中实时调节。
  **Added outline**: a crisp outline pass (inverted-hull back-face rendering) on top of the translucent tint, giving enemies a glowing silhouette. Outline width is adjustable in-game via the config manager (F12).
- 📦 描边 shader 借用自 `LootOutline`（融合描边 mod）打包的 assetbundle（`Hidden/FusionOutline/Hull`），bundle 已内置于 `BepInEx/plugins/EnemySense/`，无需 LootOutline 作为前置依赖。
  The outline shader is reused from `LootOutline`'s bundled asset (`Hidden/FusionOutline/Hull`); the bundle is bundled with EnemySense, so LootOutline is NOT a required dependency.

### v1.0.1

- 🐛 **修复**：换模型 mod（GFL2 Character Wardrobe / 少前2）角色「只高亮腿部」的问题。根因是 `DrawRenderer` 子网格索引被写死为 `0`，只画了每个身体模型的第一个子网格。现已改为遍历全部子网格并跳过眼睛反光/阴影代理。
  **Fixed** an issue where model-replacement mods (GFL2 Character Wardrobe) only highlighted the legs. The submesh index was hardcoded to `0`; now all submeshes are drawn (skipping EyeBlend/glint/ShadowProxy).

### v1.0.0

- 首个版本：战术感知装置、分阵营配色、开镜内高亮、换模型 mod 兼容、深度遮挡。
  Initial release: Tactical Sense Device, per-faction colors, in-scope highlighting, model-replacement mod compatibility, depth occlusion.

---

## 功能

- 新增物品「**战术感知装置**」，可在 **Skier** 处购买（20 万卢布，忠诚度 1 级）。
- 把装置装到枪或头盔上，按对应的**战术装置开关键**打开即可高亮敌人，关闭即熄灭。
- 敌人按阵营/类型分色高亮：
  | 阵营 / 类型 | 颜色 |
  |---|---|
  | BEAR | 绿色 |
  | USEC | 蓝色 |
  | 普通 Scav | 黄色 |
  | Boss | 红色 |
  | 精英 / Raider / Rogue / 保镖 | 紫色 |
- 高亮走 3D 渲染 + 深度测试，**墙后、遮挡后的敌人自动隐藏**（不会穿墙）。
- **开镜（瞄准镜 PiP）内同样高亮**：兼容塔科夫画中画渲染的独立 Optic Camera。
- **兼容换模型 mod**：适配 `GFL2 Character Wardrobe（少前2 角色衣柜）` 等把新模型挂在 `Wardrobe` 子节点上的换肤 mod，高亮精确跟随替换后的模型，不会画成原版轮廓。
- 原 DBAL-PL 的**激光 / 照明功能已移除**，装置不会发光、不会射激光，只作为开关信号。

---

## 关于开关按键

塔科夫的战术装置开关按键会因安装位置不同而不同（**枪上 = T，头盔 = H**，夜视仪 = N）。本 mod **不关心你按的是哪个键**，它只读取装置自身的 `LightComponent.IsActive` 状态——只要把装置点亮，高亮就生效；熄灭就关闭。和你平时开手电、开激光完全一样的操作习惯。

---

## 安装

把 `dist/` 下的两个 DLL 分别放到对应位置：

```
dist/server/EnemySense.Server.dll  →  SPT_Runtime/user/mods/EnemySense/EnemySense.Server.dll
dist/client/EnemySense.dll         →  BepInEx/plugins/EnemySense/EnemySense.dll
```

即：

```bash
# 服务器侧
cp dist/server/EnemySense.Server.dll "你的SPT目录/SPT_Runtime/user/mods/EnemySense/"

# 客户端侧
cp dist/client/EnemySense.dll "你的SPT目录/BepInEx/plugins/EnemySense/"
```

安装后**重启 SPT 服务器与游戏**。进游戏在 **Skier** 商店购买「战术感知装置」，装到枪或头盔上，按开关键（枪上 T / 头盔 H）点亮即可。

---

## 配置（游戏内 BepInEx 配置管理器）

按 `F12`（SPT 默认）打开 BepInEx ConfigurationManager，找到 `EnemySense` 一栏：

| 参数 | 默认值 | 说明 |
|------|--------|------|
| `max_distance` | `50` | 高亮最大距离（米，5 ~ 300） |
| `alpha` | `0.10` | 高亮透明度（越低越淡，0.03 ~ 1） |
| `bear_color` | 绿色 | BEAR 阵营颜色 |
| `usec_color` | 蓝色 | USEC 阵营颜色 |
| `scav_color` | 黄色 | 普通 Scav 颜色 |
| `boss_color` | 红色 | Boss 颜色 |
| `elite_color` | 紫色 | 精英 / Raider / Rogue / 保镖颜色 |
| `debug_renderers` | `false` | 调试开关：打印敌人渲染器路径到日志（诊断用，平时关闭） |

配置文件位置：`BepInEx/config/com.wtf.enemysense.cfg`，也可以直接编辑。

---

## 从源码构建

### 客户端（`src/EnemySense.Client/`）

- 需要 .NET 10 SDK。
- 依赖 SPT 安装目录下的 `BepInEx` 程序集（`Assembly-CSharp.dll`、`SPTushonka.*.dll` 等）。
- 构建前把 `EnemySense.Client.csproj` 里的 `<SptRoot>` 改成你自己的 SPT 根目录（`EscapeFromTarkov` 所在目录）：

```bash
dotnet build src/EnemySense.Client/EnemySense.Client.csproj -c Release -p:SptRoot="D:/你的SPT目录"
```

产物：`src/EnemySense.Client/bin/Release/net10.0/EnemySense.dll`

### 服务器（`src/EnemySense.Server/`）

```bash
dotnet build src/EnemySense.Server/EnemySense.Server.csproj -c Release -p:SptRoot="D:/你的SPT目录/SPT_Runtime"
```

产物：`src/EnemySense.Server/bin/Release/net10.0/EnemySense.Server.dll`

---

## 文件结构

```
EnemySense/
├── package.json                 # SPT mod 元数据
├── README.md
├── LICENSE
├── src/
│   ├── EnemySense.Client/       # 客户端（BepInEx）源码
│   │   ├── EnemySense.Client.csproj
│   │   └── EnemyMarkerPlugin.cs
│   └── EnemySense.Server/       # 服务器（SPT Server mod）源码
│       ├── EnemySense.Server.csproj
│       ├── ModEntry.cs
│       └── ModMetadata.cs
└── dist/
    ├── server/EnemySense.Server.dll
    └── client/EnemySense.dll
```

---

## 技术说明

### 服务器侧

- 实现 `IOnLoad`，通过 `CustomItemService.CreateItemFromClone` 克隆 DBAL-PL（模板 `5d2369418abbc306c62e0c80`），新物品 ID `77a1c2d30000000000000001`，父类为战术装置 `55818b164bdc2ddc698b456c`。
- 物品注入在 `OnLoadOrder.Preload + 1` 阶段（早于 profile 加载），商人上架在 `TraderRegistration + 30` 阶段（参考 Keymaster 的分离式注入）。
- 克隆会产生新 ID，但游戏里所有「能装 DBAL-PL」的导轨/头盔槽白名单里写的还是原 ID，因此遍历 `TemplateTable.Items` 把所有包含原 ID 的 `SlotFilter.Filter` 白名单追加新 ID，保证装置可安装到所有原本能装 DBAL-PL 的槽位。
- 锁定发光模式在第 5 档（IR 红外激光，索引 4），肉眼不可见。

### 客户端侧

- 读取玩家身上该物品的 `LightComponent.IsActive` 作为开关状态，并把 `SelectedMode` 锁定到 IR 档，避免切到可见激光/照明。
- 用 `CommandBuffer.DrawRenderer` + 半透明材质（`Sprites/Default`）在 `CameraEvent.AfterForwardOpaque` 阶段重绘敌人网格，走正常 3D 渲染管线 + 深度测试，实现正确的墙后遮挡。
- **遍历渲染器的全部子网格**逐个绘制（不写死 submesh 0），并跳过眼睛反光（EyeBlend/glint）、阴影代理（ShadowProxy）子网格，保证多子网格模型（如换模型 mod 按部位拆分的身体）能完整高亮。
- 为**主摄像机**与**瞄准镜摄像机**（`BaseOpticCamera`）分别挂独立的 CommandBuffer，实现开镜内高亮。
- 收集渲染器时优先识别 `Wardrobe ` 前缀节点（换模型 mod 的新模型），自动跳过被隐藏的原版网格。

---

## 常见问题

**Q：装置装不到导轨 / 头盔上，提示「物品不兼容」？**
A：确保服务器 mod 已正确加载（重启过 SPT 服务器）。本 mod 已在启动时自动修补所有原本可装 DBAL-PL 的槽位白名单。

**Q：开镜后镜内敌人不发光？**
A：请确认已更新到本版本（含 Optic Camera 支持），并重启游戏。

**Q：高亮太显眼 / 太淡？**
A：在 BepInEx 配置管理器里调 `alpha`（越低越淡）。

**Q：高亮画的是原版模型，不是我的换模型 mod？**
A：请更新到本版本（已适配 `Wardrobe` 前缀的换模型 mod）。若你的换模型 mod 用了别的命名方式，可开 `debug_renderers` 并把 `BepInEx/LogOutput.log` 反馈到 issue。

**Q：会和 LootOutline（融合描边）冲突吗？**
A：**不建议同时使用。** 本 mod 的描边 shader 虽然复用自 LootOutline 的 assetbundle，但两者都是往相机上叠加 CommandBuffer 做描边/高亮，目标对象会重叠，可能产生视觉冲突。若你只需要「敌人高亮」，单独装本 mod 即可（描边 bundle 已内置，无需 LootOutline）；若要同时使用，请在 LootOutline 的配置里关闭与敌人/武器相关的描边项。

---

## 致谢与许可

- 作者：wtf，贡献者：WorkBuddy。
- 物品注入/商人上架结构参考了 LennoxP90 的 Keymaster mod。
- 协议：[MIT](./LICENSE)。
