using System;

namespace Rougelike.Model
{
    public enum EnemyIntent
    {
        Idle,
        Move,
        Charge,
        Attack
    }

    public enum ActorKind
    {
        Player,
        Enemy
    }

    /// <summary>
    /// A unit on the board. The first version is single-cell; the GDD's multi-cell
    /// snake body and boss footprints will extend this with a size/footprint, not
    /// with a second actor type.
    /// </summary>
    public sealed class Actor
    {
        public Actor(string id, ActorKind kind, Cell position, int hp, int attack, int defense, SnakeBody body = null, Direction facing = Direction.Right)
        {
            if (string.IsNullOrEmpty(id)) throw new ArgumentException("id must be set", nameof(id));
            if (hp < 1) throw new ArgumentOutOfRangeException(nameof(hp), "hp must be at least 1");
            Id = id;
            Kind = kind;
            Position = position;
            Hp = hp;
            MaxHp = hp;
            Attack = attack;
            Defense = defense;
            Body = body;
            Facing = facing;
        }

        public string Id { get; }
        public ActorKind Kind { get; }
        public Cell Position { get; set; }
        public int Hp { get; private set; }
        public int MaxHp { get; }
        public int Attack { get; }
        public int Defense { get; }

        public SnakeBody Body { get; }

        public WeaponState Weapon { get; set; }

        public int ChargeRemaining { get; set; }

        public EnemyIntent Intent { get; set; } = EnemyIntent.Idle;

        public bool IsCharging => ChargeRemaining > 0;

        public Direction Facing { get; private set; }

public int BonusAttack { get; private set; }
        public int BonusDefense { get; private set; }
        public int EffectiveAttack => Attack + BonusAttack;
        public int EffectiveDefense => Defense + BonusDefense;

public bool IsAlive => Hp > 0;

        /// <summary>Footprint side length; 1 = normal enemy, 2+ = boss occupying size x size cells.</summary>
        public int Size { get; set; } = 1;

public bool IsBoss => Size > 1;

        /// <summary>Optional behavior tree; null means the legacy enemy logic.</summary>
        public Rougelike.Model.Ai.BtNode Behavior;

        /// <summary>Skill cooldowns and consecutive-use counters, owned by the engine, read by the tree.</summary>
        public readonly System.Collections.Generic.Dictionary<string, int> SkillCooldowns =
            new System.Collections.Generic.Dictionary<string, int>();

        public readonly System.Collections.Generic.Dictionary<string, int> SkillConsecutive =
            new System.Collections.Generic.Dictionary<string, int>();

        public System.Collections.Generic.IEnumerable<Cell> Cells
        {
            get
            {
                for (var y = 0; y < Size; y++)
                    for (var x = 0; x < Size; x++)
                        yield return new Cell(Position.X + x, Position.Y + y);
            }
        }

        public bool Occupies(Cell cell)
            => cell.X >= Position.X && cell.X < Position.X + Size &&
               cell.Y >= Position.Y && cell.Y < Position.Y + Size;

        /// <summary>Rebuilds passive bonuses from the equipment in the body slots.</summary>
        public void RecomputeEquipment(EquipmentDatabase database)
        {
            BonusAttack = 0;
            BonusDefense = 0;
            if (Body == null || database == null) return;
            foreach (var segment in Body.Segments)
            {
                if (string.IsNullOrEmpty(segment.EquipmentId)) continue;
                if (!database.TryGet(segment.EquipmentId, out var def)) continue;
                BonusAttack += def.Attack;
                BonusDefense += def.Defense;
            }
        }

        /// <summary>Moves the head and lets the trailing segments follow; body-less units just move.</summary>
        public void MoveTo(Cell next, Direction facing)
        {
            if (Body != null) Body.Move(Position, next, facing);
            Position = next;
        }

public bool IsAdjacentTo(Cell cell)
        {
            foreach (var own in Cells)
                if (Math.Abs(own.X - cell.X) + Math.Abs(own.Y - cell.Y) == 1) return true;
            return false;
        }

        /// <summary>Damage before the target's defence; minimum 1 so a hit always hurts.</summary>
        public int DamageAgainst(Actor target)
            => Math.Max(1, EffectiveAttack - target.EffectiveDefense);

        /// <summary>Heals the head and returns the amount actually restored.</summary>
        public int Heal(int amount)
        {
            var applied = Math.Min(MaxHp - Hp, Math.Max(0, amount));
            Hp += applied;
            return applied;
        }

        /// <summary>Applies damage and returns the amount actually lost.</summary>
        public int TakeDamage(int amount)
        {
            var applied = Math.Min(Hp, Math.Max(0, amount));
            Hp -= applied;
            return applied;
        }
    }
}
