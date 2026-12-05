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
    public static partial class SelfTest
    {/// <summary>
        /// Model 不得引用引擎。asmdef 在 Unity 中强制这条规则；本检查对在 Unity
        /// 之外编辑文件的人同样强制这条规则。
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
                // 回归用例：以 int 存储的值以前对 GetInt 不可见。
                var obj = new JsonObject { ["n"] = 3, ["big"] = 4000000000L, ["f"] = 2.5, ["b"] = true };
                if (obj.GetInt("n") != 3) return $"GetInt(n)={obj.GetInt("n")}";
                if (obj.GetDouble("f") != 2.5) return $"GetDouble(f)={obj.GetDouble("f")}";
                if (!obj.GetBool("b")) return "GetBool(b) is false";
                if (obj.GetInt("missing", 7) != 7) return "fallback not used";
                return null;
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
    }
}
