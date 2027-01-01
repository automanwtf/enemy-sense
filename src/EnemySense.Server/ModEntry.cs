using SPTarkov.Common.Models.Logging;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Enums;
using SPTarkov.Server.Core.Models.Spt.Mod;
using SPTarkov.Server.Core.Models.Spt.Tables;
using SPTarkov.Server.Core.Services.Modding.Custom;
using SPTarkov.Server.Core.Utils.Json;
using SPTarkov.DI.Annotations;

namespace EnemySense;

/// <summary>
/// 战术感知装置的公共常量与物品注入逻辑。
/// </summary>
public static class EnemySenseDef
{
    // 新物品 ID（固定，客户端靠它识别）
    public const string ItemId = "77a1c2d30000000000000001";

    // 模板：Steiner DBAL-PL 战术装置（第 5 档是 IR 红外激光，肉眼不可见）
    public const string SourceTemplate = "5d2369418abbc306c62e0c80";

    // 父类：战术装置
    public const string TacticalDeviceParent = "55818b164bdc2ddc698b456c";

    // 商人：Skier
    public const string SkierId = "58330581ace78e27b8b10cee";

    // 价格：20 万卢布
    public const double Price = 200000.0;
}

/// <summary>
/// 物品注入：必须在 profile 加载前（OnLoadOrder.Preload 阶段）执行。
/// 克隆 DBAL-PL 成「战术感知装置」，默认锁定在第 5 档 IR 红外激光（肉眼不可见），只保留开关状态。
/// </summary>
[Injectable(InjectionType.Transient, OnLoadOrder.Preload + 1)]
public class EnemySenseItems(ISptLogger<EnemySenseItems> logger, CustomItemService customItems, TemplateTable templateTable)
    : IOnLoad
{
    public Task OnLoadAsync(CancellationToken cancellationToken)
    {
        var result = customItems.CreateItemFromClone(new NewItemFromCloneDetails
        {
            ItemTplToClone = new MongoId(EnemySenseDef.SourceTemplate),
            NewId = new MongoId(EnemySenseDef.ItemId),
            ParentId = new MongoId(EnemySenseDef.TacticalDeviceParent),
            NewItemName = "tactical_sense_device",
            HandbookParentId = "5b5f6fa186f77409407a7eb7", // 武器/装备 handbook 分类
            HandbookPriceRoubles = EnemySenseDef.Price,
            AddToHandbook = true,
            AddToFleaPriceDb = false,   // 不上跳蚤，避免污染
            AddToWeaponShelf = false,
            OverrideProperties = new TemplateItemProperties
            {
                Name = "战术感知装置",
                ShortName = "感知装置",
                Description = "基于 DBAL-PL 改装的特种战术装置。开启后，视野内敌方的轮廓会被高亮标注（墙后目标自动隐藏）。",
                BackgroundColor = "violet",
                CanSellOnRagfair = false
            },
            Locales = new Dictionary<string, LocaleDetails>
            {
                ["en"] = new LocaleDetails
                {
                    Name = "Tactical Sense Device",
                    ShortName = "Sense Device",
                    Description = "A special tactical device based on DBAL-PL. When active, enemy silhouettes in view are highlighted (occluded targets stay hidden)."
                }
            }
        });

        if (!result.Success)
        {
            logger.Error("EnemySense: 物品创建失败: " + string.Join("; ", result.Errors ?? new List<string>()));
            return Task.CompletedTask;
        }

        logger.Info($"EnemySense: 物品「战术感知装置」已创建，ID={EnemySenseDef.ItemId}");

        // 关键补丁：克隆会产生新 ID，但游戏里所有「能装 DBAL-PL」的导轨/头盔槽，
        // 其 Filter 白名单里写的还是 DBAL-PL 的原 ID（5d2369418abbc306c62e0c80）。
        // 若不把新 ID 追加进这些白名单，装置会显示「物品不兼容」、装不到任何导轨上。
        PatchSlotCompatibility();

        return Task.CompletedTask;
    }

    /// <summary>
    /// 遍历整个 items 表，把所有「Filter 白名单原本包含 DBAL-PL」的槽位，
    /// 追加本装置的新 ID，使装置能装到所有原本能装 DBAL-PL 的导轨/头盔附件槽。
    /// </summary>
    private void PatchSlotCompatibility()
    {
        var sourceId = new MongoId(EnemySenseDef.SourceTemplate);
        var newId = new MongoId(EnemySenseDef.ItemId);
        int patchedSlots = 0;

        foreach (var (_, templateItem) in templateTable.Items)
        {
            var slots = templateItem.Properties?.Slots;
            if (slots == null) continue;

            foreach (var slot in slots)
            {
                var filters = slot.Properties?.Filters;
                if (filters == null) continue;

                foreach (var filter in filters)
                {
                    if (filter.Filter == null) continue;
                    if (!filter.Filter.Contains(sourceId)) continue;

                    filter.Filter.Add(newId);
                    patchedSlots++;
                }
            }
        }

        logger.Info($"EnemySense: 槽位兼容补丁完成，共 {patchedSlots} 个槽位现在可安装「战术感知装置」");
    }
}

/// <summary>
/// 商人上架：必须在物品注入之后、TraderRegistration 阶段执行。
/// </summary>
[Injectable(InjectionType.Singleton, OnLoadOrder.TraderRegistration + 30)]
public class EnemySenseTraderAssort(ISptLogger<EnemySenseTraderAssort> logger, TradersTable tradersTable)
    : IOnLoad
{
    public Task OnLoadAsync(CancellationToken cancellationToken)
    {
        if (!tradersTable.TryGetValue(new MongoId(EnemySenseDef.SkierId), out var skier) || skier.Assort == null)
        {
            logger.Error("EnemySense: 未找到 Skier 或其 Assort，物品未上架");
            return Task.CompletedTask;
        }

        var itemId = new MongoId();
        skier.Assort.Items.Add(new Item
        {
            Id = itemId,
            Template = new MongoId(EnemySenseDef.ItemId),
            ParentId = "hideout",
            SlotId = "hideout",
            Upd = new Upd
            {
                StackObjectsCount = 9999999.0,
                UnlimitedCount = true
            }
        });

        skier.Assort.BarterScheme[itemId] = new List<List<BarterScheme>>
        {
            new List<BarterScheme>
            {
                new BarterScheme
                {
                    Count = EnemySenseDef.Price,
                    Template = ItemTpl.MONEY_ROUBLES
                }
            }
        };
        skier.Assort.LoyalLevelItems[itemId] = 1;

        logger.Info($"EnemySense: 物品已上架 Skier，价格 {EnemySenseDef.Price} 卢布，忠诚度 1");
        return Task.CompletedTask;
    }
}
