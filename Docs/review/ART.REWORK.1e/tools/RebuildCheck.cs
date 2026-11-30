using System.IO;
using System.Linq;
using System.Security.Cryptography;
using UnityEditor;
using UnityEditor.SceneManagement;
using Veilward.Editor;

string[] paths = {
    "Assets/_Game/Scenes/Battle.unity",
    InkBattleArtBuilder.Prefabs + "Storm1.prefab",
    InkBattleArtBuilder.Prefabs + "Storm2.prefab",
    InkBattleArtBuilder.Prefabs + "Storm3.prefab",
    InkBattleArtBuilder.Sprites + "Storm1Base.png.meta",
    InkBattleArtBuilder.Sprites + "Storm1Crest.png.meta",
    InkBattleArtBuilder.Sprites + "Storm1Carp.png.meta",
    InkBattleArtBuilder.Sprites + "Storm2Base.png.meta",
    InkBattleArtBuilder.Sprites + "Storm2Crest.png.meta",
    InkBattleArtBuilder.Sprites + "Storm2Carp.png.meta",
    InkBattleArtBuilder.Sprites + "Storm3Base.png.meta",
    InkBattleArtBuilder.Sprites + "Storm3Crest.png.meta",
    InkBattleArtBuilder.Sprites + "Storm3Carp.png.meta"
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
    InkBattleArtBuilder.ImportAndBindStorm();
    var first = paths.ToDictionary(path => path, Hash);
    InkBattleArtBuilder.ImportAndBindStorm();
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
