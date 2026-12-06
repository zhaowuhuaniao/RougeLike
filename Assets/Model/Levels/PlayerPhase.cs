using System;

namespace Rougelike.Model
{
    public sealed partial class TurnEngine
    {
        /// <summary>
        /// 玩家阶段：执行本回合的移动/撞击/拾取，扣行动点并记录移动事件；
        /// 行动点耗尽时立刻让武器自动开火、推进玩家子弹。返回本阶段结果，
        /// 由 Move 据此决定是否继续跑怪物/环境/结算阶段。
        /// </summary>
        private PlayerPhaseResult RunPlayerPhase(Direction direction)
        {
            var from = _run.Player.Position;
            var action = TryPlayerAction(direction);
            if (action.Moved || action.Attacked) _run.ConsumeAction();
            // 玩家移动放在玩家动作之后记录，事件顺序仍是“先发生先记录”。
            if (action.Moved) Emit(CombatEvent.Move(_run.Player.Id, from, _run.Player.Position));

            // 行动点用尽才结算：香蕉回合里第一步不结算，第二步才结算。
            var resolved = (action.Moved || action.Attacked) && _run.ActionsLeft <= 0;
            var shotsFired = 0;
            if (resolved)
            {
                shotsFired = FirePlayerWeapon();
                AdvancePlayerBullets();
            }
            return new PlayerPhaseResult(action.Moved, action.Attacked, action.Killed, action.Damage,
                shotsFired, resolved);
        }

        /// <summary>等待（跳过玩家阶段）：记录 Wait、清空剩余行动点，再让武器开火并推进玩家子弹。</summary>
        private PlayerPhaseResult RunPlayerPhase()
        {
            Emit(CombatEvent.Wait(_run.Player.Id));
            while (_run.ActionsLeft > 0) _run.ConsumeAction();
            var shotsFired = FirePlayerWeapon();
            AdvancePlayerBullets();
            return new PlayerPhaseResult(false, false, false, 0, shotsFired, true);
        }

        /// <summary>玩家的移动 / 撞击 / 拾取；返回本回合玩家动作的结果。</summary>
        private (bool Moved, bool Attacked, bool Killed, int Damage) TryPlayerAction(Direction direction)
        {
            // 先转头再判定动作：撞墙与攻击都不移动，但蛇头必须朝向按下的方向。
            _run.Player.Face(direction);
            var target = _run.Player.Position + direction.Delta();
            if (_run.Board.IsWall(target)) return (false, false, false, 0);

            var enemy = EnemyAt(target);
            if (enemy != null)
            {
                // 近战与远程同源：Actor.EffectiveAttack = 武器基础攻击 + 局外加成 + 装备攻击。
                var damage = _run.Player.DamageAgainst(enemy);
                Emit(CombatEvent.Attack(_run.Player.Id, enemy.Id, target));
                var applied = enemy.TakeDamage(damage);
                // 事件里的伤害仍是整数（当前 HP 可以是小数，这里只对显示值取整）。
                Emit(CombatEvent.Hit(enemy.Id, _run.Player.Id, (int)Math.Round(applied, MidpointRounding.AwayFromZero), target));
                if (!enemy.IsAlive) Emit(CombatEvent.Death(enemy.Id));
                return (false, true, !enemy.IsAlive, damage);
            }

            _run.Player.MoveTo(target, direction);
            PickUpAt(_run.Player.Position);
            return (true, false, false, 0);
        }

        /// <summary>蛇头踏入掉落物时会将其拾取到第一个空的身体槽位。</summary>
        private void PickUpAt(Cell cell)
        {
            for (var i = _run.Drops.Count - 1; i >= 0; i--)
            {
                var drop = _run.Drops[i];
                if (drop.Position != cell) continue;
                if (!TryEquipToFreeSlot(drop.EquipmentId)) continue;
                _run.Drops.RemoveAt(i);
            }
            PickUpItemsAt(cell);
        }

        /// <summary>拾取玩家脚下所有道具；倒序遍历以便边删边迭代。</summary>
        private void PickUpItemsAt(Cell cell)
        {
            for (var i = _run.Pickups.Count - 1; i >= 0; i--)
            {
                var pickup = _run.Pickups[i];
                if (pickup.Position != cell) continue;
                if (!ApplyItem(pickup)) continue;
                _run.Pickups.RemoveAt(i);
            }
        }

        /// <summary>
        /// 拾取道具：执行逻辑全部交给 <see cref="ItemService"/>（数据驱动 effects），
        /// 返回 false 表示未生效（未知道具/背包模式未实现），调用方据此保留道具，不静默吞掉。
        /// 回血/额外行动/长身体是即时消耗品，生效后不进入 ItemCounts；
        /// 只有永久攻击道具会在 ItemService 的 Passive 分支登记数量。
        /// </summary>
        private bool ApplyItem(Pickup pickup)
        {
            return ItemService.Acquire(_run, pickup.ItemId).Success;
        }

        /// <summary>
        /// 把装备装到第一个空的身体槽位；没有蛇身、没有装备表或所有槽位已满时返回 false，
        /// 掉落物留在原地等玩家腾出槽位后再捡。
        /// </summary>
        private bool TryEquipToFreeSlot(string equipmentId)
        {
            var body = _run.Player.Body;
            if (body == null || _run.Equipment == null) return false;
            for (var i = 0; i < body.Count; i++)
            {
                if (!string.IsNullOrEmpty(body.Segments[i].EquipmentId)) continue;
                if (!EquipmentService.Equip(_run.Player, i, equipmentId, _run.Equipment)) continue;
                return true;
            }
            return false;
        }
    }
}
