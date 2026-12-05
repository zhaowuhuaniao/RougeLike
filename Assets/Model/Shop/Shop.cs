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
    /// Between-level shop. Prices and effects are data-driven through the offer list that
    /// CombatSession builds; buying spends run gold (never meta gold) and heals the head.
    /// </summary>
    public sealed class Shop
    {
        private readonly List<ShopOffer> _offers = new List<ShopOffer>();

        public IReadOnlyList<ShopOffer> Offers => _offers;

        public static Shop CreateDefault()
        {
            var shop = new Shop();
            shop._offers.Add(new ShopOffer { Id = "heal_small", NameKey = "shop.heal_small", Price = 10, Heal = 5 });
            shop._offers.Add(new ShopOffer { Id = "heal_large", NameKey = "shop.heal_large", Price = 18, Heal = 10 });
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
