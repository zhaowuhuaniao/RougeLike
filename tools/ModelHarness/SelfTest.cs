using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Rougelike.Core.Assets;
using Rougelike.Core.I18n;
using Rougelike.Core.Json;
using Rougelike.Core.Save;
using Rougelike.Model;
using Rougelike.Model.Content;
using J = Rougelike.Core.Json.Json;

namespace Rougelike.ModelHarness
{
    /// <summary>
    /// Headless self-tests. They call the real Model and Core code paths (never a
    /// re-implementation), so a pass here means the game's rules pass, not a copy's.
    /// Exit code is non-zero when any test fails.
    /// </summary>
    public static class SelfTest
    {
        private static int _passed;
        private static int _failed;

        public static int Run(string contentRoot, string sourceRoot)
        {
            Console.WriteLine("selftest: rules, save, i18n, json, content");

            RngTests();
            LevelTests();
            SnakeRuleTests();
            SaveTests();
            LocalizationTests();
            JsonTests();
            AssetKeyTests();
            ContentTests(contentRoot);
            PurityTest(sourceRoot);

            Console.WriteLine(_failed == 0
                ? $"SELFTEST PASSED {_passed}"
                : $"SELFTEST FAILED {_failed} (passed {_passed})");
            return _failed == 0 ? 0 : 1;
        }

        private static void RngTests()
        {
            Check("rng.same-seed-same-sequence", () =>
            {
                var a = new RandomSource(1337);
                var b = new RandomSource(1337);
                for (var i = 0; i < 100; i++)
                    if (a.NextUInt() != b.NextUInt()) return $"differs at draw {i}";
                return null;
            });

            Check("rng.different-seed-differs", () =>
            {
                var a = new RandomSource(1);
                var b = new RandomSource(2);
                var same = 0;
                for (var i = 0; i < 20; i++) if (a.NextUInt() == b.NextUInt()) same++;
                return same == 20 ? "two seeds produced identical streams" : null;
            });
        }

        private static void LevelTests()
        {
            Check("level.same-seed-same-board", () =>
            {
                var config = SmallConfig();
                var a = LevelGenerator.CreateRun(config, 7);
                var b = LevelGenerator.CreateRun(config, 7);
                return $"{BoardSignature(a.Board)}|{RunSignature(a)}" == $"{BoardSignature(b.Board)}|{RunSignature(b)}"
                    ? null
                    : "same seed produced different levels";
            });
        }

        private static void SnakeRuleTests()
        {
            Check("snake.eat-grows", () =>
            {
                var run = MakeRun(new[] { new Cell(3, 3), new Cell(2, 3) }, Direction.Right, new Cell(4, 3));
                var result = run.Step(Direction.Right);
                if (!result.Ate) return "did not eat";
                if (run.Body.Count != 3) return $"length {run.Body.Count}, expected 3";
                if (run.FoodEaten != 1) return $"food {run.FoodEaten}, expected 1";
                return null;
            });

            Check("snake.wall-kills", () =>
            {
                var run = MakeRun(new[] { new Cell(0, 3), new Cell(1, 3) }, Direction.Left, new Cell(5, 5));
                var result = run.Step(Direction.Left);
                return result.Died && result.Cause == DeathCause.Wall ? null : $"died={result.Died} cause={result.Cause}";
            });

            Check("snake.self-kills", () =>
            {
                var body = new[] { new Cell(2, 2), new Cell(2, 1), new Cell(3, 1), new Cell(3, 2), new Cell(4, 2) };
                var run = MakeRun(body, Direction.Right, new Cell(7, 5));
                var result = run.Step(Direction.Right);
                return result.Died && result.Cause == DeathCause.Self ? null : $"died={result.Died} cause={result.Cause}";
            });

            Check("snake.reverse-ignored", () =>
            {
                var run = MakeRun(new[] { new Cell(5, 5), new Cell(4, 5) }, Direction.Right, new Cell(7, 1));
                var result = run.Step(Direction.Left);
                if (result.Moved) return "reverse was accepted";
                return run.TurnCount == 0 ? null : $"turn consumed ({run.TurnCount})";
            });

            Check("snake.stairs-open-after-quota", () =>
            {
                var config = SmallConfig();
                config.FoodToDescend = 1;
                var run = MakeRun(new[] { new Cell(3, 3), new Cell(2, 3) }, Direction.Right, new Cell(4, 3), config);
                run.Step(Direction.Right);
                if (!run.StairsOpen) return "stairs did not open";
                if (run.Stairs == run.Food) return "stairs placed on food";
                return null;
            });
        }

        private static void SaveTests()
        {
            Check("save.roundtrip-and-migrate", () =>
            {
                var dir = Path.Combine(Path.GetTempPath(), "rougelike-selftest-" + Guid.NewGuid().ToString("N"));
                try
                {
                    var storage = new FileSaveStorage(dir);
                    var service = new SaveService(storage, 2, new ISaveMigration[] { new V1ToV2() });
                    storage.Write("profile", "{\"version\":1,\"data\":{\"score\":7}}");

                    if (!service.TryLoad("profile", out var migrated, out var error)) return error;
                    if (migrated.Version != 2) return $"version {migrated.Version}, expected 2";
                    if (migrated.Data.GetInt("score") != 7) return "score lost in migration";
                    if (!migrated.Data.GetBool("migrated")) return "migration flag missing";

                    service.Save("profile", new JsonObject { ["score"] = 9, ["runs"] = 3 });
                    if (!service.TryLoad("profile", out var reloaded, out error)) return error;
                    if (reloaded.Data.GetInt("score") != 9) return "saved score did not reload";
                    return reloaded.Data.GetInt("runs") == 3 ? null : "saved runs did not reload";
                }
                finally
                {
                    if (Directory.Exists(dir)) Directory.Delete(dir, true);
                }
            });
        }

        private static void LocalizationTests()
        {
            Check("i18n.missing-column-detected", () =>
            {
                var loc = new Localization("zh");
                loc.LoadCsv("key,zh,en\nui.a,甲,A\nui.b,乙,\n");
                if (loc.KeyCount != 2) return $"key count {loc.KeyCount}";
                if (loc.MalformedRows.Count != 1) return $"malformed {loc.MalformedRows.Count}, expected 1";
                if (!loc.MalformedRows[0].Contains("ui.b")) return "wrong row reported";
                return loc.T("ui.a") == "甲" ? null : $"T(ui.a)={loc.T("ui.a")}";
            });
        }

        private static void JsonTests()
        {
            Check("json.roundtrip", () =>
            {
                const string text = "{\"a\":1,\"b\":[true,\"x\",null],\"c\":{\"d\":2.5}}";
                var first = J.ParseObject(text);
                var second = J.ParseObject(J.Stringify(first));
                return J.Stringify(first) == J.Stringify(second) ? null : "round-trip changed the document";
            });

            Check("json.typed-getters", () =>
            {
                // Regression: values stored as int used to be invisible to GetInt.
                var obj = new JsonObject { ["n"] = 3, ["big"] = 4000000000L, ["f"] = 2.5, ["b"] = true };
                if (obj.GetInt("n") != 3) return $"GetInt(n)={obj.GetInt("n")}";
                if (obj.GetDouble("f") != 2.5) return $"GetDouble(f)={obj.GetDouble("f")}";
                if (!obj.GetBool("b")) return "GetBool(b) is false";
                if (obj.GetInt("missing", 7) != 7) return "fallback not used";
                return null;
            });
        }

        private static void AssetKeyTests()
        {
            Check("keys.registry", () =>
            {
                var registry = AssetKeyRegistry.Load("{\"sfx\":[\"sfx.eat\"],\"music\":[\"music.board\"]}");
                if (!registry.Has("sfx", "sfx.eat")) return "sfx.eat not registered";
                if (registry.Has("sfx", "sfx.missing")) return "unknown key reported as present";
                return registry.Keys("music").GetEnumerator().MoveNext() ? null : "music group empty";
            });
        }

        private static void ContentTests(string contentRoot)
        {
            Check("content.loads-and-validates", () =>
            {
                var bundle = ContentBundle.Load(contentRoot, out var error);
                if (bundle == null) return error;
                var invalid = bundle.Validate();
                return invalid;
            });
        }

        /// <summary>
        /// The Model must not reference the engine. asmdef enforces it in Unity; this check
        /// enforces the same rule for anyone editing the files outside Unity.
        /// </summary>
        private static void PurityTest(string sourceRoot)
        {
            Check("model.no-engine-references", () =>
            {
                var modelDir = Path.Combine(sourceRoot, "Assets", "Model");
                if (!Directory.Exists(modelDir)) return $"missing {modelDir}";
                foreach (var file in Directory.EnumerateFiles(modelDir, "*.cs", SearchOption.AllDirectories))
                {
                    foreach (var line in File.ReadLines(file))
                    {
                        var code = line.TrimStart();
                        if (code.StartsWith("//") || code.StartsWith("*") || code.StartsWith("/*")) continue;
                        if (code.Contains("using UnityEngine") || code.Contains("UnityEngine."))
                            return $"{Path.GetFileName(file)} references UnityEngine: {code}";
                    }
                }
                return null;
            });
        }

        private static void Check(string name, Func<string> body)
        {
            try
            {
                var error = body();
                if (error == null)
                {
                    _passed++;
                    Console.WriteLine($"  PASS {name}");
                }
                else
                {
                    _failed++;
                    Console.WriteLine($"  FAIL {name}: {error}");
                }
            }
            catch (Exception ex)
            {
                _failed++;
                Console.WriteLine($"  FAIL {name}: {ex.GetType().Name}: {ex.Message}");
            }
        }

        private static GameConfig SmallConfig()
        {
            return new GameConfig
            {
                Columns = 8,
                Rows = 6,
                StartLength = 2,
                FoodGrowth = 1,
                FoodToDescend = 5,
                HazardChance = 0,
                WallDensity = 0,
                TurnLimit = 0
            };
        }

        private static SnakeRun MakeRun(IEnumerable<Cell> body, Direction facing, Cell food, GameConfig config = null)
        {
            config ??= SmallConfig();
            var board = new Board(config.Columns, config.Rows);
            return new SnakeRun(board, config, body, facing, food, new RandomSource(123)) { Seed = 123 };
        }

        private static string BoardSignature(Board board)
        {
            var sb = new StringBuilder();
            foreach (var cell in board.Cells()) sb.Append(board.IsWall(cell) ? '#' : '.');
            return sb.ToString();
        }

        private static string RunSignature(SnakeRun run)
        {
            var sb = new StringBuilder();
            foreach (var part in run.Body) sb.Append(part).Append(';');
            return $"{sb}|{run.Food}";
        }

        private sealed class V1ToV2 : ISaveMigration
        {
            public int FromVersion => 1;

            public JsonObject Apply(JsonObject payload)
            {
                payload["migrated"] = true;
                return payload;
            }
        }
    }
}
