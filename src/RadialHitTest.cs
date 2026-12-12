using System;
using Il2Cpp;
using UnityEngine;

namespace SmartRadialMenu;

internal static class RadialHitTest
{
    private const int SampleSize = 128;
    private static Texture opacityAtlas;
    private static RectInt opacityRegion;
    private static Color32[] opacityPixels;

    internal static bool ContainsPointer(RadialMenuArm arm, Vector3 pointer)
    {
        var background = arm.m_BG;
        if (!background || !background.mainTexture)
            throw new InvalidOperationException("The radial segment has no background texture.");
        var uiCamera = UICamera.FindCameraForLayer(background.gameObject.layer);
        if (!uiCamera || !uiCamera.cachedCamera)
            throw new InvalidOperationException("The radial UI camera was not found.");

        var transform = background.transform;
        var plane = new Plane(transform.forward, transform.position);
        Ray ray = uiCamera.cachedCamera.ScreenPointToRay(pointer);
        if (!plane.Raycast(ray, out float distance))
            return false;

        Vector2 point = transform.InverseTransformPoint(ray.GetPoint(distance));
        var bounds = background.drawingDimensions;
        float width = bounds.z - bounds.x;
        float height = bounds.w - bounds.y;
        if (width <= 0 || height <= 0)
            return false;

        float x = (point.x - bounds.x) / width;
        float y = (point.y - bounds.y) / height;
        if (x < 0 || x >= 1 || y < 0 || y >= 1)
            return false;
        var flip = background.flip;
        if (flip is UIBasicSprite.Flip.Horizontally or UIBasicSprite.Flip.Both)
            x = 1f - x;
        if (flip is UIBasicSprite.Flip.Vertically or UIBasicSprite.Flip.Both)
            y = 1f - y;

        int column = Mathf.Min((int)(x * SampleSize), SampleSize - 1);
        int row = Mathf.Min((int)(y * SampleSize), SampleSize - 1);
        return GetOpacity(background)[row * SampleSize + column].a >= 64;
    }

    private static Color32[] GetOpacity(UISprite background)
    {
        // The native mouse index also includes the space outside the ring. Sample the existing sprite once.
        var atlas = background.mainTexture;
        var sprite = background.GetAtlasSprite();
        if (sprite == null || sprite.width <= 0 || sprite.height <= 0)
            throw new InvalidOperationException("The radial segment atlas entry was not found.");
        var region = new RectInt(sprite.x, sprite.y, sprite.width, sprite.height);
        if (opacityAtlas == atlas && opacityRegion == region && opacityPixels != null)
            return opacityPixels;

        var scale = new Vector2((float)region.width / atlas.width, (float)region.height / atlas.height);
        var offset = new Vector2((float)region.x / atlas.width, 1f - (float)region.yMax / atlas.height);
        var previous = RenderTexture.active;
        var target = RenderTexture.GetTemporary(SampleSize, SampleSize, 0, RenderTextureFormat.ARGB32);
        Texture2D image = null;
        try
        {
            image = new Texture2D(SampleSize, SampleSize, TextureFormat.RGBA32, false);
            Graphics.Blit(atlas, target, scale, offset);
            RenderTexture.active = target;
            image.ReadPixels(new Rect(0, 0, SampleSize, SampleSize), 0, 0, false);
            var source = image.GetPixels32();
            var pixels = new Color32[source.Length];
            source.CopyTo(pixels, 0);
            opacityAtlas = atlas;
            opacityRegion = region;
            opacityPixels = pixels;
            return pixels;
        }
        finally
        {
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(target);
            if (image)
                UnityEngine.Object.Destroy(image);
        }
    }
}
