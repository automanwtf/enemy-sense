# EnemySense v1.1.0

## 更新内容 / What's New

### ✨ 新增敌人轮廓描边 / Added Enemy Outline

在原有半透明染色高亮的基础上，新增了一层**轮廓描边线**：

- 敌人全身外缘会出现清晰的荧光轮廓（Inverted Hull 背面描边），外亮内暗，昏暗场景中极为醒目。
- **描边粗细可实时调节**：游戏内按 F12 打开配置管理器 → EnemySense → 「描边粗细」，拖动滑块即时生效。
- 描边颜色跟随阵营配色（BEAR 绿 / USEC 蓝 / Scav 黄 / Boss 红 / 精英紫）。
- 描边与染色共用同一套深度测试与遮挡逻辑，墙后敌人自动隐藏。

On top of the existing translucent tint, a crisp outline pass is now added:

- Enemies get a glowing silhouette (inverted-hull back-face rendering), bright edge over darker fill, highly visible in dark scenes.
- Outline width is adjustable in-game: F12 → EnemySense → "描边粗细".
- Outline color follows faction color (BEAR green / USEC blue / Scav yellow / Boss red / Elite purple).
- Shares the same depth/occlusion logic as the tint; enemies behind walls stay hidden.

### 📦 描边 shader 说明 / Outline Shader Note

描边 shader 借用自 **LootOutline（融合描边 mod）** 打包的 assetbundle（`Hidden/FusionOutline/Hull`）。bundle 已内置到本 mod 的 `BepInEx/plugins/EnemySense/` 目录下，**无需安装 LootOutline 作为前置依赖**。

The outline shader is reused from **LootOutline**'s bundled asset (`Hidden/FusionOutline/Hull`). The bundle is shipped inside `BepInEx/plugins/EnemySense/`, so LootOutline is **NOT a required dependency**.

## 安装 / Install

安装方式不变，但客户端需要多放一个 bundle 文件：

1. **客户端**：把 `dist/client/EnemySense.dll` **和** `dist/client/LootOutline.bundle` 一起复制到 `BepInEx/plugins/EnemySense/`。
2. **服务端**：把 `dist/server/EnemySense.Server.dll` 复制到 `SPT_Runtime/user/mods/EnemySense/`。

> 注意：如果缺少 `LootOutline.bundle`，描边功能会自动关闭、退化为纯染色高亮，主功能不受影响。

Client side now ships two files (`EnemySense.dll` + `LootOutline.bundle`); copy both into `BepInEx/plugins/EnemySense/`. Without the bundle, the outline silently falls back to tint-only highlighting.
