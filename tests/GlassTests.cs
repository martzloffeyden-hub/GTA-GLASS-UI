using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using GlassUI;

// Offline checks (no GTA) of the glass text layout. They need the generated UI kit (tools/make_assets.py): give its folder as
// the first argument or in GLASS_KIT_DIR; without it the kit-dependent checks are skipped. Exit 0 = pass.
public static class GlassTests
{
    private static int passed, failed;

    private static void Check(bool ok, string name)
    {
        if (ok) passed++;
        else { failed++; Console.WriteLine("FAIL " + name); }
    }

    private sealed class CountingBackend : ISpriteBackend
    {
        public readonly Dictionary<string, int> PerFile = new Dictionary<string, int>();
        public float Width { get { return 1280f; } }
        public float Height { get { return 720f; } }
        public bool Exists(string path) { return true; }
        public void Draw(string path, float x, float y, float w, float h, Color tint)
        {
            int n; PerFile.TryGetValue(path, out n); PerFile[path] = n + 1;
        }
    }

    public static int Main(string[] args)
    {
        string kit = args.Length > 0 ? args[0] : Environment.GetEnvironmentVariable("GLASS_KIT_DIR");
        // pure helpers need no kit
        Check(Glass.Approach(0f, 1f, 1f, 50f) > 0.99f && Glass.Approach(0f, 1f, 0f, 50f) == 0f, "approach");
        Check(new GRect(0, 0, 10, 10).Contains(5, 5) && !new GRect(0, 0, 10, 10).Contains(11, 5), "rect contains");
        if (string.IsNullOrEmpty(kit) || !Directory.Exists(kit))
        {
            Console.WriteLine("SKIPPED kit-dependent checks (no UI kit folder)");
            Console.WriteLine("passed=" + passed + " failed=" + failed);
            return failed == 0 ? 0 : 1;
        }

        CountingBackend be = new CountingBackend();
        Glass g = new Glass(be, kit);
        Check(g.Measure("abc", 11.5f, GFont.Text) > 0f && g.Measure("", 11.5f, GFont.Text) == 0f, "measure");
        Check(Math.Abs(g.Measure("abcdef", 23f, GFont.Text) - 2f * g.Measure("abcdef", 11.5f, GFont.Text)) < 0.01f, "measure scales linearly");
        Check(g.Measure("3 447", 10f, GFont.Text) == g.Measure("3" + (char)0x202F + "447", 10f, GFont.Text), "no-break space measured as space");
        string el = g.Ellipsize("A sentence that is much too long for the available space", 10f, GFont.Semi, 80f);
        Check(el.EndsWith("…") && g.Measure(el, 10f, GFont.Semi) <= 80f, "ellipsis fits");
        List<string> lines = g.Wrap("one two three four five six seven eight nine ten eleven twelve", 10f, GFont.Text, 60f, 2);
        Check(lines.Count == 2 && lines[1].EndsWith("…"), "wrap limited with ellipsis");
        g.BeginFrame();
        g.Text(new string('e', 200), 0, 0, 10f, Color.White, GFont.Text);
        int maxPerFile = 0;
        foreach (int v in be.PerFile.Values) maxPerFile = Math.Max(maxPerFile, v);
        Check(maxPerFile <= 64, "never more than 64 instances of a texture per frame (" + maxPerFile + ")");
        Check(g.SkippedGlyphs == 200 - 64 * 3, "overflow glyphs skipped, not crashed (" + g.SkippedGlyphs + ")");
        g.BeginFrame();
        Check(g.Chip("Chip", 0, 0, Tok.Blue, false) > 20f && g.StatusChip("Ready", 0, 0, Tok.Green) > 20f && g.KeyHint("E", "talk", 0, 0) > 10f, "widget widths");
        foreach (string icon in new[] { "bolt", "car", "plane", "flame", "heartpulse", "shield" })
            Check(File.Exists(Path.Combine(kit, @"icons\" + icon + ".png")), "icon exists " + icon);
        Console.WriteLine("passed=" + passed + " failed=" + failed);
        return failed == 0 ? 0 : 1;
    }
}
