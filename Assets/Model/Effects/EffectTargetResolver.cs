using System;
using System.Collections.Generic;

namespace Rougelike.Model
{
    /// <summary>
    /// 把 <see cref="EffectTarget"/> 解析成实际角色。所有 Handler 共用这一份规则，
    /// 避免“随机敌人”之类的语义在多个 Handler 里各写一遍。
    /// </summary>
    internal static class EffectTargetResolver
    {
        /// <summary>按效果的目标类型产出角色；没有合法目标时返回空序列（不是错误）。</summary>
        public static IEnumerable<Actor> Resolve(EffectDef effect, EffectContext context)
        {
            if (effect == null || context == null) yield break;
            switch (effect.Target)
            {
                case EffectTarget.Self:
                {
                    // 道具/武器的拥有者优先；没有来源时退回主目标或玩家。
                    var actor = context.Source ?? context.Target ?? context.Run?.Player;
                    if (actor != null) yield return actor;
                    break;
                }
                case EffectTarget.TriggerSource:
                {
                    var actor = context.Source ?? context.Target;
                    if (actor != null) yield return actor;
                    break;
                }
                case EffectTarget.Target:
                {
                    var actor = context.Target ?? context.Source;
                    if (actor != null) yield return actor;
                    break;
                }
                case EffectTarget.AllEnemies:
                {
                    if (context.Run == null) break;
                    foreach (var enemy in context.Run.AliveEnemies) yield return enemy;
                    break;
                }
                case EffectTarget.RandomEnemy:
                {
                    if (context.Run == null) break;
                    if (context.Random == null)
                        throw new EffectException(
                            $"effect '{Describe(effect)}' targets a random enemy but EffectContext.Random is null");
                    var enemies = new List<Actor>();
                    foreach (var enemy in context.Run.AliveEnemies) enemies.Add(enemy);
                    if (enemies.Count > 0) yield return enemies[context.Random.Next(enemies.Count)];
                    break;
                }
                case EffectTarget.Cell:
                {
                    if (context.Run == null || !context.Cell.HasValue) break;
                    var actor = context.Run.ActorAt(context.Cell.Value);
                    if (actor != null) yield return actor;
                    break;
                }
                default:
                    throw new EffectException($"effect '{Describe(effect)}' has an unknown target {(int)effect.Target}");
            }
        }

        /// <summary>错误信息里用 id，没有 id 时退回类型名。</summary>
        public static string Describe(EffectDef effect)
        {
            if (effect == null) return "<null>";
            return string.IsNullOrEmpty(effect.Id) ? effect.Type : effect.Id;
        }
    }
}
