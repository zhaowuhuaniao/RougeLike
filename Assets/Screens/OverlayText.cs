using System.Text;
using Rougelike.Core.I18n;
using Rougelike.Model;

namespace Rougelike.Screens
{
    /// <summary>一次性构建商店 / 局外覆盖层文本，供游戏内与 --shot 共用。</summary>
    public static class OverlayText
    {
        /// <summary>
        /// 把商店标题、每条报价与金币提示拼成多行文本，供覆盖层与 --shot 共用。
        /// </summary>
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

        /// <summary>
        /// 拼出结局标题、结局文案、得分/金币与本局统计。
        /// </summary>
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

        /// <summary>
        /// 拼出局外成长标题、每项升级的等级/上限/价格与金币余额。
        /// </summary>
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
