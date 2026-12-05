using System.Text;
using Rougelike.Core.I18n;
using Rougelike.Model;

namespace Rougelike.Screens
{
    /// <summary>Builds the shop / meta overlay text once, for both the game and --shot.</summary>
    public static class OverlayText
    {
        public static string Shop(Shop shop, RunStats stats, Localization localization)
        {
            var sb = new StringBuilder();
            sb.Append(localization.T("ui.shop.title")).Append('\n');
            var index = 1;
            foreach (var offer in shop.Offers)
            {
                sb.Append(index++).Append(") ")
                  .Append(localization.T("ui.shop.line", localization.T(offer.NameKey), offer.Price, offer.Heal))
                  .Append('\n');
            }
            sb.Append(localization.T("ui.shop.hint", stats?.RunGold ?? 0));
            return sb.ToString();
        }

public static string Ending(string endingKey, RunStats stats, RunSettlement settlement, Localization localization)
        {
            var sb = new StringBuilder();
            sb.Append(localization.T("ui.ending.title")).Append('\n');
            sb.Append(localization.T(endingKey ?? "ending.b")).Append('\n');
            sb.Append(localization.T("ui.ending.score", settlement?.Score ?? 0, settlement?.MetaGold ?? 0)).Append('\n');
            sb.Append(localization.T("ui.ending.stats", stats?.Kills ?? 0, stats?.LevelsCleared ?? 0)).Append('\n');
            sb.Append(localization.T("ui.ending.hint"));
            return sb.ToString();
        }

        public static string Meta(MetaProgression meta, ProgressionConfig progression, Localization localization)
        {
            var sb = new StringBuilder();
            sb.Append(localization.T("ui.meta.title")).Append('\n');
            foreach (var upgrade in progression.Upgrades)
            {
                var level = meta.LevelOf(upgrade.Id);
                var price = level < upgrade.MaxLevel ? upgrade.Prices[level] : 0;
                sb.Append(localization.T("ui.meta.line", upgrade.Id, level, upgrade.MaxLevel, price)).Append('\n');
            }
            sb.Append(localization.T("ui.meta.gold", meta.MetaGold));
            return sb.ToString();
        }
    }
}
