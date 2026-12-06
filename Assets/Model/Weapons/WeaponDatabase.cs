using System.Collections.Generic;
using System.IO;
using Rougelike.Core.Json;
using J = Rougelike.Core.Json.Json;

namespace Rougelike.Model
{
    /// <summary>来自 Content/data/weapons.json 的全部武器，按 id 查找。</summary>
    public sealed class WeaponDatabase
    {
        private readonly Dictionary<string, WeaponDef> _byId = new Dictionary<string, WeaponDef>();

        /// <summary>
        /// 解析 weapons.json 并建立 id 索引。缺数组、单条校验失败或 id 重复
        /// 都返回 null，并通过 error 给出原因（不保留半套数据）。
        /// </summary>
        public static WeaponDatabase Load(string json, out string error)
        {
            error = null;
            var database = new WeaponDatabase();
            JsonArray weapons;
            try
            {
                weapons = J.ParseObject(json).GetArray("weapons");
            }
            catch (System.Exception ex)
            {
                error = $"weapons.json: {ex.Message}";
                return null;
            }

            if (weapons == null)
            {
                error = "weapons.json: missing 'weapons' array";
                return null;
            }

            foreach (var entry in weapons)
            {
                WeaponDef def;
                try
                {
                    def = WeaponDef.FromJson(entry as JsonObject);
                }
                catch (System.Exception ex)
                {
                    error = $"weapons.json: {ex.Message}";
                    return null;
                }
                // 启动期数据坏一条就整表拒绝：宁可启动失败，也不要带着半套武器跑。
                var invalid = def.Validate();
                if (invalid != null)
                {
                    error = invalid;
                    return null;
                }
                // 内容加载阶段就确认 Handler 存在，避免运行到命中时才报“未注册类型”。
                foreach (var effect in def.AllEffects())
                {
                    if (EffectRegistry.Default.TryGet(effect.Type, out _)) continue;
                    error = $"{def.Id}: unregistered effect type '{effect.Type}'";
                    return null;
                }
                if (database._byId.ContainsKey(def.Id))
                {
                    error = $"weapons.json: duplicate id '{def.Id}'";
                    return null;
                }
                database._byId[def.Id] = def;
            }

            return database;
        }

        /// <summary>从磁盘读取并解析武器表；文件不存在时返回 null 并给出缺失路径。</summary>
        public static WeaponDatabase LoadFromFile(string path, out string error)
        {
            if (!File.Exists(path))
            {
                error = $"missing weapons file: {path}";
                return null;
            }
            return Load(File.ReadAllText(path), out error);
        }

        /// <summary>按 id 取武器；id 为空或查不到时返回 false，def 为 null，不抛异常。</summary>
        public bool TryGet(string id, out WeaponDef def) => _byId.TryGetValue(id ?? string.Empty, out def);

        /// <summary>全部武器定义；顺序不保证，只用于遍历/校验，不要依赖下标。</summary>
        public IEnumerable<WeaponDef> All => _byId.Values;
    }
}
