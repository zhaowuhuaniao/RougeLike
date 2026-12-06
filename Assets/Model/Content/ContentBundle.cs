using System;
using System.IO;
using Rougelike.Core.Json;
using J = Rougelike.Core.Json.Json;

namespace Rougelike.Model.Content
{
    /// <summary>
    /// 从 Content/data 加载纯数据形式的游戏定义。Model 只理解
    /// 数字与标识符；玩家看到的每条消息都是一个本地化 key。
    /// </summary>
    public sealed class ContentBundle
    {
        public string Root;
        public JsonObject GameJson;
        public GameConfig Config;
        public WeaponDatabase Weapons;
        public LevelTable Levels;
        public ChapterTable Chapters;
        public ProgressionConfig Progression;
        public EquipmentDatabase Equipment;
        public ItemDatabase Items;
        public Rougelike.Model.Ai.BehaviorLibrary Behaviors;
        public UnitDatabase Units;

        /// <summary>
        /// 依次加载 Content/data 下的各张 JSON 表并做基础校验；
        /// 任一文件缺失、解析失败或引用非法都返回 null，错误信息带文件路径。
        /// </summary>
        public static ContentBundle Load(string contentRoot, out string error)
        {
            error = null;
            var bundle = new ContentBundle { Root = contentRoot };
            var path = Path.Combine(contentRoot, "data", "game.json");
            if (!File.Exists(path))
            {
                error = $"missing content file: {path}";
                return null;
            }

            try
            {
                bundle.GameJson = J.ParseObject(File.ReadAllText(path));
            }
            catch (Exception ex)
            {
                error = $"cannot parse {path}: {ex.Message}";
                return null;
            }

bundle.Config = GameConfig.FromJson(bundle.GameJson);

            var weaponsPath = Path.Combine(contentRoot, "data", "weapons.json");
            bundle.Weapons = WeaponDatabase.LoadFromFile(weaponsPath, out var weaponsError);
            if (bundle.Weapons == null)
            {
                error = weaponsError;
                return null;
            }

            var levelsPath = Path.Combine(contentRoot, "data", "levels.json");
            if (!File.Exists(levelsPath))
            {
                error = $"missing content file: {levelsPath}";
                return null;
            }
            bundle.Levels = LevelTable.Load(File.ReadAllText(levelsPath), out var levelsError);
            if (bundle.Levels == null)
            {
                error = levelsError;
                return null;
            }

            var chaptersPath = Path.Combine(contentRoot, "data", "chapters.json");
            if (!File.Exists(chaptersPath))
            {
                error = $"missing content file: {chaptersPath}";
                return null;
            }
            bundle.Chapters = ChapterTable.Load(File.ReadAllText(chaptersPath), out var chaptersError);
            if (bundle.Chapters == null)
            {
                error = chaptersError;
                return null;
            }

var equipmentPath = Path.Combine(contentRoot, "data", "equipment.json");
            if (!File.Exists(equipmentPath))
            {
                error = $"missing content file: {equipmentPath}";
                return null;
            }
            bundle.Equipment = EquipmentDatabase.Load(File.ReadAllText(equipmentPath), out var equipmentError);
            if (bundle.Equipment == null)
            {
                error = equipmentError;
                return null;
            }

var itemsPath = Path.Combine(contentRoot, "data", "items.json");
            if (!File.Exists(itemsPath))
            {
                error = $"missing content file: {itemsPath}";
                return null;
            }
var behaviorsPath = Path.Combine(contentRoot, "data", "behaviors.json");
            if (!File.Exists(behaviorsPath))
            {
                error = $"missing content file: {behaviorsPath}";
                return null;
            }
            // 行为必须先于单位加载：units.json 的 behavior 字段要在这里解析成节点树。
            bundle.Behaviors = Rougelike.Model.Ai.BehaviorLibrary.Load(File.ReadAllText(behaviorsPath), out var behaviorErrors);
            if (behaviorErrors.Count > 0)
            {
                error = string.Join("; ", behaviorErrors);
                return null;
            }

            var unitsPath = Path.Combine(contentRoot, "data", "units.json");
            if (!File.Exists(unitsPath))
            {
                error = $"missing content file: {unitsPath}";
                return null;
            }
            bundle.Units = UnitDatabase.Load(File.ReadAllText(unitsPath), bundle.Behaviors, out var unitsError);
            if (bundle.Units == null)
            {
                error = unitsError;
                return null;
            }

            bundle.Items = ItemDatabase.Load(File.ReadAllText(itemsPath), out var itemsError);
            if (bundle.Items == null)
            {
                error = itemsError;
                return null;
            }

            var progressionPath = Path.Combine(contentRoot, "data", "progression.json");
            if (!File.Exists(progressionPath))
            {
                error = $"missing content file: {progressionPath}";
                return null;
            }
            bundle.Progression = ProgressionConfig.Load(File.ReadAllText(progressionPath), out var progressionError);
            if (bundle.Progression == null)
            {
                error = progressionError;
                return null;
            }
            var invalid = bundle.Config.Validate();
            if (invalid != null)
            {
                error = $"{path}: {invalid}";
                return null;
            }

            return bundle;
        }

        /// <summary>
        /// 跨表引用校验：配置自身 → 初始武器存在 → 局外解锁目标都是武器 → 章节与关卡互相对应。
        /// 返回第一条错误文本，全部通过返回 null。
        /// </summary>
        public string Validate()
        {
            if (Config == null) return "config was not loaded";
var invalid = Config.Validate();
            if (invalid != null) return invalid;
            if (!Weapons.TryGet(Config.Combat.PlayerWeapon, out _))
                return $"combat.playerWeapon '{Config.Combat.PlayerWeapon}' is not in weapons.json";
foreach (var unlock in Progression.UnlockPrices)
                if (!Weapons.TryGet(unlock.Key, out _))
                    return $"progression.json: unlock target '{unlock.Key}' is not a weapon";
            return ValidateChapters();
        }

        /// <summary>
        /// 校验章节表：章节引用的关卡必须存在且反向登记了同一章节，
        /// next 指向的章节也必须存在。最后一行取末关只为确认索引非空。
        /// </summary>
        private string ValidateChapters()
        {
            foreach (var chapter in Chapters.All)
            {
                foreach (var levelId in chapter.Levels)
                {
                    if (!Levels.TryGet(levelId, out var level)) return $"{chapter.Id}: unknown level '{levelId}'";
                    if (level.Chapter != chapter.Id) return $"{levelId}: chapter is '{level.Chapter}', expected '{chapter.Id}'";
                }

                foreach (var next in chapter.Next)
                    if (!Chapters.TryGet(next, out _)) return $"{chapter.Id}: next chapter '{next}' does not exist";

                var last = chapter.Levels[chapter.Levels.Count - 1];
            }
            return null;
        }
    }
}
