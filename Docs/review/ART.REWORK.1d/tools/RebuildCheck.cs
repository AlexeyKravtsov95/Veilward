using System.IO;
using System.Linq;
using System.Security.Cryptography;
using UnityEditor;
using UnityEditor.SceneManagement;
using Veilward.Editor;

string[] paths = {
    "Assets/_Game/Scenes/Battle.unity",
    InkBattleArtBuilder.Prefabs + "Steam1.prefab",
    InkBattleArtBuilder.Prefabs + "Steam2.prefab",
    InkBattleArtBuilder.Prefabs + "Steam3.prefab",
    InkBattleArtBuilder.Sprites + "Steam1Shrine.png.meta",
    InkBattleArtBuilder.Sprites + "Steam1Plume.png.meta",
    InkBattleArtBuilder.Sprites + "Steam1Spirit.png.meta",
    InkBattleArtBuilder.Sprites + "Steam2Shrine.png.meta",
    InkBattleArtBuilder.Sprites + "Steam2Plume.png.meta",
    InkBattleArtBuilder.Sprites + "Steam2Spirit.png.meta",
    InkBattleArtBuilder.Sprites + "Steam3Shrine.png.meta",
    InkBattleArtBuilder.Sprites + "Steam3Plume.png.meta",
    InkBattleArtBuilder.Sprites + "Steam3Spirit.png.meta"
};
paths = paths.Concat(paths.Where(p => !p.EndsWith(".meta")).Select(p => p + ".meta")).Distinct().ToArray();
var original = paths.ToDictionary(path => path, File.ReadAllBytes);
string Hash(string path)
{
    using var sha = SHA256.Create();
    return System.BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(path))).Replace("-", "").ToLowerInvariant();
}
try
{
    InkBattleArtBuilder.ImportAndBindSteam();
    var first = paths.ToDictionary(path => path, Hash);
    InkBattleArtBuilder.ImportAndBindSteam();
    var second = paths.ToDictionary(path => path, Hash);
    return new {
        stable = paths.All(path => first[path] == second[path]),
        unityReserialized = paths.Where(path => !original[path].SequenceEqual(File.ReadAllBytes(path))).ToArray(),
        first, second,
        battleReferences = BattleAssetValidator.ValidateSavedBattle(),
        menuReferences = BattleAssetValidator.ValidateSavedMainMenu()
    };
}
finally
{
    EditorSceneManager.OpenScene("Assets/_Game/Scenes/Bootstrap.unity");
    foreach (var (path, payload) in original)
        if (!payload.SequenceEqual(File.ReadAllBytes(path))) File.WriteAllBytes(path, payload);
    AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
}
