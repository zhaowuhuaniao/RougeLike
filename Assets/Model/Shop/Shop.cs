using System;
using System.Collections.Generic;
using Rougelike.Core.Json;

namespace Rougelike.Model
{
    /// <summary>一条商店报价：id、显示 key、价格与治疗量；由 Shop 构建并只读展示。</summary>
    public sealed class ShopOffer
    {
        public string Id;
        public string NameKey;
        public int Price;
        public int Heal;
    }

    /// <summary>
    /// 关卡之间的商店。价格与效果由 CombatSession 构建的 offer 列表数据驱动；
    /// 购买消耗局内金币（绝不消耗局外金币），并治疗蛇头。
    /// </summary>
    public sealed class Shop
    {
        public const int HealSmallPrice = 10;
        public const int HealSmallAmount = 5;
        public const int HealLargePrice = 18;
        public const int HealLargeAmount = 10;

        private readonly List<ShopOffer> _offers = new List<ShopOffer>();

        public IReadOnlyList<ShopOffer> Offers => _offers;

        /// <summary>构建默认的两种治疗报价；价格与治疗量都是固定常量。</summary>
        public static Shop CreateDefault()
        {
            var shop = new Shop();
            shop._offers.Add(new ShopOffer { Id = "heal_small", NameKey = "shop.heal_small", Price = HealSmallPrice, Heal = HealSmallAmount });
            shop._offers.Add(new ShopOffer { Id = "heal_large", NameKey = "shop.heal_large", Price = HealLargePrice, Heal = HealLargeAmount });
            return shop;
        }

        /// <summary>按 id 找报价；找不到返回 null。</summary>
        public ShopOffer Find(string id)
        {
            foreach (var offer in _offers)
                if (offer.Id == id) return offer;
            return null;
        }

        /// <summary>
        /// 购买一条报价：依次检查报价存在、金币足够、局内状态可用；
        /// 全部通过才扣钱并治疗，失败时不产生任何副作用。
        /// </summary>
        public bool TryBuy(string id, RunState run, RunStats stats, out string error)
        {
            error = null;
            var offer = Find(id);
            if (offer == null)
            {
                error = $"unknown offer '{id}'";
                return false;
            }
            if (stats == null || stats.RunGold < offer.Price)
            {
                error = $"{offer.Id} costs {offer.Price}, have {stats?.RunGold ?? 0}";
                return false;
            }
            if (run == null)
            {
                error = "no active run";
                return false;
            }

            // 先校验再扣钱：走到这里前面的检查都已通过，失败路径不会产生副作用。
            // 局内金币同时写回 RunState，保证下一关的 RunCarry 带走的是花掉之后的值。
            stats.RunGold -= offer.Price;
            run.RunGold = stats.RunGold;
            run.Player.Heal(offer.Heal);
            return true;
        }

        /// <summary>把报价列表序列化成调试接口与覆盖层共用的 JSON。</summary>
        public JsonObject ToJson()
        {
            var array = new JsonArray();
            foreach (var offer in _offers)
                array.Add(new JsonObject
                {
                    ["id"] = offer.Id,
                    ["nameKey"] = offer.NameKey,
                    ["price"] = offer.Price,
                    ["heal"] = offer.Heal
                });
            return new JsonObject { ["offers"] = array };
        }
    }
}
