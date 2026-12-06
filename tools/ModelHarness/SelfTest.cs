using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Rougelike.Core.Assets;
using Rougelike.Core.I18n;
using Rougelike.Core.Json;
using Rougelike.Core.Save;
using Rougelike.Model;
using Rougelike.Model.Ai;
using Rougelike.Model.Content;
using J = Rougelike.Core.Json.Json;

namespace Rougelike.ModelHarness
{
    /// <summary>
    /// 无头自检。它们调用真实的 Model 与 Core 代码路径（绝不另写一份实现），
    /// 所以这里通过就意味着游戏的规则通过，而不是某个副本通过。
    /// 任一测试失败时退出码非零。
    /// </summary>
    public static partial class SelfTest
    {
        private static int _passed;
        private static string _contentRootForTests;
        private static int _failed;

        public static int Run(string contentRoot, string sourceRoot)
        {
            _contentRootForTests = contentRoot;
            Console.WriteLine("selftest: rules, save, i18n, json, content");

            RngTests();
            CombatTests();
            WaitTests();
            ActorTests();
            SnakeBodyTests();
            BodyRegenTests();
            WeaponTests();
            WeaponAttackTests();
            WeaponPipelineTests();
            EnemyTests();
            LevelDataTests();
            ProgressionTests();
            CharacterTests();
            ShopTests();
            EquipmentTests();
            TravelAndPickupTests();
            ItemTests();
            EffectTests();
            ItemEffectTests();
            ItemPlacementTests();
            PortalTests();
            BossTests();
            AiTests();
            EnemyTargetingTests();
            CombatRhythmTests();
            BossRhythmTests();
            PathfinderTests();
            SessionTests();
            CarryTests();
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

        private static string BoardSignature(Board board)
        {
            var sb = new StringBuilder();
            foreach (var cell in board.Cells()) sb.Append(board.IsWall(cell) ? '#' : '.');
            return sb.ToString();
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
