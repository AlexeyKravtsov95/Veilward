using System.IO;
using System.Linq;
using System.Security.Cryptography;
using UnityEditor;
using UnityEditor.SceneManagement;
using Veilward.Editor;

string[] paths = {
    "Assets/_Game/Scenes/Battle.unity",
    InkBattleArtBuilder.Prefabs + "Stone1.prefab",
    InkBattleArtBuilder.Prefabs + "Stone2.prefab",
    InkBattleArtBuilder.Prefabs + "Stone3.prefab",
    InkBattleArtBuilder.Sprites + "Stone1Shrine.png.meta",
    InkBattleArtBuilder.Sprites + "Stone1Seal.png.meta",
    InkBattleArtBuilder.Sprites + "Stone1Spirit.png.meta",
    InkBattleArtBuilder.Sprites + "Stone2Shrine.png.meta",
    InkBattleArtBuilder.Sprites + "Stone2Seal.png.meta",
    InkBattleArtBuilder.Sprites + "Stone2Spirit.png.meta",
    InkBattleArtBuilder.Sprites + "Stone3Shrine.png.meta",
    InkBattleArtBuilder.Sprites + "Stone3Seal.png.meta",
    InkBattleArtBuilder.Sprites + "Stone3Spirit.png.meta"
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
    InkBattleArtBuilder.ImportAndBindStone();
    var first = paths.ToDictionary(path => path, Hash);
    InkBattleArtBuilder.ImportAndBindStone();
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
