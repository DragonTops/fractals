using System;

namespace Fractals
{
    // В настройках только числа и флаги, поэтому копирования полей достаточно.
    public sealed class Options
    {
        public int Width, Height, Iterations, Kind, Palette;
        public double X, Y, Span, JuliaX, JuliaY, Contrast;
        public bool Axes, Caption, Frame;

        public Options Copy()
        {
            return (Options)MemberwiseClone();
        }

        public double Real(double pixel)
        {
            return X + (pixel + 0.5 - Width / 2.0) * (Span / Width);
        }

        public double Imag(double pixel)
        {
            return Y - (pixel + 0.5 - Height / 2.0) * (Span / Width);
        }
    }

    public abstract class FormulaCreator
    {
        public abstract IFormula Create(Options o);
        public abstract string Name { get; }
        public virtual Options Initial()
        {
            return Defaults.Instance.Create();
        }

        public static readonly FormulaCreator[] All = {
            new MandelbrotCreator(), new JuliaCreator(), new ShipCreator(),
            new TricornCreator(), new CubicCreator(), new CarpetCreator()
        };
    }

    public sealed class MandelbrotCreator : FormulaCreator
    {
        public override string Name { get { return "Мандельброт"; } }
        public override IFormula Create(Options o) { return new Mandelbrot(); }
    }

    public abstract class CenteredCreator : FormulaCreator
    {
        public override Options Initial()
        {
            return new OptionsBuilder().View(0, 0, 4.6).Build();
        }
    }

    public sealed class JuliaCreator : CenteredCreator
    {
        public override string Name { get { return "Жюлиа"; } }
        public override IFormula Create(Options o) { return new Julia(o.JuliaX, o.JuliaY); }
    }

    public sealed class ShipCreator : FormulaCreator
    {
        public override string Name { get { return "Горящий корабль"; } }
        public override IFormula Create(Options o) { return new BurningShip(); }
        public override Options Initial()
        {
            return new OptionsBuilder().View(-0.45, 0.5, 4.1).Build();
        }
    }

    public sealed class TricornCreator : CenteredCreator
    {
        public override string Name { get { return "Трикорн"; } }
        public override IFormula Create(Options o) { return new Tricorn(); }
        public override Options Initial()
        {
            return new OptionsBuilder().View(-0.15, 0, 5.6).Build();
        }
    }

    public sealed class CubicCreator : CenteredCreator
    {
        public override string Name { get { return "Мультиброт (степень 3)"; } }
        public override IFormula Create(Options o) { return new Cubic(); }
    }

    public sealed class CarpetCreator : CenteredCreator
    {
        public override string Name { get { return "Ковёр Серпинского"; } }
        public override IFormula Create(Options o) { return new Carpet(); }
        public override Options Initial()
        {
            return new OptionsBuilder().View(0, 0, 3.3).Build();
        }
    }
}
