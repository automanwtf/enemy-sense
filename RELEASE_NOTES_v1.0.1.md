# EnemySense v1.0.1

战术感知装置 · Tactical Sense Device · SPT 5.0.1

## 本版本修复 / What's Fixed

### 🐛 修复：换模型 mod 角色「只高亮腿部」
### Fixed: "Only legs highlighted" on model-replacement mods

- **问题 / Issue**：使用 GFL2 Character Wardrobe（少前2 角色替换）等换模型 mod 时，Scav 只高亮出腿部，身体其余部分不发光。
  When using model-replacement mods like GFL2 Character Wardrobe, Scavs were only highlighted on the legs, while the rest of the body stayed dark.

- **根因 / Root cause**：高亮渲染时 `DrawRenderer` 的子网格索引被写死为 `0`，导致每个多子网格的身体模型只画了第一个子网格。少前2 的角色身体按部位（躯干/腿/头/手）拆分成多个子网格，于是只有腿部露出。
  The submesh index passed to `DrawRenderer` was hardcoded to `0`, so only the first submesh of each multi-submesh body model was drawn. GFL2 characters split the body into multiple submeshes (torso / legs / head / hands), leaving only the legs visible.

- **修复 / Fix**：改为遍历渲染器的全部子网格逐个绘制，并跳过眼睛反光（EyeBlend/glint）、阴影代理（ShadowProxy）等不该发光的子网格，避免把眼白和影子也涂成实色。
  Now iterates over all submeshes of each renderer, skipping eye highlights (EyeBlend/glint) and shadow proxies (ShadowProxy) so eyes and shadows aren't filled with solid color.

## 功能回顾 / Features

- 克隆 DBAL-PL 的「战术感知装置」，开启后高亮视野内敌人，关闭即熄灭。
  A "Tactical Sense Device" cloned from the DBAL-PL; toggle it on to highlight enemies in view, off to dim.
- 墙后目标自动隐藏（深度测试遮挡），不是透视外挂。
  Targets behind walls are automatically occluded (depth-tested) — this is not a wallhack.
- 支持开镜（瞄准镜 PiP）内高亮。
  Highlights work inside scopes (optics PiP).
- 兼容 GFL2 Character Wardrobe 等换模型 mod，高亮贴合替换后的模型。
  Compatible with model-replacement mods like GFL2 Character Wardrobe; the highlight hugs the replaced model.
- 原 DBAL-PL 的激光/照明功能已移除，装置本身不发光、不射激光。
  The original DBAL-PL laser/light functions are removed — the device emits no light or laser.

## 安装 / Installation

1. `dist/server/EnemySense.Server.dll` → `SPT_Runtime/user/mods/EnemySense/`
2. `dist/client/EnemySense.dll` → `BepInEx/plugins/EnemySense/`

Or simply extract the zip into the game root directory.

## 使用 / Usage

- 在 Skier 处购买「战术感知装置」（20 万卢布，忠诚度 1）。
  Buy the "Tactical Sense Device" from Skier (₽200,000, loyalty level 1).
- 装到枪或头盔上，按对应的战术装置开关键打开/关闭（枪上=T，头盔=H，夜视仪=N）。
  Mount it on a weapon or helmet, then press the corresponding tactical-device key to toggle (T on weapon, H on helmet; N is NVG).

## 配置 / Configuration

在游戏内 BepInEx 配置管理器中可调整：最大距离、高亮透明度、各阵营颜色等。
Adjust max distance, highlight alpha, per-faction colors, etc. in the in-game BepInEx Configuration Manager.

---

*作者 Author：wtf · 贡献者 Contributors：WorkBuddy*
