using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Text;

namespace GlassUI
{
    // Draws textured quads. Coordinates are virtual units: height = 720, width = 720 * aspect ratio.
    public interface ISpriteBackend
    {
        float Width { get; }
        float Height { get; }
        bool Exists(string path);
        void Draw(string path, float x, float y, float w, float h, Color tint);
    }

    public enum GFont { Text, Semi, Display }
    public enum GAlign { Left, Center, Right }

    public struct GRect
    {
        public float X, Y, W, H;
        public GRect(float x, float y, float w, float h) { X = x; Y = y; W = w; H = h; }
        public float Right { get { return X + W; } }
        public float Bottom { get { return Y + H; } }
        public bool Contains(float px, float py) { return px >= X && px <= X + W && py >= Y && py <= Y + H; }
    }

    public sealed class GlyphSet
    {
        public sealed class Glyph { public float Advance; public int CellW, CellH, Copies; }
        public int Px, Ascent, Descent, LineH, Pad;
        public float Space;
        public readonly Dictionary<int, Glyph> Glyphs = new Dictionary<int, Glyph>();

        public static GlyphSet Load(string metricsFile)
        {
            GlyphSet g = new GlyphSet();
            bool header = false;
            foreach (string raw in File.ReadAllLines(metricsFile))
            {
                string line = raw.Trim();
                if (line.Length == 0 || line[0] == '#') continue;
                string[] p = line.Split(' ');
                if (!header)
                {
                    g.Px = int.Parse(p[0]); g.Ascent = int.Parse(p[1]); g.Descent = int.Parse(p[2]);
                    g.LineH = int.Parse(p[3]); g.Pad = int.Parse(p[4]);
                    g.Space = float.Parse(p[5], CultureInfo.InvariantCulture);
                    header = true;
                    continue;
                }
                Glyph gl = new Glyph();
                gl.Advance = float.Parse(p[1], CultureInfo.InvariantCulture);
                gl.CellW = int.Parse(p[2]); gl.CellH = int.Parse(p[3]); gl.Copies = int.Parse(p[4]);
                g.Glyphs[int.Parse(p[0])] = gl;
            }
            return g;
        }
    }

    // Semantic design tokens (dark glass, judicious semantic tints).
    public static class Tok
    {
        public static readonly Color TextPrimary = Color.FromArgb(255, 248, 250, 252);
        public static readonly Color TextSecondary = Color.FromArgb(255, 190, 201, 217);
        public static readonly Color TextTertiary = Color.FromArgb(255, 140, 153, 173);
        public static readonly Color Blue = Color.FromArgb(255, 59, 130, 246);
        public static readonly Color Cyan = Color.FromArgb(255, 34, 211, 238);
        public static readonly Color Green = Color.FromArgb(255, 34, 197, 94);
        public static readonly Color Amber = Color.FromArgb(255, 245, 158, 11);
        public static readonly Color Red = Color.FromArgb(255, 239, 68, 68);
        public static readonly Color Violet = Color.FromArgb(255, 139, 92, 246);
        public static readonly Color Gold = Color.FromArgb(255, 234, 179, 8);
        public static readonly Color Orange = Color.FromArgb(255, 249, 115, 22);
        public static readonly Color Slate = Color.FromArgb(255, 148, 163, 184);
        public const float Pad = 12f, Gap = 8f, RadiusPanel = 18f, RadiusControl = 12f;
        public const float SizeTitle = 17f, SizeBody = 11.5f, SizeCaption = 9.5f, SizeLarge = 22f;
    }

    public sealed class Glass
    {
        private const int InstanceLimit = 64; // ScriptHookV: max instances of one texture per frame
        private readonly ISpriteBackend b;
        private readonly string root;
        private readonly Dictionary<GFont, GlyphSet> fonts = new Dictionary<GFont, GlyphSet>();
        private readonly Dictionary<string, float> radius = new Dictionary<string, float>();
        private readonly Dictionary<string, float> shadowPad = new Dictionary<string, float>();
        private readonly Dictionary<long, int> use = new Dictionary<long, int>();
        private readonly Dictionary<string, string> pathCache = new Dictionary<string, string>();
        private const float Scale = 2f;
        public float Opacity = 1f;            // global fade (open/close animations)
        public bool ReducedTransparency;      // accessibility: opaque panels
        public int SkippedGlyphs;

        public Glass(ISpriteBackend backend, string assetRoot)
        {
            b = backend;
            root = assetRoot;
            fonts[GFont.Text] = GlyphSet.Load(Path.Combine(root, @"glyphs\text\metrics.txt"));
            fonts[GFont.Semi] = GlyphSet.Load(Path.Combine(root, @"glyphs\semi\metrics.txt"));
            fonts[GFont.Display] = GlyphSet.Load(Path.Combine(root, @"glyphs\display\metrics.txt"));
            foreach (string raw in File.ReadAllLines(Path.Combine(root, "kit.txt")))
            {
                string[] p = raw.Trim().Split(' ');
                if (p.Length >= 3 && (p[0] == "nine" || p[0] == "three"))
                {
                    radius[p[1]] = float.Parse(p[2], CultureInfo.InvariantCulture);
                    if (p.Length >= 5 && p[3] == "pad") shadowPad[p[1]] = float.Parse(p[4], CultureInfo.InvariantCulture);
                }
            }
        }

        public float Width { get { return b.Width; } }
        public float Height { get { return b.Height; } }
        public void BeginFrame() { use.Clear(); }

        private string P(string rel)
        {
            string full;
            if (!pathCache.TryGetValue(rel, out full)) { full = Path.Combine(root, rel); pathCache[rel] = full; }
            return full;
        }

        private Color Fade(Color c)
        {
            if (Opacity >= 0.999f) return c;
            return Color.FromArgb(Clamp((int)(c.A * Opacity), 0, 255), c.R, c.G, c.B);
        }

        private static int Clamp(int v, int lo, int hi) { return v < lo ? lo : (v > hi ? hi : v); }

        public void Sprite(string rel, float x, float y, float w, float h, Color tint)
        {
            if (w <= 0f || h <= 0f) return;
            b.Draw(P(rel), x, y, w, h, Fade(tint));
        }

        public void Image(string absolutePath, float x, float y, float w, float h, Color tint)
        {
            if (w <= 0f || h <= 0f) return;
            b.Draw(absolutePath, x, y, w, h, Fade(tint));
        }

        // ------------------------------------------------------------------ 9 / 3 slice
        public void Nine(string style, float x, float y, float w, float h, Color tint)
        {
            float pad;
            if (shadowPad.TryGetValue(style, out pad)) { x -= pad; y -= pad; w += pad * 2; h += pad * 2; }
            float c = (radius.ContainsKey(style) ? radius[style] : 12f) + pad;
            c = Math.Min(c, Math.Min(w, h) * 0.5f);
            float mw = w - 2 * c, mh = h - 2 * c;
            string s = @"glass\" + style + "_";
            Sprite(s + "tl.png", x, y, c, c, tint);
            Sprite(s + "t.png", x + c, y, mw, c, tint);
            Sprite(s + "tr.png", x + w - c, y, c, c, tint);
            Sprite(s + "l.png", x, y + c, c, mh, tint);
            Sprite(s + "c.png", x + c, y + c, mw, mh, tint);
            Sprite(s + "r.png", x + w - c, y + c, c, mh, tint);
            Sprite(s + "bl.png", x, y + h - c, c, c, tint);
            Sprite(s + "b.png", x + c, y + h - c, mw, c, tint);
            Sprite(s + "br.png", x + w - c, y + h - c, c, c, tint);
        }

        public void Three(string style, float x, float y, float w, float h, Color tint)
        {
            float c = Math.Min(h * 0.5f, w * 0.5f);
            string s = @"glass\" + style + "_";
            Sprite(s + "l.png", x, y, c, h, tint);
            Sprite(s + "m.png", x + c, y, w - 2 * c, h, tint);
            Sprite(s + "r.png", x + w - c, y, c, h, tint);
        }

        // ------------------------------------------------------------------ composite widgets
        public void Panel(float x, float y, float w, float h)
        {
            Nine("shadow", x, y, w, h, Color.White);
            Nine(ReducedTransparency ? "panelsolid" : "panel", x, y, w, h, Color.White);
        }

        public void Card(float x, float y, float w, float h) { Nine("card", x, y, w, h, Color.White); }

        // Tinted glass highlight (selection / primary action), like a prominent Liquid Glass control.
        public void Pill(float x, float y, float w, float h, Color accent)
        {
            Nine("shadowsm", x, y, w, h, Color.FromArgb(150, 255, 255, 255));
            Nine("pill", x, y, w, h, accent);
        }

        public void Field(float x, float y, float w, float h) { Nine("field", x, y, w, h, Color.White); }

        public void CircleGlass(float cx, float cy, float d, Color tint) { Sprite(@"glass\circleglass.png", cx - d / 2, cy - d / 2, d, d, tint); }
        public void CircleSolid(float cx, float cy, float d, Color tint) { Sprite(@"glass\circlesolid.png", cx - d / 2, cy - d / 2, d, d, tint); }
        public void Dot(float cx, float cy, float d, Color tint) { Sprite(@"glass\dot.png", cx - d / 2, cy - d / 2, d, d, tint); }
        public void Glow(float cx, float cy, float d, Color tint) { Sprite(@"glass\glow.png", cx - d / 2, cy - d / 2, d, d, tint); }
        public void Line(float x, float y, float w, float h, Color tint) { Sprite(@"glass\px.png", x, y, w, h, tint); }

        public void Icon(string name, float cx, float cy, float size, Color tint)
        {
            Sprite(@"icons\" + name + ".png", cx - size / 2, cy - size / 2, size, size, tint);
        }

        // Icon inside a tinted glass disc (service badges, app icon).
        public void Badge(string icon, float cx, float cy, float d, Color accent)
        {
            CircleSolid(cx, cy, d, Color.FromArgb(70, accent));
            CircleGlass(cx, cy, d, accent);
            Icon(icon, cx, cy, d * 0.56f, Tok.TextPrimary);
        }

        // Capsule chip; returns its width.
        public float Chip(string text, float x, float y, Color accent, bool solid)
        {
            const float h = 18f, size = 9.5f;
            float tw = Measure(text, size, GFont.Semi);
            float w = tw + 18f;
            if (solid) Three("capsolid", x, y, w, h, Color.FromArgb(230, accent));
            else
            {
                Three("capsolid", x, y, w, h, Color.FromArgb(55, accent));
                Three("capglass", x, y, w, h, accent);
            }
            Text(text, x + 9f, y + (h - LineHeight(size, GFont.Semi)) / 2f, size, Tok.TextPrimary, GFont.Semi);
            return w;
        }

        public float StatusChip(string text, float x, float y, Color accent)
        {
            const float h = 18f, size = 9.5f;
            float tw = Measure(text, size, GFont.Semi);
            float w = tw + 26f;
            Three("capsolid", x, y, w, h, Color.FromArgb(48, accent));
            Three("capglass", x, y, w, h, Color.FromArgb(200, accent));
            Dot(x + 10f, y + h / 2f, 6f, accent);
            Text(text, x + 17f, y + (h - LineHeight(size, GFont.Semi)) / 2f, size, Tok.TextPrimary, GFont.Semi);
            return w;
        }

        public void Progress(float x, float y, float w, float h, float frac, Color accent)
        {
            Three("capsolid", x, y, w, h, Color.FromArgb(45, 255, 255, 255));
            frac = frac < 0f ? 0f : (frac > 1f ? 1f : frac);
            if (frac > 0.001f) Three("capsolid", x, y, Math.Max(h, w * frac), h, accent);
        }

        // Keyboard hint: [key] label. Returns width.
        public float KeyHint(string key, string label, float x, float y)
        {
            const float h = 16f, size = 9f;
            float kw = Math.Max(h, Measure(key, size, GFont.Semi) + 10f);
            Three("capsolid", x, y, kw, h, Color.FromArgb(40, 255, 255, 255));
            Three("capglass", x, y, kw, h, Color.FromArgb(170, 255, 255, 255));
            Text(key, x + kw / 2f, y + (h - LineHeight(size, GFont.Semi)) / 2f, size, Tok.TextPrimary, GFont.Semi, GAlign.Center);
            float lw = Text(label, x + kw + 5f, y + (h - LineHeight(size, GFont.Text)) / 2f, size, Tok.TextSecondary, GFont.Text);
            return kw + 5f + lw;
        }

        // ------------------------------------------------------------------ text
        private float Em(GFont f) { return fonts[f].Px / Scale; }

        // Numbers formatted with no-break spaces (U+00A0, U+202F, as in French locales) are drawn as ordinary spaces.
        private static bool IsSpace(char c) { return c == ' ' || c == (char)0x00A0 || c == (char)0x202F; }

        public float LineHeight(float size, GFont f)
        {
            GlyphSet g = fonts[f];
            return g.LineH / Scale * (size / Em(f));
        }

        public float Measure(string text, float size, GFont f)
        {
            if (string.IsNullOrEmpty(text)) return 0f;
            GlyphSet g = fonts[f];
            float k = size / Em(f) / Scale, w = 0f;
            foreach (char ch in text)
            {
                GlyphSet.Glyph gl;
                if (IsSpace(ch)) w += g.Space * k;
                else if (g.Glyphs.TryGetValue(ch, out gl)) w += gl.Advance * k;
                else if (g.Glyphs.TryGetValue('?', out gl)) w += gl.Advance * k;
            }
            return w;
        }

        public string Ellipsize(string text, float size, GFont f, float maxW)
        {
            if (string.IsNullOrEmpty(text) || maxW <= 0f || Measure(text, size, f) <= maxW) return text ?? "";
            string dots = "…";
            int lo = 0, hi = text.Length;
            while (lo < hi)
            {
                int mid = (lo + hi + 1) / 2;
                if (Measure(text.Substring(0, mid).TrimEnd() + dots, size, f) <= maxW) lo = mid; else hi = mid - 1;
            }
            return lo <= 0 ? dots : text.Substring(0, lo).TrimEnd() + dots;
        }

        public List<string> Wrap(string text, float size, GFont f, float maxW, int maxLines)
        {
            List<string> lines = new List<string>();
            if (string.IsNullOrEmpty(text) || maxLines <= 0) return lines;
            string[] words = text.Replace('\r', ' ').Replace('\n', ' ').Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < words.Length; i++)
            {
                string candidate = sb.Length == 0 ? words[i] : sb + " " + words[i];
                if (Measure(candidate, size, f) <= maxW || sb.Length == 0) { sb.Length = 0; sb.Append(candidate); continue; }
                lines.Add(sb.ToString());
                sb.Length = 0;
                sb.Append(words[i]);
                if (lines.Count == maxLines)
                {
                    lines[maxLines - 1] = Ellipsize(lines[maxLines - 1] + " " + string.Join(" ", words, i, words.Length - i), size, f, maxW);
                    return lines;
                }
            }
            if (sb.Length > 0) lines.Add(Ellipsize(sb.ToString(), size, f, maxW));
            return lines;
        }

        // Draws a single line whose box top is y. Returns the drawn width.
        public float Text(string text, float x, float y, float size, Color color, GFont f, GAlign align = GAlign.Left, float maxW = 0f)
        {
            if (string.IsNullOrEmpty(text)) return 0f;
            if (maxW > 0f) text = Ellipsize(text, size, f, maxW);
            GlyphSet g = fonts[f];
            float k = size / Em(f) / Scale;
            float width = Measure(text, size, f);
            float pen = align == GAlign.Left ? x : (align == GAlign.Center ? x - width / 2f : x - width);
            float padU = g.Pad * k;
            string dir = f == GFont.Text ? @"glyphs\text\" : (f == GFont.Semi ? @"glyphs\semi\" : @"glyphs\display\");
            foreach (char raw in text)
            {
                if (IsSpace(raw)) { pen += g.Space * k; continue; }
                GlyphSet.Glyph gl;
                int code = raw;
                if (!g.Glyphs.TryGetValue(code, out gl)) { code = '?'; if (!g.Glyphs.TryGetValue(code, out gl)) continue; }
                long key = ((long)f << 32) | (uint)code;
                int n;
                use.TryGetValue(key, out n);
                use[key] = n + 1;
                int copy = n / InstanceLimit;
                if (copy >= gl.Copies) { SkippedGlyphs++; pen += gl.Advance * k; continue; }
                string file = copy == 0 ? dir + code + ".png" : dir + code + "_" + copy + ".png";
                Sprite(file, pen - padU, y - padU, gl.CellW * k, gl.CellH * k, color);
                pen += gl.Advance * k;
            }
            return width;
        }

        // ------------------------------------------------------------------ motion helpers
        public static float Approach(float current, float target, float dt, float speed)
        {
            float t = 1f - (float)Math.Exp(-speed * Math.Max(0f, dt));
            return current + (target - current) * t;
        }

        public static float EaseOutCubic(float t) { t = t < 0f ? 0f : (t > 1f ? 1f : t); float u = 1f - t; return 1f - u * u * u; }
    }
}
