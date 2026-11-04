using UnityEditor;
using UnityEngine;

public class PixelSpriteImporter : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith("Assets/Sprites/Pixel/")) return;

        var ti = (TextureImporter)assetImporter;
        ti.textureType = TextureImporterType.Sprite;
        ti.spriteImportMode = SpriteImportMode.Single;
        ti.spritePixelsPerUnit = 32;
        ti.filterMode = FilterMode.Point;
        ti.mipmapEnabled = false;
        ti.alphaIsTransparency = true;
        ti.textureCompression = TextureImporterCompression.Uncompressed;

        var s = new TextureImporterSettings();
        ti.ReadTextureSettings(s);

        if (assetPath.Contains("/floor_"))
        {
            // Lantai: dipakai sebagai Tiled, jadi harus FullRect, Repeat, dan pivot di tengah.
            ti.wrapMode = TextureWrapMode.Repeat;
            s.spriteMeshType = SpriteMeshType.FullRect;
            s.spriteAlignment = (int)SpriteAlignment.Center;
        }
        else
        {
            ti.wrapMode = TextureWrapMode.Clamp;
            s.spriteAlignment = (int)SpriteAlignment.BottomCenter;
        }

        ti.SetTextureSettings(s);
    }
}
