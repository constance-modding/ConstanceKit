using System.Collections.Generic;
using System.IO;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ConstanceKit;

internal static class ModIcons
{
    private static readonly Dictionary<string, Sprite?> Cache = new();

    internal static Sprite? Load(string path)
    {
        if (Cache.TryGetValue(path, out Sprite? cached))
        {
            return cached;
        }

        Sprite? sprite = null;
        try
        {
            byte[] bytes = File.ReadAllBytes(path);
            Texture2D texture = new(2, 2);
            if (texture.LoadImage(bytes))
            {
                sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f), 100f);
            }
            else
            {
                Object.Destroy(texture);
            }
        }
        catch
        {
            sprite = null;
        }

        Cache[path] = sprite;
        return sprite;
    }

    internal static Sprite CreateFallback()
    {
        if (_fallback is not null)
        {
            return _fallback;
        }

        // A light ring on a transparent background: the carousel multiplies the sprite by its tint, so a
        // solid dark fill would render as a black box instead of taking the vanilla tint.
        const int size = 64;
        const float thickness = 6f;
        var pixels = new Color[size * size];
        Color transparent = new(0f, 0f, 0f, 0f);
        Color white = new(1f, 1f, 1f, 1f);
        float center = (size - 1) / 2f;
        float outer = size / 2f - 0.5f;
        float inner = outer - thickness;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = x - center;
                float dy = y - center;
                float distance = Mathf.Sqrt(dx * dx + dy * dy);
                pixels[y * size + x] = distance <= outer && distance >= inner ? white : transparent;
            }
        }

        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, mipChain: false);
        texture.SetPixels(pixels);
        texture.Apply();
        _fallback = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        return _fallback;
    }

    private static Sprite? _fallback;

    internal static void Clear()
    {
        Cache.Clear();
        if (_fallback is not null)
        {
            Object.Destroy(_fallback);
            _fallback = null;
        }
    }
}
