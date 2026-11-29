using System.IO;
using System.Linq;
using System.Security.Cryptography;
using UnityEditor;
using UnityEditor.SceneManagement;
using Veilward.Editor;

string[] paths = {
    "Assets/_Game/Scenes/Battle.unity",
    InkBattleArtBuilder.Prefabs + "Gale1.prefab",
    InkBattleArtBuilder.Prefabs + "Gale2.prefab",
    InkBattleArtBuilder.Prefabs + "Gale3.prefab",
    InkBattleArtBuilder.Sprites + "Gale1Shrine.png.meta",
    InkBattleArtBuilder.Sprites + "Gale1Talisman.png.meta",
    InkBattleArtBuilder.Sprites + "Gale1Spirit.png.meta",
    InkBattleArtBuilder.Sprites + "Gale2Shrine.png.meta",
    InkBattleArtBuilder.Sprites + "Gale2Talisman.png.meta",
    InkBattleArtBuilder.Sprites + "Gale2Spirit.png.meta",
    InkBattleArtBuilder.Sprites + "Gale3Shrine.png.meta",
    InkBattleArtBuilder.Sprites + "Gale3Talisman.png.meta",
    InkBattleArtBuilder.Sprites + "Gale3Spirit.png.meta"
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
    InkBattleArtBuilder.ImportAndBindGale();
    var first = paths.ToDictionary(path => path, Hash);
    InkBattleArtBuilder.ImportAndBindGale();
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
