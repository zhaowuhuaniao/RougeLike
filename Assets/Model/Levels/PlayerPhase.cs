using System;
using System.Collections.Generic;
using Rougelike.Model.Ai;

namespace Rougelike.Model
{
    public sealed partial class TurnEngine
    {
        /// <summary>玩家的移动 / 撞击 / 拾取；返回本回合玩家动作的结果。</summary>
        private (bool Moved, bool Attacked, bool Killed, int Damage) TryPlayerAction(Direction direction)
        {
            var target = _run.Player.Position + direction.Delta();
            if (_run.Board.IsWall(target)) return (false, false, false, 0);

            var enemy = EnemyAt(target);
            if (enemy != null)
            {
                var damage = _run.Player.DamageAgainst(enemy);
                Emit(CombatEvent.Attack(_run.Player.Id, enemy.Id, target));
                var applied = enemy.TakeDamage(damage);
                Emit(CombatEvent.Hit(enemy.Id, _run.Player.Id, applied, target));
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

        private bool ApplyItem(Pickup pickup)
        {
            if (_run.Items == null || !_run.Items.TryGet(pickup.ItemId, out var def)) return false;
            switch (def.Kind)
            {
                case ItemKind.Heal:
                    _run.Player.Heal(def.Amount);
                    return true;
                case ItemKind.ExtraAction:
                    _run.GrantExtraActions(def.DurationTurns);
                    return true;
                case ItemKind.GrowBody:
                    return GrowBody(def.Amount);
                default:
                    return false;
            }
        }

        /// <summary>在蛇尾追加一节；位置与朝向取当前蛇尾，血量取关卡配置的 SegmentHp。</summary>
        private bool GrowBody(int amount)
        {
            var body = _run.Player.Body;
            if (body == null) return false;
            var tailPosition = _run.Player.Position;
            var tailFacing = _run.Player.Facing;
            if (body.Count > 0)
            {
                tailPosition = body.Tail;
                tailFacing = body.Segments[body.Count - 1].Facing;
            }
            // 关卡配置缺失时退回 8，与 CombatConfig.SegmentHp 的默认值一致。
            var segmentHp = _run.Combat != null ? _run.Combat.SegmentHp : 8;
            for (var i = 0; i < Math.Max(1, amount); i++)
                body.Grow(tailPosition, tailFacing, segmentHp);
            return true;
        }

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
