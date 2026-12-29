using System;

namespace Fractals
{
    public interface IFormula
    {
        int Sample(double x, double y, int limit);
    }

    public abstract class EscapeFormula : IFormula
    {
        protected virtual void Start(double x, double y, out double a, out double b,
                                     out double cx, out double cy)
        {
            a = b = 0;
            cx = x;
            cy = y;
        }

        protected abstract void Step(ref double a, ref double b, double cx, double cy);

        public int Sample(double x, double y, int limit)
        {
            double a, b, cx, cy;
            Start(x, y, out a, out b, out cx, out cy);
            for (int n = 0; n < limit; n++)
            {
                if (a * a + b * b > 4) return n;
                Step(ref a, ref b, cx, cy);
            }
            return limit;
        }
    }

    public class Mandelbrot : EscapeFormula
    {
        protected override void Step(ref double a, ref double b, double cx, double cy)
        {
            double real = a * a - b * b + cx;
            b = 2 * a * b + cy;
            a = real;
        }
    }

    public sealed class Julia : Mandelbrot
    {
        private readonly double u, v;
        public Julia(double u, double v) { this.u = u; this.v = v; }
        protected override void Start(double x, double y, out double a, out double b,
                                      out double cx, out double cy)
        {
            a = x;
            b = y;
            cx = u;
            cy = v;
        }
    }

    public sealed class Tricorn : EscapeFormula
    {
        protected override void Step(ref double a, ref double b, double cx, double cy)
        {
            double real = a * a - b * b + cx;
            b = -2 * a * b + cy;
            a = real;
        }
    }

    public sealed class BurningShip : EscapeFormula
    {
        protected override void Step(ref double a, ref double b, double cx, double cy)
        {
            // Отражение по оси X разворачивает «корабль» над горизонтальной осью.
            double real = a * a - b * b + cx;
            b = -2 * Math.Abs(a * b) + cy;
            a = real;
        }
    }

    public sealed class Cubic : EscapeFormula
    {
        protected override void Step(ref double a, ref double b, double cx, double cy)
        {
            double real = a * (a * a - 3 * b * b) + cx;
            b = b * (3 * a * a - b * b) + cy;
            a = real;
        }
    }

    public sealed class Carpet : IFormula
    {
        public int Sample(double x, double y, int limit)
        {
            double u = (x + 1) / 2, v = (y + 1) / 2;
            if (u < 0 || u >= 1 || v < 0 || v >= 1) return 0;
            // После 16 делений детализация уже меньше пикселя при обычном масштабе.
            int depth = Math.Min(16, limit);
            for (int n = 0; n < depth; n++)
            {
                u *= 3;
                v *= 3;
                if ((int)u == 1 && (int)v == 1) return (n + 1) * limit / (depth + 1);
                u -= (int)u;
                v -= (int)v;
            }
            return limit;
        }
    }
}
