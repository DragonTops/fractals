using System;

namespace Fractals
{
    public abstract class Rule
    {
        private Rule next;
        public Rule Then(Rule following) { next = following; return next; }
        protected abstract void Inspect(Options o);
        public void Check(Options o)
        {
            Inspect(o);
            if (next != null) next.Check(o);
        }
    }

    public sealed class SizeRule : Rule
    {
        protected override void Inspect(Options o)
        {
            if (o.Width < 64 || o.Height < 64 || o.Width > 4096 || o.Height > 4096)
                throw new ArgumentException("Каждая сторона должна быть от 64 до 4096 пикселей.");
            if ((long)o.Width * o.Height > 10000000)
                throw new ArgumentException("Уменьшите поле до 10 миллионов пикселей.");
        }
    }

    public sealed class MathRule : Rule
    {
        protected override void Inspect(Options o)
        {
            if (o.Iterations < 8 || o.Iterations > 2000)
                throw new ArgumentException("Укажите от 8 до 2000 итераций.");
            if (!(o.Span >= 0.00000001 && o.Span <= 20 &&
                Math.Abs(o.X) <= 10 && Math.Abs(o.Y) <= 10 &&
                Math.Abs(o.JuliaX) <= 2 && Math.Abs(o.JuliaY) <= 2))
                throw new ArgumentException("Проверьте координаты и ширину области.");
        }
    }

    public sealed class StyleRule : Rule
    {
        protected override void Inspect(Options o)
        {
            if (o.Kind < 0 || o.Kind >= FormulaCreator.All.Length ||
                o.Palette < 0 || o.Palette >= PalettePool.Names.Length ||
                !(o.Contrast >= 0.3 && o.Contrast <= 3))
                throw new ArgumentException("Недопустимый вид, палитра или контраст.");
        }
    }

    public static class Validation
    {
        private static readonly Rule first = new SizeRule();
        static Validation() { first.Then(new MathRule()).Then(new StyleRule()); }

        public static void Check(Options o)
        {
            if (o == null) throw new ArgumentNullException("o");
            first.Check(o);
        }
    }
}
