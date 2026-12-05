using System;
using System.Collections.Generic;

namespace Rougelike.Model
{
    public enum RunStatus
    {
        Playing,
        Dead,
        Cleared
    }
    /// <summary>
    /// Everything one run owns: the board, the player, the enemies, the turn counter
    /// and the run status. Systems take this object; they do not reach into each other.
    /// </summary>
    public sealed class RunState
    {
        private readonly List<Actor> _enemies;

        public RunState(Board board, Actor player, IEnumerable<Actor> enemies, int seed, CombatConfig combat = null, WeaponState weapon = null)
        {
            Board = board ?? throw new ArgumentNullException(nameof(board));
            Player = player ?? throw new ArgumentNullException(nameof(player));
            _enemies = new List<Actor>(enemies ?? throw new ArgumentNullException(nameof(enemies)));
            Seed = seed;
            SpawnCell = player.Position;
            Combat = combat;
            PlayerWeapon = weapon;
        }

        public Board Board { get; }
        public Actor Player { get; }
        public IReadOnlyList<Actor> Enemies => _enemies;
        public int Turn { get; private set; }
        public RunStatus Status { get; private set; } = RunStatus.Playing;
        public int Seed { get; }

        /// <summary>Player position at level start; portal distance is measured from here.</summary>
        public Cell SpawnCell { get; }
        public CombatConfig Combat { get; }

        /// <summary>Gold earned during this level; CombatSession mirrors it into RunStats.</summary>
        public int RunGold { get; set; }
        public WeaponState PlayerWeapon { get; }
        public List<EnemyBullet> EnemyBullets { get; } = new List<EnemyBullet>();

        public List<PlayerBullet> PlayerBullets { get; } = new List<PlayerBullet>();

        public List<DroppedItem> Drops { get; } = new List<DroppedItem>();

public EquipmentDatabase Equipment { get; set; }

        public ItemDatabase Items { get; set; }

public List<Pickup> Pickups { get; } = new List<Pickup>();

        /// <summary>How many times each behavior skill was chosen during the run.</summary>
        public Dictionary<string, int> SkillUses { get; } = new Dictionary<string, int>();

        /// <summary>Portal cell, opened once the level is cleared.</summary>
        public Cell? Portal { get; private set; }

        public bool PortalOpen => Portal.HasValue;

        public bool PortalEntered { get; private set; }

        public void OpenPortal(Cell cell)
        {
            Portal = cell;
        }

        public void EnterPortal()
        {
            if (!PortalOpen) return;
            PortalEntered = true;
        }

        /// <summary>Player actions left this turn (1 normally, 2 while a banana buff is active).</summary>
        public int ActionsLeft { get; private set; } = 1;

        /// <summary>Turns left with the extra action (banana).</summary>
        public int ExtraActionTurns { get; private set; }

        private int _actionsAtTurnStart = 1;

        public void GrantExtraActions(int turns)
        {
            if (turns > ExtraActionTurns) ExtraActionTurns = turns;
        }

        /// <summary>Called at the start of every turn: resets action points and ages the buff.</summary>
        public void BeginTurn()
        {
            // Only a turn that actually used the extra action consumes one buff turn.
            if (_actionsAtTurnStart > 1 && ExtraActionTurns > 0) ExtraActionTurns--;
            _actionsAtTurnStart = 1 + (ExtraActionTurns > 0 ? 1 : 0);
            ActionsLeft = _actionsAtTurnStart;
        }

        public void ConsumeAction()
        {
            if (ActionsLeft > 0) ActionsLeft--;
        }

        public Actor ActorAt(Cell cell)
        {
            if (Player.IsAlive && Player.Position == cell) return Player;
            foreach (var enemy in _enemies)
                if (enemy.IsAlive && enemy.Occupies(cell)) return enemy;
            return null;
        }

        public bool IsOccupied(Cell cell) => ActorAt(cell) != null;

        public bool IsWalkable(Cell cell) => Board.IsOpen(cell) && !IsOccupied(cell);

        public IEnumerable<Actor> AliveEnemies
        {
            get
            {
                foreach (var enemy in _enemies)
                    if (enemy.IsAlive) yield return enemy;
            }
        }

        public void AdvanceTurn() => Turn++;

        /// <summary>Ends the run once; later calls cannot overwrite the first outcome.</summary>
        public void End(RunStatus status)
        {
            if (Status == RunStatus.Playing) Status = status;
        }
    }
}
