using System.IO;
using System.Linq;
using UnityEditor;
using PackageInfo = UnityEditor.PackageManager.PackageInfo;
using UnityEngine;
using UnityEngine.Rendering;

var roots = new[] {
    "Assets/_Game/Scenes/Battle.unity", "Assets/_Game/Scenes/MainMenu.unity", "Assets/_Game/Scenes/Bootstrap.unity",
    "Assets/Settings/Mobile_RPAsset.asset",
    AssetDatabase.GetAssetPath(GraphicsSettings.currentRenderPipeline),
    "Assets/_Game/Art/Materials/GrayboxSelection.mat",
    "Assets/_Game/Art/Materials/GrayboxTower.mat",
    "Assets/_Game/Art/Materials/GrayboxTowerPreview.mat"
};
var paths = AssetDatabase.GetDependencies(roots, true)
    .Concat(new[] { "Packages/manifest.json", "Packages/packages-lock.json", "ProjectSettings/GraphicsSettings.asset",
        "ProjectSettings/QualitySettings.asset", "ProjectSettings/ProjectSettings.asset", "ProjectSettings/ProjectVersion.txt" })
    .Distinct().OrderBy(path => path).ToArray();
return new {
    unity = Application.unityVersion,
    target = EditorUserBuildSettings.activeBuildTarget.ToString(),
    api = SystemInfo.graphicsDeviceType.ToString(),
    colorSpace = QualitySettings.activeColorSpace.ToString(),
    quality = QualitySettings.names[QualitySettings.GetQualityLevel()],
    effectivePipeline = AssetDatabase.GetAssetPath(GraphicsSettings.currentRenderPipeline),
    editorOS = SystemInfo.operatingSystem,
    dependencies = paths.Where(File.Exists).ToArray(),
    packages = PackageInfo.GetAllRegisteredPackages().OrderBy(package => package.name)
        .Select(package => new { package.name, package.version }).ToArray(),
    virtualInputs = paths.Where(path => !File.Exists(path)).ToArray()
};
