using System;
using System.IO;
using Rougelike.Core.Json;
using J = Rougelike.Core.Json.Json;

namespace Rougelike.Model.Content
{
    /// <summary>
    /// Loads the data-only game definition from Content/data. The Model only understands
    /// numbers and identifiers; every message the player sees is a localization key.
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
                if (Levels.TryGet(last, out var lastLevel) && !lastLevel.Boss)
                    return $"{chapter.Id}: last level '{last}' must be a boss level";
            }
            return null;
        }
    }
}
