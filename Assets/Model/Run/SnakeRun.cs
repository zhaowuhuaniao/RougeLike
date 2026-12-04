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

    public enum DeathCause
    {
        None,
        Wall,
        Self,
        Hazard,
        Starved
    }

    public readonly struct TurnResult
    {
        public readonly bool Moved;
        public readonly bool Ate;
        public readonly bool Died;
        public readonly bool Cleared;
        public readonly DeathCause Cause;
        public readonly Cell Head;
        public readonly int Turn;

        public TurnResult(bool moved, bool ate, bool died, bool cleared, DeathCause cause, Cell head, int turn)
        {
            Moved = moved;
            Ate = ate;
            Died = died;
            Cleared = cleared;
            Cause = cause;
            Head = head;
            Turn = turn;
        }
    }

    /// <summary>
    /// One turn-based snake run. Pure rules: no rendering, no engine types, no wall clock.
    /// The same instance is stepped by the game view, the simulator and the debug endpoint.
    /// </summary>
    public sealed class SnakeRun
    {
        private readonly RandomSource _rng;
        private readonly HashSet<Cell> _hazards = new HashSet<Cell>();

        public SnakeRun(Board board, GameConfig config, IEnumerable<Cell> body, Direction facing, Cell food, RandomSource rng)
        {
            Board = board ?? throw new ArgumentNullException(nameof(board));
            Config = config ?? throw new ArgumentNullException(nameof(config));
            _rng = rng ?? throw new ArgumentNullException(nameof(rng));
            Body = new LinkedList<Cell>(body ?? throw new ArgumentNullException(nameof(body)));
            if (Body.Count == 0) throw new ArgumentException("snake needs at least one cell", nameof(body));
            Facing = facing;
            Food = food;
        }

        public Board Board { get; }
        public GameConfig Config { get; }
        public LinkedList<Cell> Body { get; }
        public Direction Facing { get; private set; }
        public Cell Food { get; private set; }
        public Cell Stairs { get; private set; }
        public bool StairsOpen { get; private set; }
        public RunStatus Status { get; private set; } = RunStatus.Playing;
        public DeathCause Cause { get; private set; } = DeathCause.None;
        public int TurnCount { get; private set; }
        public int FoodEaten { get; private set; }
        public int Seed { get; set; }

        public Cell Head => Body.First.Value;

        public IReadOnlyCollection<Cell> Hazards => _hazards;

        public void AddHazard(Cell cell) => _hazards.Add(cell);

        public void SetFood(Cell food) => Food = food;

        public bool IsHazard(Cell cell) => _hazards.Contains(cell);

        public bool Occupies(Cell cell)
        {
            foreach (var part in Body)
                if (part == cell) return true;
            return false;
        }

        public TurnResult Step(Direction direction)
        {
            if (Status != RunStatus.Playing)
                return new TurnResult(false, false, false, false, Cause, Head, TurnCount);

            // Reversing into the neck is not a move; it must not silently kill the player.
            if (Body.Count > 1 && direction == Facing.Opposite())
                return new TurnResult(false, false, false, false, DeathCause.None, Head, TurnCount);

            var next = Head + direction.Delta();

            if (Board.IsWall(next))
            {
                TurnCount++;
                return Die(DeathCause.Wall, next);
            }

            if (Config.TurnLimit > 0 && TurnCount + 1 > Config.TurnLimit)
            {
                TurnCount++;
                return Die(DeathCause.Starved, next);
            }

            if (IsHazard(next))
            {
                TurnCount++;
                return Die(DeathCause.Hazard, next);
            }

            TurnCount++;
            var eating = next == Food;
            var tail = Body.Last.Value;

            // The tail vacates this turn unless the snake grows, so following your own tail is legal.
            if (next != tail && Occupies(next))
                return Die(DeathCause.Self, next);
            if (eating && Occupies(next))
                return Die(DeathCause.Self, next);

            Body.AddFirst(next);
            if (!eating)
            {
                Body.RemoveLast();
            }
            else
            {
                FoodEaten++;
                SpawnFood();
                if (FoodEaten == Config.FoodToDescend) OpenStairs();
            }

            Facing = direction;

            if (StairsOpen && next == Stairs)
            {
                Status = RunStatus.Cleared;
                return new TurnResult(true, eating, false, true, DeathCause.None, next, TurnCount);
            }

            return new TurnResult(true, eating, false, false, DeathCause.None, next, TurnCount);
        }

        private TurnResult Die(DeathCause cause, Cell head)
        {
            Status = RunStatus.Dead;
            Cause = cause;
            return new TurnResult(true, false, true, false, cause, head, TurnCount);
        }

        private void SpawnFood()
        {
            var free = new List<Cell>();
            foreach (var cell in Board.Cells())
            {
                if (!Board.IsOpen(cell)) continue;
                if (Occupies(cell)) continue;
                if (IsHazard(cell)) continue;
                if (StairsOpen && cell == Stairs) continue;
                free.Add(cell);
            }
            if (free.Count == 0) return;
            Food = _rng.Pick(free);
        }

        private void OpenStairs()
        {
            var free = new List<Cell>();
            foreach (var cell in Board.Cells())
            {
                if (!Board.IsOpen(cell)) continue;
                if (Occupies(cell)) continue;
                if (IsHazard(cell)) continue;
                if (cell == Food) continue;
                free.Add(cell);
            }
            if (free.Count == 0) return;
            Stairs = _rng.Pick(free);
            StairsOpen = true;
        }
    }
}
