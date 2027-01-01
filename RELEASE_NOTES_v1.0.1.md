# EnemySense v1.0.1

战术感知装置 · SPT 5.0.1

## 本版本修复

### 🐛 修复：换模型 mod 角色「只高亮腿部」

- **问题**：使用 GFL2 Character Wardrobe（少前2 角色替换）等换模型 mod 时，Scav 只会高亮出腿部，身体其余部分不发光。
- **根因**：高亮渲染时 `DrawRenderer` 的子网格索引被写死为 `0`，导致每个多子网格的身体模型只画了第一个子网格。少前2 的角色身体按部位（躯干/腿/头/手）拆分成多个子网格，于是只有腿部露出。
- **修复**：改为遍历渲染器的全部子网格逐个绘制，并跳过眼睛反光（EyeBlend/glint）、阴影代理（ShadowProxy）等不该发光的子网格，避免把眼白和影子也涂成实色。

## 功能回顾

- 克隆 DBAL-PL 的「战术感知装置」，开启后高亮视野内敌人，关闭即熄灭。
- 墙后目标自动隐藏（深度测试遮挡），不是透视外挂。
- 支持开镜（瞄准镜 PiP）内高亮。
- 兼容 GFL2 Character Wardrobe 等换模型 mod，高亮贴合替换后的模型。
- 原 DBAL-PL 的激光/照明功能已移除，装置本身不发光、不射激光。

## 安装

1. `dist/server/EnemySense.Server.dll` → `SPT_Runtime/user/mods/EnemySense/`
2. `dist/client/EnemySense.dll` → `BepInEx/plugins/EnemySense/`

## 使用

- 在 Skier 处购买「战术感知装置」（20 万卢布，忠诚度 1）。
- 装到枪或头盔上，按对应的战术装置开关键打开/关闭（枪上=T，头盔=N）。

## 配置

在游戏内 BepInEx 配置管理器中可调整：最大距离、高亮透明度、各阵营颜色等。

---

*作者：wtf · 贡献者：WorkBuddy*
