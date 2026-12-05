using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Rougelike.Core.I18n;
using Rougelike.Model;
using Rougelike.Model.Content;

namespace Rougelike.ModelHarness
{
    /// <summary>
    /// Model 的无头入口：数据检查、批量模拟和脚本化试玩。
    /// 它编译的是 Unity 所编译的同一批 Model 源码，所以这里的检查失败
    /// 就是游戏本体的失败，而不是某个副本的失败。
    /// </summary>
    public static class Program
    {
        private static string _contentRoot = "Content";
        private static string _sourceRoot = ".";
        private static int _runs = 200;
        private static int _seed = 12345;
        private static int _turns = 60;
        private static bool _json;

        public static int Main(string[] args)
        {
            string mode;
            try
            {
                mode = ParseArgs(args);
            }
            catch (ArgumentException ex)
            {
                Console.Error.WriteLine($"argument error: {ex.Message}");
                PrintUsage();
                return 2;
            }

            try
            {
                switch (mode)
                {
                    case "check": return Check();
                    case "simulate": return Simulate();
                    case "play": return Play();
                    case "selftest": return SelfTest.Run(_contentRoot, _sourceRoot);
                case "validate": return ValidateContent();
                    default:
                        PrintUsage();
                        return 2;
                }
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"failed: {ex.Message}");
                return 1;
            }
        }

        private static string ParseArgs(string[] args)
        {
            var mode = "check";
            for (var i = 0; i < args.Length; i++)
            {
                var a = args[i];
                switch (a)
                {
                    case "--check": mode = "check"; break;
                    case "--simulate": mode = "simulate"; break;
                    case "--play": mode = "play"; break;
                    case "--selftest": mode = "selftest"; break;
                case "--validate": mode = "validate"; break;
                    case "--json": _json = true; break;
                    case "--content": _contentRoot = Next(args, ref i, a); break;
                    case "--source": _sourceRoot = Next(args, ref i, a); break;
                    case "--runs": _runs = int.Parse(Next(args, ref i, a)); break;
                    case "--seed": _seed = int.Parse(Next(args, ref i, a)); break;
                    case "--turns": _turns = int.Parse(Next(args, ref i, a)); break;
                    case "-h":
                    case "--help": mode = "help"; break;
                    default: throw new ArgumentException($"unknown argument '{a}'");
                }
            }
            return mode;
        }

        private static string Next(string[] args, ref int i, string flag)
        {
            if (i + 1 >= args.Length) throw new ArgumentException($"{flag} needs a value");
            return args[++i];
        }

/// <summary>独立运行的 AI 内容校验；供 --check 与 tools/test-checks.cmd 使用。</summary>
        private static int ValidateContent()
        {
            var errors = Rougelike.Model.Content.ContentValidator.Validate(_contentRoot);
            if (errors.Count == 0)
            {
                Console.WriteLine("VALIDATE OK");
                return 0;
            }
            foreach (var error in errors) Console.WriteLine($"VALIDATE FAIL: {error}");
            return 1;
        }

        private static int Check()
        {
            var errors = new List<string>();
            var warnings = new List<string>();

            var content = ContentBundle.Load(_contentRoot, out var contentError);
            if (content == null) errors.Add(contentError);

            errors.AddRange(Rougelike.Model.Content.ContentValidator.Validate(_contentRoot));

            var csvPath = Path.Combine(_contentRoot, "i18n", "ui.csv");
            var localization = new Localization("zh");
            if (!File.Exists(csvPath)) errors.Add($"missing i18n file: {csvPath}");
            else
            {
                localization.LoadCsv(File.ReadAllText(csvPath));
                foreach (var row in localization.MalformedRows) errors.Add($"ui.csv: {row}");
                if (localization.Languages.Count < 2) errors.Add("ui.csv: expected at least zh and en columns");
            }

            var keysPath = Path.Combine(_contentRoot, "keys.json");
            if (!File.Exists(keysPath)) errors.Add($"missing asset key registry: {keysPath}");

            // 代码里用到的每个 ui.* / 资源 key 字面量都必须在数据文件中能解析到。
            if (content != null)
            {
                var assetKeys = File.Exists(keysPath) ? Rougelike.Core.Assets.AssetKeyRegistry.Load(File.ReadAllText(keysPath)) : null;
                foreach (var reference in ScanSourceKeys())
                {
                    if (reference.StartsWith("ui.", StringComparison.Ordinal))
                    {
                        if (!ReferenceExistsInUi(reference, localization))
                            errors.Add($"code references missing ui key '{reference}'");
                    }
                    else if (assetKeys != null && !ReferenceExistsInAssets(reference, assetKeys))
                    {
                        errors.Add($"code references missing asset key '{reference}'");
                    }
                }
            }

            // 已知的死亡原因都必须有文案，否则一局可能在无声无息中结束。
            foreach (var cause in new[] { "wall", "self", "hazard", "starved" })
                if (!localization.Has($"ui.death.{cause}"))
                    errors.Add($"missing death text 'ui.death.{cause}'");

            if (content != null)
            {
                if (content.Config.StartLength >= content.Config.Columns)
                    warnings.Add("startLength leaves no room to move");
                if (content.Config.FoodToDescend <= 0)
                    warnings.Add("foodToDescend must be positive");
            }

            if (_json)
            {
                var payload = new Rougelike.Core.Json.JsonObject
                {
                    ["ok"] = errors.Count == 0,
                    ["errors"] = new Rougelike.Core.Json.JsonArray(errors.Cast<object>()),
                    ["warnings"] = new Rougelike.Core.Json.JsonArray(warnings.Cast<object>()),
                    ["uiKeys"] = localization.KeyCount,
                    ["languages"] = new Rougelike.Core.Json.JsonArray(localization.Languages.Cast<object>())
                };
                Console.WriteLine(Rougelike.Core.Json.Json.StringifyPretty(payload));
            }
            else
            {
                Console.WriteLine($"check: {localization.KeyCount} ui keys, languages: {string.Join(", ", localization.Languages)}");
                foreach (var warning in warnings) Console.WriteLine($"WARN  {warning}");
                foreach (var error in errors) Console.WriteLine($"ERROR {error}");
                Console.WriteLine(errors.Count == 0 ? "CHECK OK" : $"CHECK FAILED ({errors.Count} errors)");
            }

            return errors.Count == 0 ? 0 : 1;
        }

        private static bool ReferenceExistsInUi(string reference, Localization localization)
        {
            if (localization.Has(reference)) return true;
            // "ui.death." 这类前缀在运行时由拼接死因生成。
            if (!reference.EndsWith(".", StringComparison.Ordinal)) return false;
            return localization.Keys.Any(k => k.StartsWith(reference, StringComparison.Ordinal));
        }

        private static bool ReferenceExistsInAssets(string reference, Rougelike.Core.Assets.AssetKeyRegistry registry)
        {
            var dot = reference.IndexOf('.');
            if (dot <= 0) return false;
            var group = reference.Substring(0, dot);
            var key = reference.Substring(dot + 1);
            if (registry.Has(group, reference)) return true;
            if (registry.Has(group, key)) return true;
            if (reference.EndsWith(".", StringComparison.Ordinal))
                return registry.Keys(group).Any(k => reference.StartsWith(group + ".", StringComparison.Ordinal));
            return false;
        }

        /// <summary>在游戏的 C# 源码中查找 key 字面量，让拼写错误无处藏身。</summary>
        private static IEnumerable<string> ScanSourceKeys()
        {
            var found = new HashSet<string>(StringComparer.Ordinal);
            var pattern = new Regex("\"(?<key>(?:ui|sfx|music|sprites)\\.[a-zA-Z0-9_.]*)\"", RegexOptions.Compiled);
            foreach (var file in Directory.EnumerateFiles(_sourceRoot, "*.cs", SearchOption.AllDirectories))
            {
                if (file.Contains($"{Path.DirectorySeparatorChar}Library{Path.DirectorySeparatorChar}")) continue;
                if (file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}")) continue;
                // harness 中存放着供检查器自身测试用的故意伪造 key；
                // 扫描它会把它们报告成缺失的游戏内容。
                if (file.Contains($"{Path.DirectorySeparatorChar}tools{Path.DirectorySeparatorChar}")) continue;
                foreach (Match match in pattern.Matches(File.ReadAllText(file)))
                {
                    var key = match.Groups["key"].Value;
                    if (LooksLikeFile(key)) continue;
                    found.Add(key);
                }
            }
            return found;
        }

        private static bool LooksLikeFile(string key)
        {
            return key.EndsWith(".csv", StringComparison.OrdinalIgnoreCase)
                || key.EndsWith(".json", StringComparison.OrdinalIgnoreCase)
                || key.EndsWith(".png", StringComparison.OrdinalIgnoreCase)
                || key.EndsWith(".txt", StringComparison.OrdinalIgnoreCase)
                || key.EndsWith(".asset", StringComparison.OrdinalIgnoreCase);
        }

        private static int Simulate()
        {
            var content = ContentBundle.Load(_contentRoot, out var error);
            if (content == null)
            {
                Console.Error.WriteLine($"simulate: {error}");
                return 1;
            }

            var report = CombatSimulator.Run(content, _seed, _runs);
            if (_json)
            {
                Console.WriteLine(Rougelike.Core.Json.Json.StringifyPretty(report.ToJson()));
            }
            else
            {
                Console.WriteLine($"simulate: {report.Runs} runs, seed {report.SeedBase}..{report.SeedBase + report.Runs - 1}");
                Console.WriteLine($"  avg levels: {report.AvgLevels:F2} / {CombatSimulator.BuildOrder(content.Chapters).Count}   max level: {report.MaxLevel}");
                foreach (var pair in report.SkillUses)
                    Console.WriteLine($"  skill {pair.Key}: {pair.Value}");
                Console.WriteLine($"  bt substream base seed: {report.BtSeedBase}");
                Console.WriteLine($"  avg kills: {report.AvgKills:F2}   avg turns: {report.AvgTurns:F2}");
                Console.WriteLine($"  deaths: {report.Deaths}   total kills: {report.Kills}");
            }

            return 0;
        }

        private static int Play()
        {
            var content = ContentBundle.Load(_contentRoot, out var error);
            if (content == null)
            {
                Console.Error.WriteLine($"play: {error}");
                return 1;
            }

            var order = CombatSimulator.BuildOrder(content.Chapters);
            if (order.Count == 0)
            {
                Console.Error.WriteLine("play: no levels");
                return 1;
            }

            var level = order[0];
            if (!content.Levels.TryGet(level.Level, out var definition))
            {
                Console.Error.WriteLine($"play: missing level {level.Level}");
                return 1;
            }

            var run = LevelBuilder.Create(definition, content.Config, content.Weapons, _seed);
            var engine = new TurnEngine(run);
            Console.WriteLine($"play: seed={_seed} level={level.Chapter}-{level.Level} turns={_turns}");

            for (var turn = 0; turn < _turns && run.Status == RunStatus.Playing; turn++)
            {
                var direction = CombatSimulator.ChooseDirection(run);
                var result = engine.Move(direction);
                Console.WriteLine($"  t{result.Turn,3} {direction,-5} head=({run.Player.Position.X},{run.Player.Position.Y}) hp={run.Player.Hp:0.#}/{run.Player.MaxHp:0.#} " +
                                  $"enemies={run.Enemies.Count} status={run.Status}" + (result.EnemyKilled ? " kill" : string.Empty));
            }

            Console.WriteLine($"play: final status={run.Status} turns={run.Turn} hp={run.Player.Hp:0.#}/{run.Player.MaxHp:0.#}");
            return 0;
        }
        private static void PrintUsage()
        {
            Console.WriteLine("usage: Rougelike.ModelHarness [--check | --selftest | --simulate | --play] [options]");
            Console.WriteLine("  --check              validate content, i18n and key references (exit 1 on failure)");
            Console.WriteLine("  --validate           AI content only: units / behaviors / level unit refs");
            Console.WriteLine("  --simulate           play headless runs and print numbers");
            Console.WriteLine("  --play               scripted single run with a turn log");
            Console.WriteLine("  --selftest           headless rule/save/i18n/json tests");
            Console.WriteLine("  --content <dir>      content root (default Content)");
            Console.WriteLine("  --source <dir>       source root scanned for key literals (default .)");
            Console.WriteLine("  --runs N  --seed N  --turns N  --json");
        }
    }
}
