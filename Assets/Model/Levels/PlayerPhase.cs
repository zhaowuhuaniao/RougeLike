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
                enemy.TakeDamage(damage);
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
                default:
                    return false;
            }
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
