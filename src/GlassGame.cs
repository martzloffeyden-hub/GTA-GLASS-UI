using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using GTA.UI;

namespace GlassUI
{
    // In-game backend: one ScriptHookVDotNet CustomSprite per texture file, drawn with ScaledDraw
    // (virtual 720-unit height, aspect-correct on any monitor). CustomSprite draws in call order.
    public sealed class GameBackend : ISpriteBackend
    {
        private readonly Dictionary<string, CustomSprite> sprites = new Dictionary<string, CustomSprite>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> missing = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly string uiRoot;
        private readonly int maxImages;
        private int images;
        private float px = 1.5f;

        public GameBackend(string uiRoot, int maxImages)
        {
            this.uiRoot = uiRoot;
            this.maxImages = maxImages;
        }

        public float Width { get { return Screen.ScaledWidth; } }
        public float Height { get { return 720f; } }
        public int LoadedImages { get { return images; } }

        // Call once per frame before drawing: pixel snapping avoids seams between 9-slice pieces.
        public void BeginFrame()
        {
            Size res = Screen.Resolution;
            px = res.Height > 0 ? res.Height / 720f : 1.5f;
        }

        public bool Exists(string path)
        {
            if (sprites.ContainsKey(path)) return true;
            if (missing.Contains(path)) return false;
            if (File.Exists(path)) return true;
            missing.Add(path);
            return false;
        }

        // Textures outside the UI kit (thumbnails) are capped: ScriptHookV cannot unload a texture.
        public bool CanLoadImage(string path)
        {
            return sprites.ContainsKey(path) || (images < maxImages && Exists(path));
        }

        private float Snap(float v) { return (float)Math.Round(v * px) / px; }

        public void Draw(string path, float x, float y, float w, float h, Color tint)
        {
            if (tint.A == 0) return;
            CustomSprite s;
            if (!sprites.TryGetValue(path, out s))
            {
                if (!Exists(path)) return;
                bool image = !path.StartsWith(uiRoot, StringComparison.OrdinalIgnoreCase);
                if (image && images >= maxImages) return;
                s = new CustomSprite(path, new SizeF(w, h), new PointF(x, y));
                sprites[path] = s;
                if (image) images++;
            }
            float x1 = Snap(x), y1 = Snap(y), x2 = Snap(x + w), y2 = Snap(y + h);
            if (x2 <= x1 || y2 <= y1) return;
            s.Position = new PointF(x1, y1);
            s.Size = new SizeF(x2 - x1, y2 - y1);
            s.Color = tint;
            s.ScaledDraw();
        }
    }
}
