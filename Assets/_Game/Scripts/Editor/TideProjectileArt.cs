using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Veilward.Editor
{
    public static class TideProjectileArt
    {
        private const string Master = "ArtSource/InkAndLanterns/Masters/TideProjectile.png";
        private const string Atlas = "Assets/_Game/Art/Textures/TideProjectile.png";
        private const string MaterialPath = "Assets/_Game/Resources/MAT_TideProjectile.mat";
        private const int Cell = 128;

        [MenuItem("VEILWARD/Art/Import Tide Projectile")]
        public static void Import()
        {
            var source = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            var sheet = new Texture2D(Cell * 4, Cell * 4, TextureFormat.RGBA32, false);
            try
            {
                if (!source.LoadImage(File.ReadAllBytes(Master)) || source.width != 1254 || source.height != 1254)
                    throw new InvalidDataException(Master);
                // Центры рисунков в пикселях мастера от верхнего левого угла.
                // Ось первых трёх рядов проходит через нос, а не через границы пены.
                int[] centers = { 161, 471, 780, 1090, 159, 469, 781, 1095,
                                  153, 468, 782, 1095, 147, 465, 779, 1087 };
                int[] axes = { 172, 170, 172, 172, 475, 475, 475, 475,
                               774, 774, 776, 779, 1106, 1098, 1104, 1095 };
                sheet.SetPixels32(new Color32[sheet.width * sheet.height]);
                for (int tile = 0; tile < 16; tile++)
                {
                    int column = tile % 4, row = tile / 4;
                    float span = tile == 12 ? 172f : 350f;
                    for (int y = 0; y < Cell; y++)
                    for (int x = 0; x < Cell; x++)
                    {
                        float sx = centers[tile] + ((x + .5f) / Cell - .5f) * span;
                        float sy = axes[tile] - ((y + .5f) / Cell - .5f) * span;
                        // Не захватываем брызги соседней фазы. Убираем шум почти прозрачного фона.
                        if (sx <= column * 313.5f || sx >= (column + 1) * 313.5f ||
                            sy <= row * 313.5f || sy >= (row + 1) * 313.5f ||
                            x < 5 || x >= Cell - 5 || y < 5 || y >= Cell - 5)
                            continue;
                        var pixel = source.GetPixelBilinear(sx / source.width, 1 - sy / source.height);
                        pixel.a *= Mathf.SmoothStep(0, 1, (pixel.a - .045f) / .16f);
                        sheet.SetPixel(column * Cell + x, (3 - row) * Cell + y, pixel);
                    }
                }
                File.WriteAllBytes(Atlas, sheet.EncodeToPNG());
            }
            finally
            {
                Object.DestroyImmediate(sheet);
                Object.DestroyImmediate(source);
            }
            AssetDatabase.ImportAsset(Atlas, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(Atlas);
            importer.textureType = TextureImporterType.Default;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.sRGBTexture = true;
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.alphaIsTransparency = true;
            importer.isReadable = false;
            importer.mipmapEnabled = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Trilinear;
            importer.mipMapBias = -.75f;
            importer.maxTextureSize = 512;
            foreach (var platform in new[] { "iPhone", "Android" })
            {
                var mobile = importer.GetPlatformTextureSettings(platform);
                mobile.overridden = true;
                mobile.maxTextureSize = 512;
                mobile.format = TextureImporterFormat.ASTC_4x4;
                importer.SetPlatformTextureSettings(mobile);
            }
            importer.SaveAndReimport();

            var shader = Shader.Find("Veilward/InkBattleSprite");
            var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, MaterialPath);
            }
            material.shader = shader;
            material.SetTexture("_MainTex", AssetDatabase.LoadAssetAtPath<Texture2D>(Atlas));
            material.SetFloat("_DepthTest", (float)CompareFunction.Always);
            material.renderQueue = (int)RenderQueue.Transparent + 12;
            EditorUtility.SetDirty(material);
            AssetDatabase.SaveAssetIfDirty(material);
            EnemyModelBuilder.NormalizeSerializedWhitespace(MaterialPath);
        }
    }
}
