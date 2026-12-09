#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

/// <summary>
/// 丢进 Assets/Resources/art/ 的图，自动按像素画设置导入：
/// PPU 16、Point 过滤、不压缩、不生成 Mipmap。
/// 省得你一张一张手动调。
/// </summary>
public class ArtImporter : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        string p = assetPath.Replace('\\', '/');
        if (!p.Contains("/Resources/art/")) return;

        var ti = (TextureImporter)assetImporter;
        ti.textureType = TextureImporterType.Sprite;
        ti.spriteImportMode = SpriteImportMode.Single;
        ti.spritePixelsPerUnit = 16;
        ti.filterMode = FilterMode.Point;
        ti.textureCompression = TextureImporterCompression.Uncompressed;
        ti.mipmapEnabled = false;
        ti.alphaIsTransparency = true;
        ti.wrapMode = TextureWrapMode.Clamp;
    }
}
#endif
