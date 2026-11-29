using System.IO;
using System.Linq;
using System.Security.Cryptography;
using UnityEditor;
using UnityEditor.SceneManagement;
using Veilward.Editor;

string[] paths = {
    "Assets/_Game/Scenes/Battle.unity",
    "Assets/_Game/Art/Models/InkFlameFoundation.asset",
    InkBattleArtBuilder.Prefabs + "Flame1.prefab",
    InkBattleArtBuilder.Prefabs + "Flame2.prefab",
    InkBattleArtBuilder.Prefabs + "Flame3.prefab"
};
paths = paths.Concat(paths.Select(path => path + ".meta")).ToArray();
var original = paths.ToDictionary(path => path, File.ReadAllBytes);
string Hash(string path)
{
    using var sha = SHA256.Create();
    return System.BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(path))).Replace("-", "").ToLowerInvariant();
}
try
{
    InkBattleArtBuilder.RebuildFlamePrefabs();
    BattleSceneBuilder.RebuildBuildCellVisuals();
    var first = paths.ToDictionary(path => path, Hash);
    InkBattleArtBuilder.RebuildFlamePrefabs();
    BattleSceneBuilder.RebuildBuildCellVisuals();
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
