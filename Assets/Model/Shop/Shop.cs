using System;
using System.Collections.Generic;
using Rougelike.Core.Json;

namespace Rougelike.Model
{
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

        public static Shop CreateDefault()
        {
            var shop = new Shop();
            shop._offers.Add(new ShopOffer { Id = "heal_small", NameKey = "shop.heal_small", Price = HealSmallPrice, Heal = HealSmallAmount });
            shop._offers.Add(new ShopOffer { Id = "heal_large", NameKey = "shop.heal_large", Price = HealLargePrice, Heal = HealLargeAmount });
            return shop;
        }

        public ShopOffer Find(string id)
        {
            foreach (var offer in _offers)
                if (offer.Id == id) return offer;
            return null;
        }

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

            stats.RunGold -= offer.Price;
            run.Player.Heal(offer.Heal);
            return true;
        }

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
