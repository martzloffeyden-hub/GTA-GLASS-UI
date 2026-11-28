using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using GlassUI;

// Offline demo and preview renderer: draws a sample screen with the real Glass widgets onto a GDI+ backend, so the
// look can be reviewed as a PNG without launching GTA V.   usage: GlassDemo.exe <kit folder> <output.png>
public sealed class BitmapBackend : ISpriteBackend
{
    private readonly Graphics gr;
    private readonly float scale, width;
    private readonly Dictionary<string, Bitmap> cache = new Dictionary<string, Bitmap>(StringComparer.OrdinalIgnoreCase);
    public int Calls;

    public BitmapBackend(Graphics g, int pxW, int pxH)
    {
        gr = g;
        scale = pxH / 720f;
        width = pxW / scale;
        gr.InterpolationMode = InterpolationMode.Bilinear;
        gr.PixelOffsetMode = PixelOffsetMode.Half;
        gr.CompositingQuality = CompositingQuality.HighQuality;
    }

    public float Width { get { return width; } }
    public float Height { get { return 720f; } }
    public bool Exists(string path) { return cache.ContainsKey(path) || File.Exists(path); }

    public void Draw(string path, float x, float y, float w, float h, Color tint)
    {
        Bitmap bmp;
        if (!cache.TryGetValue(path, out bmp))
        {
            if (!File.Exists(path)) { Console.WriteLine("MISSING " + path); cache[path] = null; return; }
            bmp = new Bitmap(path);
            cache[path] = bmp;
        }
        if (bmp == null) return;
        int x1 = (int)Math.Round(x * scale), y1 = (int)Math.Round(y * scale);
        int x2 = (int)Math.Round((x + w) * scale), y2 = (int)Math.Round((y + h) * scale);
        if (x2 <= x1 || y2 <= y1) return;
        ColorMatrix cm = new ColorMatrix(new float[][] {
            new float[] { tint.R / 255f, 0, 0, 0, 0 },
            new float[] { 0, tint.G / 255f, 0, 0, 0 },
            new float[] { 0, 0, tint.B / 255f, 0, 0 },
            new float[] { 0, 0, 0, tint.A / 255f, 0 },
            new float[] { 0, 0, 0, 0, 1 } });
        using (ImageAttributes ia = new ImageAttributes())
        {
            ia.SetColorMatrix(cm);
            ia.SetWrapMode(WrapMode.TileFlipXY);
            gr.DrawImage(bmp, new Rectangle(x1, y1, x2 - x1, y2 - y1), 0, 0, bmp.Width, bmp.Height, GraphicsUnit.Pixel, ia);
        }
        Calls++;
    }
}

public static class GlassDemo
{
    public static int Main(string[] args)
    {
        if (args.Length < 2) { Console.WriteLine("usage: GlassDemo.exe <kit folder> <output.png>"); return 2; }
        string kit = args[0], output = args[1];
        const int W = 1920, H = 1080;
        using (Bitmap bmp = new Bitmap(W, H, PixelFormat.Format32bppArgb))
        using (Graphics gr = Graphics.FromImage(bmp))
        {
            // a stand-in for the game scene: a sunset gradient with some soft blobs
            using (LinearGradientBrush sky = new LinearGradientBrush(new Rectangle(0, 0, W, H), Color.FromArgb(255, 252, 196, 128), Color.FromArgb(255, 52, 70, 112), 75f))
                gr.FillRectangle(sky, 0, 0, W, H);
            Random r = new Random(7);
            for (int i = 0; i < 40; i++)
                using (SolidBrush b = new SolidBrush(Color.FromArgb(r.Next(30, 90), r.Next(10, 60), r.Next(10, 60), r.Next(40, 90))))
                    gr.FillRectangle(b, r.Next(-40, W), r.Next(H / 3, H), r.Next(40, 170), r.Next(80, 500));

            BitmapBackend backend = new BitmapBackend(gr, W, H);
            Glass g = new Glass(backend, kit);
            g.BeginFrame();

            // a panel with a title, wrapped text, chips and a progress bar
            g.Panel(40f, 40f, 420f, 250f);
            g.Badge("bolt", 76f, 80f, 34f, Tok.Blue);
            g.Text("Glass UI kit", 104f, 64f, Tok.SizeTitle, Tok.TextPrimary, GFont.Semi);
            g.Text("Panels, chips, badges and text drawn from textures.", 104f, 86f, Tok.SizeCaption, Tok.TextSecondary, GFont.Text);
            float y = 112f;
            foreach (string line in g.Wrap("Every widget is a few sprites, so it stays cheap in game and looks the same at any screen size.", Tok.SizeBody, GFont.Text, 380f, 3))
            {
                g.Text(line, 60f, y, Tok.SizeBody, Tok.TextSecondary, GFont.Text);
                y += g.LineHeight(Tok.SizeBody, GFont.Text);
            }
            float x = 60f;
            x += g.Chip("Chip", x, 190f, Tok.Blue, false) + 8f;
            x += g.Chip("Solid", x, 190f, Tok.Violet, true) + 8f;
            g.StatusChip("Ready", x, 190f, Tok.Green);
            g.Progress(60f, 226f, 380f, 8f, 0.62f, Tok.Cyan);
            g.KeyHint("Enter", "confirm", 60f, 252f);

            // a row of cards with badges
            string[] icons = { "car", "plane", "flame", "heartpulse", "shield" };
            Color[] tones = { Tok.Blue, Tok.Cyan, Tok.Orange, Tok.Red, Tok.Green };
            for (int i = 0; i < icons.Length; i++)
            {
                float cx = 40f + i * 84f;
                g.Card(cx, 316f, 76f, 76f);
                g.Badge(icons[i], cx + 38f, 354f, 38f, tones[i]);
            }

            // a text field and a pill button
            g.Field(40f, 412f, 300f, 28f);
            g.Text("Search...", 52f, 418f, Tok.SizeBody, Tok.TextTertiary, GFont.Text);
            g.Pill(352f, 412f, 108f, 28f, Tok.Blue);
            g.Text("Apply", 406f, 418f, Tok.SizeBody, Tok.TextPrimary, GFont.Semi, GAlign.Center);

            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(output)));
            bmp.Save(output, ImageFormat.Png);
            Console.WriteLine("draw calls=" + backend.Calls + " skippedGlyphs=" + g.SkippedGlyphs);
        }
        return 0;
    }
}
