using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace Fractals
{
    public interface ICanvas
    {
        void Line(float x1, float y1, float x2, float y2);
        void Text(string text, int x, int y);
    }

    // Graphics принадлежит вызывающему коду.
    public sealed class GdiAdapter : ICanvas
    {
        private readonly Graphics target;
        public GdiAdapter(Graphics g) { target = g; }

        public void Line(float x1, float y1, float x2, float y2)
        {
            using (var pen = new Pen(Color.FromArgb(180, 255, 255, 255), 1.5f))
                target.DrawLine(pen, x1, y1, x2, y2);
        }

        public void Text(string text, int x, int y)
        {
            using (var font = new Font(FontFamily.GenericSansSerif, 10f))
            using (var brush = new SolidBrush(Color.FromArgb(185, 15, 20, 32)))
            {
                var size = target.MeasureString(text, font);
                target.FillRectangle(brush, x, y, size.Width + 12, size.Height + 6);
                target.DrawString(text, font, Brushes.White, x + 6, y + 3);
            }
        }
    }

    public sealed class CountingCanvas : ICanvas
    {
        public int Lines { get; private set; }
        public int Labels { get; private set; }
        public void Line(float x1, float y1, float x2, float y2) { Lines++; }
        public void Text(string text, int x, int y) { Labels++; }
    }

    public abstract class Mark : ILayer
    {
        protected readonly ICanvas canvas;
        protected Mark(ICanvas c) { canvas = c; }
        public abstract void Draw(Options o);
    }

    public sealed class Axes : Mark
    {
        public Axes(ICanvas c) : base(c) { }
        public override void Draw(Options o)
        {
            double x = o.Width / 2.0 - o.X * o.Width / o.Span;
            double y = o.Height / 2.0 + o.Y * o.Width / o.Span;
            if (x >= 0 && x < o.Width) canvas.Line((float)x, 0, (float)x, o.Height - 1);
            if (y >= 0 && y < o.Height) canvas.Line(0, (float)y, o.Width - 1, (float)y);
        }
    }

    public sealed class Caption : Mark
    {
        public Caption(ICanvas c) : base(c) { }
        public override void Draw(Options o)
        {
            canvas.Text(FormulaCreator.All[o.Kind].Name, 10, 10);
        }
    }
}
