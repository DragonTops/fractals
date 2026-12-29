using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Threading;

namespace Fractals
{
    public sealed class Palette
    {
        private readonly int[] colors = new int[256];

        internal Palette(int[] stops)
        {
            for (int i = 0; i < 256; i++)
            {
                double pos = i * (stops.Length - 1) / 255.0;
                int left = Math.Min((int)pos, stops.Length - 2);
                Color a = Color.FromArgb(stops[left]), b = Color.FromArgb(stops[left + 1]);
                double t = pos - left;
                colors[i] = Color.FromArgb((int)(a.R + (b.R - a.R) * t),
                    (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t)).ToArgb();
            }
        }

        public int ColorAt(int i) { return colors[i]; }
    }

    public sealed class PalettePool
    {
        public static readonly string[] Names = {
            "Океан", "Медь", "Северное сияние", "Графит", "Слива", "Песок", "Лёд"
        };
        private static readonly int[][] Stops = {
            new [] { 0x091326, 0x153779, 0x10a8bb, 0xf2f9ce, 0xfc9646, 0x682b56 },
            new [] { 0x160d17, 0x662840, 0xce552b, 0xf7a757, 0xfff0cc },
            new [] { 0x071720, 0x083c51, 0x16b884, 0xd5ff80, 0xc3b7ff },
            new [] { 0x101010, 0x595959, 0xffffff, 0x868686, 0x121212 },
            new [] { 0x130c28, 0x542a8b, 0xe2589a, 0xffca99, 0xfff2e7 },
            new [] { 0x261710, 0x914721, 0xd59d56, 0xf5ebca, 0x177376 },
            new [] { 0x070b22, 0x3f4893, 0x88cff7, 0xf4ffff, 0x5ca7ac }
        };
        private readonly Dictionary<int, Palette> cache = new Dictionary<int, Palette>();
        public Palette Get(int id)
        {
            lock (cache)
            {
                if (!cache.ContainsKey(id)) cache.Add(id, new Palette(Stops[id]));
                return cache[id];
            }
        }
    }

    public sealed class RenderFacade
    {
        private readonly IField field;
        private readonly PalettePool pool = new PalettePool();

        public RenderFacade() : this(new FieldProxy(new FieldEngine())) { }
        public RenderFacade(IField field) { this.field = field; }

        public Bitmap Render(Options o, CancellationToken token)
        {
            Validation.Check(o);
            int[] values = field.Calculate(o, token);
            Palette palette = pool.Get(o.Palette);
            int[] pens = new int[o.Iterations + 1];
            for (int k = 0; k < o.Iterations; k++)
            {
                double point = Math.Pow(k / (double)o.Iterations, 0.47 / o.Contrast);
                pens[k] = palette.ColorAt((int)(point * 255));
            }
            pens[o.Iterations] = Color.FromArgb(6, 9, 17).ToArgb();
            int[] pixels = new int[values.Length];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = pens[values[i]];
            token.ThrowIfCancellationRequested();
            var bmp = new Bitmap(o.Width, o.Height, PixelFormat.Format32bppArgb);
            try
            {
                var rect = new Rectangle(0, 0, o.Width, o.Height);
                var bits = bmp.LockBits(rect, ImageLockMode.WriteOnly, bmp.PixelFormat);
                try { Marshal.Copy(pixels, 0, bits.Scan0, pixels.Length); }
                finally { bmp.UnlockBits(bits); }
                using (var g = Graphics.FromImage(bmp))
                    Overlay(new GdiAdapter(g), o).Draw(o);
                return bmp;
            }
            catch { bmp.Dispose(); throw; }
        }

        public ILayer Overlay(ICanvas canvas, Options o)
        {
            var layers = new LayerGroup();
            if (o.Axes) layers.Add(new Axes(canvas));
            if (o.Caption) layers.Add(new Caption(canvas));
            if (o.Frame) return new BorderLayer(layers, canvas);
            return layers;
        }
    }
}
