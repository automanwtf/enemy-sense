using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using BepInEx.Unity.IL2CPP.Configuration;
using EFT;
using EFT.InventoryLogic;
using Il2CppInterop.Runtime;
using SPTushonka.Reflection.Patching;
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEngine;
using UnityEngine.Rendering;

namespace EnemySense
{
    [BepInPlugin(PluginInfo.Guid, PluginInfo.Name, PluginInfo.Version)]
    [BepInDependency("com.sptushonka.core", "5.0.1")]
    public class EnemySensePlugin : BasePlugin
    {
        internal static EnemySensePlugin Instance { get; private set; } = null!;
        internal static ManualLogSource Logger => Instance.Log;

        public override void Load()
        {
            Instance = this;
            MarkerConfig.Bind(Config);
            new GameStartPatch().Enable();
            Log.LogInfo("EnemySense loaded. 战术感知装置已就绪。");
        }
    }

    internal static class PluginInfo
    {
        public const string Guid = "com.wtf.enemysense";
        public const string Name = "EnemySense";
        public const string Version = "1.1.0";
    }

    /// <summary>战术感知装置的模板 ID，与服务器 mod 保持一致。</summary>
    internal static class SenseDevice
    {
        public const string TemplateId = "77a1c2d30000000000000001";
    }

    /// <summary>DBAL-PL 第 5 档是 IR 红外激光（肉眼不可见），0 基索引 = 4。</summary>
    internal static class SenseDeviceMode
    {
        public const int IrModeIndex = 4;
    }

    internal static class MarkerConfig
    {
        public static ConfigEntry<float> MaxDistance { get; private set; } = null!;
        public static ConfigEntry<float> Alpha { get; private set; } = null!;
        public static ConfigEntry<float> OutlineWidth { get; private set; } = null!;
        public static ConfigEntry<bool> DebugRenderers { get; private set; } = null!;

        public static ConfigEntry<Color> BearColor { get; private set; } = null!;
        public static ConfigEntry<Color> UsecColor { get; private set; } = null!;
        public static ConfigEntry<Color> ScavColor { get; private set; } = null!;
        public static ConfigEntry<Color> BossColor { get; private set; } = null!;
        public static ConfigEntry<Color> EliteColor { get; private set; } = null!;

        public static void Bind(ConfigFile config)
        {
            MaxDistance = config.Bind("EnemySense", "max_distance", 50f,
                new ConfigDescription("敌人高亮的最大距离（米）。", new AcceptableValueRange<float>(5f, 300f),
                    new ConfigurationManagerAttributes { DispName = "最大距离(米)" }));

            Alpha = config.Bind("EnemySense", "alpha", 0.10f,
                new ConfigDescription("高亮透明度（0=完全透明，1=完全不透明）。默认 0.10，想更淡往下调。", new AcceptableValueRange<float>(0.03f, 1f),
                    new ConfigurationManagerAttributes { DispName = "高亮透明度" }));

            OutlineWidth = config.Bind("EnemySense", "outline_width", 2f,
                new ConfigDescription("描边线宽（像素，按 1080p 等比缩放，越大轮廓越粗）。默认 2。", new AcceptableValueRange<float>(0.5f, 10f),
                    new ConfigurationManagerAttributes { DispName = "描边粗细" }));

            DebugRenderers = config.Bind("EnemySense", "debug_renderers", false,
                new ConfigDescription("调试开关：开启后把每个敌人身上所有渲染器的路径打印到日志，用于定位换模型 mod 的新网格位置。", null,
                    new ConfigurationManagerAttributes { DispName = "调试渲染器(诊断用)" }));

            BearColor = config.Bind("EnemySense", "bear_color", new Color(0.0f, 1.0f, 0.0f, 1f),
                new ConfigDescription("PMC-BEAR 阵营的高亮颜色。", null,
                    new ConfigurationManagerAttributes { DispName = "BEAR 颜色" }));

            UsecColor = config.Bind("EnemySense", "usec_color", new Color(0.2f, 0.5f, 1.0f, 1f),
                new ConfigDescription("PMC-USEC 阵营的高亮颜色。", null,
                    new ConfigurationManagerAttributes { DispName = "USEC 颜色" }));

            ScavColor = config.Bind("EnemySense", "scav_color", new Color(1.0f, 0.85f, 0.0f, 1f),
                new ConfigDescription("普通 Scav 的高亮颜色。", null,
                    new ConfigurationManagerAttributes { DispName = "普通Scav 颜色" }));

            BossColor = config.Bind("EnemySense", "boss_color", new Color(1.0f, 0.0f, 0.0f, 1f),
                new ConfigDescription("Boss 的高亮颜色。", null,
                    new ConfigurationManagerAttributes { DispName = "Boss 颜色" }));

            EliteColor = config.Bind("EnemySense", "elite_color", new Color(0.75f, 0.0f, 1.0f, 1f),
                new ConfigDescription("精英/Raider/Rogue/保镖的高亮颜色。", null,
                    new ConfigurationManagerAttributes { DispName = "精英颜色" }));
        }

        private sealed class ConfigurationManagerAttributes
        {
            public string DispName = "";
        }
    }

    /// <summary>
    /// COD 式敌人高亮：用 CommandBuffer 把敌人身体网格用半透明纯色重新绘制一遍。
    /// DrawRenderer 走正常 3D 渲染管线，深度测试自动遮挡墙后的敌人。
    /// </summary>
    public class EnemySenseBehaviour : MonoBehaviour
    {
        public EnemySenseBehaviour(IntPtr pointer) : base(pointer) { }

        private GameWorld _world = null!;
        private Player _player = null!;
        private float _nextScan;

        // 每台目标摄像机一个独立的 CommandBuffer（Unity 不允许同一个 buffer 挂多台摄像机）
        private readonly Dictionary<Camera, CommandBuffer> _cmdByCamera = new();
        private readonly List<Camera> _targetCameras = new();

        // 分类材质缓存：key = 颜色字符串，避免每帧 new Material
        private readonly Dictionary<Color, Material> _materials = new();
        // 描边材质缓存：key = 颜色，每个分类色一个描边材质（LootOutline 的 Hidden/FusionOutline/Hull 描边 shader）
        private readonly Dictionary<Color, Material> _outlineMaterials = new();
        private readonly List<Renderer> _renderers = new();

        private Shader _outlineShader = null!;
        private bool _outlineShaderChecked;

        private void Awake()
        {
            _world = GetComponent<GameWorld>();
            _player = _world.MainPlayer;
        }

        private void Update()
        {
            if (_world == null || _player == null) return;

            // 轻量节奏：仅每 0.25 秒重建一次高亮，同时每帧读取设备开关（见 RebuildCommandBuffer 前的检测）
            if (Time.unscaledTime < _nextScan) return;
            _nextScan = Time.unscaledTime + 0.25f;

            RebuildCommandBuffers();
        }

        /// <summary>
        /// 收集所有需要挂高亮的摄像机：
        /// 1. 主摄像机（Camera.main，即 FPS Camera，正常视角）。
        /// 2. 瞄准镜摄像机（GameObject 名 "BaseOpticCamera"，开镜时的 PiP 画中画画面）。
        /// 塔科夫开镜时镜内画面由独立的 OpticCamera 渲染，必须单独挂 CommandBuffer，
        /// 否则开镜后镜内敌人不发光。
        /// </summary>
        private void CollectTargetCameras()
        {
            _targetCameras.Clear();

            Camera main = Camera.main;
            if (main != null)
                _targetCameras.Add(main);

            try
            {
                var all = Camera.allCameras;
                if (all != null)
                {
                    foreach (var c in all)
                    {
                        if (c == null) continue;
                        if (c == main) continue;
                        // 瞄准镜摄像机：名字含 "Optic"（如 "BaseOpticCamera"）
                        if (c.name.IndexOf("Optic", StringComparison.OrdinalIgnoreCase) >= 0)
                            _targetCameras.Add(c);
                    }
                }
            }
            catch (Exception e)
            {
                EnemySensePlugin.Logger.LogWarning($"扫描瞄准镜摄像机失败: {e.Message}");
            }
        }

        /// <summary>
        /// 判断玩家是否装备并开启了「战术感知装置」。
        /// 只读取 LightComponent.IsActive 状态，完全不关心是哪个按键触发的。
        /// 同时把装置的发光模式锁定在第 5 档（IR 红外激光，肉眼不可见），
        /// 这样无论玩家怎么连按开关，都只会停在 IR 档，不会切到可见激光/照明灯。
        /// </summary>
        private bool IsSenseDeviceActive()
        {
            try
            {
                var items = _player.Inventory.GetAllItemByTemplate(SenseDevice.TemplateId);
                if (items == null) return false;

                bool active = false;
                foreach (var item in items)
                {
                    if (item == null) continue;
                    if (!item.TryGetItemComponent<LightComponent>(out var light) || light == null)
                        continue;

                    // 锁定在 IR 激光档（DBAL-PL 第 5 档，0 基索引 = 4）
                    if (light.SelectedMode != SenseDeviceMode.IrModeIndex)
                    {
                        try { light.SelectedMode = SenseDeviceMode.IrModeIndex; }
                        catch { /* 忽略写失败，不影响高亮 */ }
                    }

                    if (light.IsActive)
                        active = true;
                }
                return active;
            }
            catch (Exception e)
            {
                EnemySensePlugin.Logger.LogWarning($"检测感知装置失败: {e.Message}");
            }
            return false;
        }

        private void RebuildCommandBuffers()
        {
            CollectTargetCameras();

            bool active = IsSenseDeviceActive();

            // 1. 移除并清理已经不在目标列表里的摄像机的 buffer
            var stale = new List<Camera>();
            foreach (var kv in _cmdByCamera)
            {
                if (!_targetCameras.Contains(kv.Key))
                    stale.Add(kv.Key);
            }
            foreach (var cam in stale)
            {
                try { cam.RemoveCommandBuffer(CameraEvent.AfterForwardOpaque, _cmdByCamera[cam]); }
                catch { }
                _cmdByCamera[cam]?.Dispose();
                _cmdByCamera.Remove(cam);
            }

            // 2. 为每台目标摄像机准备/更新 buffer
            foreach (var cam in _targetCameras)
            {
                if (cam == null) continue;

                if (!_cmdByCamera.TryGetValue(cam, out var cmd) || cmd == null)
                {
                    cmd = new CommandBuffer();
                    cmd.name = "EnemyHighlight";
                    _cmdByCamera[cam] = cmd;
                }

                // 先移除旧的，避免叠加
                cam.RemoveCommandBuffer(CameraEvent.AfterForwardOpaque, cmd);

                // 装备关闭 -> 清空并跳过（不发光）
                if (!active)
                {
                    cmd.Clear();
                    continue;
                }

                cmd.Clear();
                FillCommandBuffer(cmd);
                cam.AddCommandBuffer(CameraEvent.AfterForwardOpaque, cmd);
            }
        }

        private void FillCommandBuffer(CommandBuffer cmd)
        {
            float maxDist = MarkerConfig.MaxDistance.Value;
            Vector3 playerPos = _player.Transform.position;
            float alpha = MarkerConfig.Alpha.Value;

            foreach (Player enemy in _world.AllPlayersEverExisted)
            {
                if (enemy == null || enemy == _player) continue;
                if (!enemy.HealthController.IsAlive) continue;

                Vector3 toEnemy = enemy.Transform.position - playerPos;
                float planarSqr = toEnemy.x * toEnemy.x + toEnemy.z * toEnemy.z;
                if (planarSqr > maxDist * maxDist)
                    continue;

                Color color = ClassifyColor(enemy);
                color.a = alpha;

                Material mat = GetMaterial(color);
                Material outlineMat = GetOutlineMaterial(color);

                CollectRenderers(enemy, _renderers);
                foreach (var r in _renderers)
                {
                    if (r == null) continue;
                    // 先画半透明染色（整体高亮），再画描边（沿轮廓线），两层叠加
                    DrawAllSubmeshes(cmd, r, mat);
                    if (outlineMat != null)
                        DrawOutlineSubmeshes(cmd, r, outlineMat);
                }
                _renderers.Clear();
            }
        }

        /// <summary>
        /// 把一个 Renderer 的所有「需要高亮」的子网格逐个绘制。
        /// 之前只画 submesh 0，导致 GFL2/少前2 这类换模型 mod（按 slot 拆分的多子网格身体）
        /// 只高亮出其中一块（例如只有腿）。这里遍历全部 submesh，
        /// 并跳过眼睛反光(EyeBlend/glint)、阴影代理(ShadowProxy)等不该发光的子网格。
        /// </summary>
        private void DrawAllSubmeshes(CommandBuffer cmd, Renderer r, Material mat)
        {
            var smr = r as SkinnedMeshRenderer;
            Mesh mesh = smr != null ? smr.sharedMesh : null;
            if (mesh == null && r is MeshRenderer mr)
            {
                var filter = r.GetComponent<MeshFilter>();
                mesh = filter != null ? filter.sharedMesh : null;
            }
            if (mesh == null)
            {
                // 拿不到 mesh（静态 batching 等），退回只画 submesh 0
                cmd.DrawRenderer(r, mat, 0, 0);
                return;
            }

            int subCount = mesh.subMeshCount;
            if (subCount <= 0)
            {
                cmd.DrawRenderer(r, mat, 0, 0);
                return;
            }

            Material[] mats = r.sharedMaterials;
            for (int sub = 0; sub < subCount; sub++)
            {
                // 跳过眼睛/反光/阴影代理子网格，避免把眼白、高光、影子也涂成实色
                Material m = (mats != null && sub < mats.Length) ? mats[sub] : null;
                if (m != null)
                {
                    string mName = m.name ?? string.Empty;
                    string sName = m.shader != null ? m.shader.name : string.Empty;
                    if (sName.IndexOf("EyeBlend", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        mName.IndexOf("eyeblend", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        mName.IndexOf("glint", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        mName.IndexOf("ShadowProxy", StringComparison.OrdinalIgnoreCase) >= 0)
                        continue;
                }
                cmd.DrawRenderer(r, mat, sub, 0);
            }
        }

        private void CollectRenderers(Player enemy, List<Renderer> output)
        {
            output.Clear();
            try
            {
                // 从「整个 Player 根节点」往下收集所有 Renderer。
                var renderers = enemy.transform.GetComponentsInChildren<Renderer>(true);
                if (renderers == null || renderers.Length == 0) return;

                // 「少前2 角色衣柜(GFL2 Character Wardrobe / Gfl2.Destroyer)」等换模型 mod 的约定：
                // 它们把新模型挂在原版部位节点下、名字以 "Wardrobe " 开头的子节点上，
                // 原版网格则用「非 forceRenderingOff」的方式隐藏（换 mesh / 换材质 / scale=0 等），
                // 所以 forceRenderingOff 过滤对它们无效，反而会把原版网格一起画出来，导致高亮与模型分离。
                // 因此：只要发现存在 "Wardrobe " 前缀的渲染器，就只画这些新模型，彻底跳过原版网格。

                List<Renderer> wardrobe = null!;
                foreach (var r in renderers)
                {
                    if (r == null) continue;
                    if (r.name.StartsWith("Wardrobe ", StringComparison.Ordinal))
                    {
                        (wardrobe ??= new List<Renderer>()).Add(r);
                    }
                }

                if (wardrobe != null && wardrobe.Count > 0)
                {
                    // 存在少前替换模型：只收集 Wardrobe 渲染器
                    foreach (var r in wardrobe)
                        if (r.enabled && !r.forceRenderingOff) output.Add(r);
                    return;
                }

                // 没有替换模型：退回收集所有正常渲染的原版网格
                foreach (var r in renderers)
                {
                    if (r == null) continue;
                    if (r.forceRenderingOff) continue;
                    if (!r.enabled) continue;
                    output.Add(r);
                }
            }
            catch (Exception e)
            {
                EnemySensePlugin.Logger.LogWarning($"收集敌人渲染器失败: {e.Message}");
            }
        }

        private Material GetMaterial(Color color)
        {
            if (!_materials.TryGetValue(color, out var mat))
            {
                var shader = Shader.Find("Sprites/Default");
                mat = new Material(shader);
                mat.color = color;
                _materials[color] = mat;
            }
            return mat;
        }

        /// <summary>
        /// 取描边材质。复用 LootOutline（融合描边 mod）打包的 assetbundle 里的
        /// "Hidden/FusionOutline/Hull" shader（顶点法线膨胀 + 背面渲染的经典 Inverted Hull 描边）。
        /// 塔科夫是 IL2CPP，自定义 shader 无法运行时编译，只能从 assetbundle 加载，所以这里借用
        /// 现成的 LootOutline.bundle。找不到 bundle 或 shader 时返回 null，描边 pass 自动跳过
        /// （退化为纯染色，不影响主功能）。
        /// </summary>
        private Material GetOutlineMaterial(Color color)
        {
            if (!_outlineShaderChecked)
            {
                _outlineShaderChecked = true;
                _outlineShader = LoadOutlineShader();
                if (_outlineShader == null)
                {
                    EnemySensePlugin.Logger.LogWarning("未能加载描边 shader（LootOutline.bundle 不存在或缺少 Hull shader），描边功能关闭，仅保留染色高亮。");
                }
            }
            if (_outlineShader == null) return null;

            // 描边颜色：复用分类色，但去掉透明、提亮，让轮廓更醒目
            Color outlineColor = color;
            outlineColor.a = 1f;

            if (!_outlineMaterials.TryGetValue(outlineColor, out var mat))
            {
                mat = new Material(_outlineShader);
                mat.SetColor("_Color", outlineColor);
                mat.SetFloat("_Intensity", 1f);
                // LootOutline Hull shader 依赖 stencil 参数；_StencilComp=8(Always) 表示无条件通过，
                // 保证描边能画出来（否则默认 stencil 状态会把描边全部裁掉）。
                mat.SetFloat("_StencilMask", 0f);
                mat.SetFloat("_StencilComp", 8f);
                mat.SetFloat("_StencilWrite", 3f);
                _outlineMaterials[outlineColor] = mat;
            }

            // 每帧应用最新线宽，配置滑块改动即时生效（LootOutline 用 _WidthPx 像素宽度）
            mat.SetFloat("_WidthPx", MarkerConfig.OutlineWidth.Value);
            return mat;
        }

        /// <summary>
        /// 从 LootOutline 的 assetbundle 加载 Hull 描边 shader。
        /// bundle 查找路径与 LootOutline 一致：优先 DLL 同目录，其次 BepInEx/plugins/LootOutline。
        /// </summary>
        private static Shader LoadOutlineShader()
        {
            try
            {
                // EnemySense.dll 位于 BepInEx/plugins/EnemySense/，LootOutline.bundle 位于 BepInEx/plugins/LootOutline/
                string dir = Path.GetDirectoryName(typeof(EnemySenseBehaviour).Assembly.Location) ?? string.Empty;
                string pluginsDir = Path.GetDirectoryName(dir) ?? string.Empty; // 上溯到 plugins 目录

                string[] candidates =
                {
                    Path.Combine(dir, "LootOutline.bundle"),                       // EnemySense 自带（推荐，自包含）
                    Path.Combine(pluginsDir, "LootOutline", "LootOutline.bundle"), // 若用户装了 LootOutline mod
                    Path.Combine(dir, "LootOutline", "LootOutline.bundle"),
                    Path.Combine(pluginsDir, "FusionOutline", "fusionoutline.bundle")
                };

                foreach (var path in candidates)
                {
                    if (!File.Exists(path)) continue;

                    var bundle = AssetBundle.LoadFromFile(path);
                    if (bundle == null) continue;

                    var all = bundle.LoadAllAssets();
                    if (all != null)
                    {
                        foreach (var obj in all)
                        {
                            if (obj == null) continue;
                            var s = obj.TryCast<Shader>();
                            if (s == null) continue;
                            if (s.name == "Hidden/FusionOutline/Hull")
                            {
                                EnemySensePlugin.Logger.LogInfo($"描边 shader 已加载: {path}");
                                return s;
                            }
                        }
                    }
                }
            }
            catch (Exception e)
            {
                EnemySensePlugin.Logger.LogWarning($"加载描边 shader 异常: {e.Message}");
            }
            return null;
        }

        /// <summary>
        /// 与 DrawAllSubmeshes 同源的描边绘制：遍历所有子网格并跳过眼睛反光/阴影代理，
        /// 只对需要描边的子网格用描边材质再画一遍。描边 shader 走背面渲染（Cull Front），
        /// 深度测试自动遮挡墙后敌人。
        /// </summary>
        private void DrawOutlineSubmeshes(CommandBuffer cmd, Renderer r, Material outlineMat)
        {
            var smr = r as SkinnedMeshRenderer;
            Mesh mesh = smr != null ? smr.sharedMesh : null;
            if (mesh == null && r is MeshRenderer mr)
            {
                var filter = r.GetComponent<MeshFilter>();
                mesh = filter != null ? filter.sharedMesh : null;
            }
            if (mesh == null)
            {
                cmd.DrawRenderer(r, outlineMat, 0, 0);
                return;
            }

            int subCount = mesh.subMeshCount;
            if (subCount <= 0)
            {
                cmd.DrawRenderer(r, outlineMat, 0, 0);
                return;
            }

            Material[] mats = r.sharedMaterials;
            for (int sub = 0; sub < subCount; sub++)
            {
                Material m = (mats != null && sub < mats.Length) ? mats[sub] : null;
                if (m != null)
                {
                    string mName = m.name ?? string.Empty;
                    string sName = m.shader != null ? m.shader.name : string.Empty;
                    if (sName.IndexOf("EyeBlend", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        mName.IndexOf("eyeblend", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        mName.IndexOf("glint", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        mName.IndexOf("ShadowProxy", StringComparison.OrdinalIgnoreCase) >= 0)
                        continue;
                }
                cmd.DrawRenderer(r, outlineMat, sub, 0);
            }
        }

        private Color ClassifyColor(Player enemy)
        {
            try
            {
                var side = enemy.Profile.Info.Side;
                if (side == EPlayerSide.Bear)
                    return MarkerConfig.BearColor.Value;
                if (side == EPlayerSide.Usec)
                    return MarkerConfig.UsecColor.Value;

                var role = enemy.Profile.Info.Settings.Role;
                string roleName = role.ToString();

                if (roleName.StartsWith("boss", StringComparison.OrdinalIgnoreCase))
                    return MarkerConfig.BossColor.Value;

                if (roleName.StartsWith("follower", StringComparison.OrdinalIgnoreCase) ||
                    roleName.StartsWith("pmcBot", StringComparison.OrdinalIgnoreCase) ||
                    roleName.StartsWith("exUsec", StringComparison.OrdinalIgnoreCase) ||
                    roleName.StartsWith("sectant", StringComparison.OrdinalIgnoreCase) ||
                    roleName.StartsWith("arena", StringComparison.OrdinalIgnoreCase))
                    return MarkerConfig.EliteColor.Value;

                if (roleName.StartsWith("assault", StringComparison.OrdinalIgnoreCase) ||
                    roleName.StartsWith("marksman", StringComparison.OrdinalIgnoreCase) ||
                    roleName.StartsWith("cursedAssault", StringComparison.OrdinalIgnoreCase) ||
                    roleName.StartsWith("crazyAssault", StringComparison.OrdinalIgnoreCase))
                    return MarkerConfig.ScavColor.Value;

                return MarkerConfig.EliteColor.Value;
            }
            catch (Exception e)
            {
                EnemySensePlugin.Logger.LogWarning($"分类敌人失败: {e.Message}");
                return MarkerConfig.ScavColor.Value;
            }
        }

        private void OnDestroy()
        {
            foreach (var kv in _cmdByCamera)
            {
                try { kv.Key.RemoveCommandBuffer(CameraEvent.AfterForwardOpaque, kv.Value); }
                catch { }
                kv.Value?.Dispose();
            }
            _cmdByCamera.Clear();
            _targetCameras.Clear();
            foreach (var m in _materials.Values)
                UnityEngine.Object.Destroy(m);
            _materials.Clear();
            foreach (var m in _outlineMaterials.Values)
                UnityEngine.Object.Destroy(m);
            _outlineMaterials.Clear();
        }
    }

    internal class GameStartPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod() =>
            typeof(GameWorld).GetMethod(nameof(GameWorld.OnGameStarted), Type.EmptyTypes)!;

        [PatchPostfix]
        private static void Postfix(GameWorld __instance)
        {
            if (__instance.GetComponent(typeof(EnemySenseBehaviour)) != null)
                return;

            EnemySensePlugin.Logger.LogInfo("战局开始，挂载敌人高亮。");
            __instance.gameObject.AddComponent(typeof(EnemySenseBehaviour));
        }
    }
}
