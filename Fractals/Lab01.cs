using System;

namespace Fractals
{
    // Один набор начальных значений. Редактор получает собственную копию.
    public sealed class Defaults
    {
        public static readonly Defaults Instance = new Defaults();
        private Defaults() { }

        public Options Create()
        {
            return new Options {
                Width = 960, Height = 640, Iterations = 128,
                X = -0.5, Y = 0, Span = 3.8, Kind = 0, Palette = 0,
                JuliaX = -0.745, JuliaY = 0.113, Contrast = 1.0,
                Axes = false, Caption = false, Frame = false
            };
        }
    }

    public sealed class OptionsBuilder
    {
        private readonly Options draft = Defaults.Instance.Create();

        public OptionsBuilder Size(int w, int h)
        {
            draft.Width = w;
            draft.Height = h;
            return this;
        }

        public OptionsBuilder View(double x, double y, double span)
        {
            draft.X = x;
            draft.Y = y;
            draft.Span = span;
            return this;
        }

        public OptionsBuilder Style(int kind, int palette, int steps)
        {
            draft.Kind = kind;
            draft.Palette = palette;
            draft.Iterations = steps;
            return this;
        }

        public Options Build()
        {
            Validation.Check(draft);
            return draft.Copy();
        }
    }
}
