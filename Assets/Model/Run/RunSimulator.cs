using System;
using System.Collections.Generic;
using Rougelike.Core.Json;

namespace Rougelike.Model
{
    /// <summary>Aggregate numbers from a batch of headless runs; printed by --simulate.</summary>
    public sealed class SimulationReport
    {
        public int Runs;
        public int Clears;
        public int Stalled;
        public int SeedBase;
        public readonly Dictionary<DeathCause, int> Deaths = new Dictionary<DeathCause, int>();
        public double AvgTurns;
        public double AvgFood;
        public int MaxTurns;
        public int MaxFood;

        public JsonObject ToJson()
        {
            var deaths = new JsonObject();
            foreach (var pair in Deaths) deaths[pair.Key.ToString().ToLowerInvariant()] = pair.Value;
            return new JsonObject
            {
                ["runs"] = Runs,
                ["seedBase"] = SeedBase,
                ["clears"] = Clears,
                ["stalled"] = Stalled,
                ["avgTurns"] = Math.Round(AvgTurns, 2),
                ["avgFood"] = Math.Round(AvgFood, 2),
                ["maxTurns"] = MaxTurns,
                ["maxFood"] = MaxFood,
                ["deaths"] = deaths
            };
        }
    }

    /// <summary>
    /// Plays whole runs with a simple greedy policy. Used by --simulate to prove the Model
    /// runs headless and to catch rules that make runs degenerate (instant death, endless loops).
    /// </summary>
    public static class RunSimulator
    {
        private const int MaxTurnsPerRun = 10000;
        private const int StuckTurns = 400;

        public static SimulationReport Simulate(GameConfig config, int runs, int seedBase)
        {
            var report = new SimulationReport { Runs = runs, SeedBase = seedBase };
            var totalTurns = 0L;
            var totalFood = 0L;

            for (var i = 0; i < runs; i++)
            {
                var seed = seedBase + i;
                var run = LevelGenerator.CreateRun(config, seed);
                var rng = new RandomSource(seed ^ 0x5F3759DF);
                var foodBefore = 0;
                var turns = 0;
                var lastFoodTurn = 0;

                while (run.Status == RunStatus.Playing && turns < MaxTurnsPerRun)
                {
                    var dir = ChooseDirection(run, rng);
                    run.Step(dir);
                    turns++;
                    if (run.FoodEaten != foodBefore)
                    {
                        foodBefore = run.FoodEaten;
                        lastFoodTurn = turns;
                    }
                    // A greedy policy can orbit a blocked goal forever; report it instead of
                    // pretending the run lasted 10000 turns.
                    if (turns - lastFoodTurn > StuckTurns) break;
                }
                if (run.Status == RunStatus.Playing) report.Stalled++;

                totalTurns += turns;
                totalFood += run.FoodEaten;
                if (turns > report.MaxTurns) report.MaxTurns = turns;
                if (run.FoodEaten > report.MaxFood) report.MaxFood = run.FoodEaten;

                if (run.Status == RunStatus.Cleared)
                {
                    report.Clears++;
                }
                else
                {
                    var cause = run.Cause == DeathCause.None ? DeathCause.Starved : run.Cause;
                    report.Deaths.TryGetValue(cause, out var count);
                    report.Deaths[cause] = count + 1;
                }
            }

            report.AvgTurns = runs == 0 ? 0 : totalTurns / (double)runs;
            report.AvgFood = runs == 0 ? 0 : totalFood / (double)runs;
            return report;
        }

        /// <summary>Greedy step: walk toward the current goal, never into a known death.</summary>
        public static Direction ChooseDirection(SnakeRun run, RandomSource rng)
        {
            var goal = run.StairsOpen ? run.Stairs : run.Food;
            var tail = run.Body.Last.Value;
            var best = run.Facing;
            var bestDistance = int.MaxValue;
            var options = 0;

            foreach (Direction dir in Enum.GetValues(typeof(Direction)))
            {
                if (run.Body.Count > 1 && dir == run.Facing.Opposite()) continue;
                var next = run.Head + dir.Delta();
                if (!run.Board.IsOpen(next)) continue;
                if (run.IsHazard(next)) continue;
                if (run.Occupies(next) && (next != tail || next == run.Food)) continue;

                var distance = Math.Abs(next.X - goal.X) + Math.Abs(next.Y - goal.Y);
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = dir;
                    options = 1;
                }
                else if (distance == bestDistance)
                {
                    options++;
                    if (rng.Next(options) == 0) best = dir;
                }
            }

            return best;
        }
    }
}
