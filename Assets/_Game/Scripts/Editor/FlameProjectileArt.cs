using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Veilward.Editor
{
    public static class FlameProjectileArt
    {
        private const string Master = "ArtSource/InkAndLanterns/Masters/FlameProjectile.png";
        private const string Atlas = "Assets/_Game/Art/Textures/FlameProjectile.png";
        private const string MaterialPath = "Assets/_Game/Resources/MAT_FlameProjectile.mat";
        private const int Cell = 128;

        [MenuItem("VEILWARD/Art/Import Flame Projectile")]
        public static void Import()
        {
            var source = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            var sheet = new Texture2D(Cell * 4, Cell * 4, TextureFormat.RGBA32, false);
            try
            {
                if (!source.LoadImage(File.ReadAllBytes(Master)) || source.width != 1254 || source.height != 1254)
                    throw new InvalidDataException(Master);
                // Выравниваем носы по оси полёта. Поля между рисунками защищают младшие mip-уровни.
                int[] axes = { 176, 469, 780, 1094 };
                for (int tile = 0; tile < 16; tile++)
                {
                    int column = tile % 4, row = tile / 4;
                    int cx = 157 + column * 314, cy = axes[row];
                    for (int y = 0; y < Cell; y++)
                    for (int x = 0; x < Cell; x++)
                    {
                        // Две половины ячейки искры занимают уголь и мягкая засветка фонаря.
                        float dx = (x + .5f) / Cell - .5f;
                        float dy = (y + .5f) / Cell - .5f;
                        Color pixel;
                        if (tile == 14 && y < Cell / 2)
                        {
                            float r = new Vector2(dx, 2 * dy + .5f).magnitude;
                            float glow = Mathf.Clamp01(1 - 5 * r * r);
                            pixel = new Color(1f, .52f, .09f, glow * glow * glow);
                        }
                        else
                        {
                            float sx = dx * (tile == 14 ? 220 : 356);
                            float sy = tile == 14 ? (dy - .25f) * 302 : dy * 356;
                            pixel = Mathf.Abs(sx) >= 153 || Mathf.Abs(sy) >= 150 ? Color.clear :
                                source.GetPixelBilinear((cx + sx) / source.width, 1 - (cy - sy) / source.height);
                        }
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
