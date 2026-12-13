using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Veilward.Editor
{
    public static class StoneProjectileArt
    {
        private const string Atlas = "Assets/_Game/Art/Textures/StoneProjectile.png";
        private const string MaterialPath = "Assets/_Game/Resources/MAT_StoneProjectile.mat";

        [MenuItem("VEILWARD/Art/Import Stone Projectile")]
        public static void Import()
        {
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
