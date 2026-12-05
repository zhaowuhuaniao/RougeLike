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
            return Weapons.TryGet(Config.Combat.PlayerWeapon, out _)
                ? null
                : $"combat.playerWeapon '{Config.Combat.PlayerWeapon}' is not in weapons.json";
        }
    }
}
