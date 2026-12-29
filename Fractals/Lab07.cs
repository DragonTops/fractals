using System;
using System.Collections;
using System.Collections.Generic;

namespace Fractals
{
    public struct Band
    {
        public readonly int Start, End;
        public Band(int start, int end) { Start = start; End = end; }
    }

    public sealed class Bands : IEnumerable<Band>
    {
        private readonly int height, step;
        public Bands(int height, int step)
        {
            if (height < 1 || step < 1) throw new ArgumentOutOfRangeException();
            this.height = height;
            this.step = step;
        }
        public IEnumerator<Band> GetEnumerator()
        {
            for (int y = 0; y < height; y += step)
                yield return new Band(y, Math.Min(y + step, height));
        }
        IEnumerator IEnumerable.GetEnumerator() { return GetEnumerator(); }
    }

    public interface ICommand
    {
        Options Execute(Options previous);
    }

    public sealed class ZoomCommand : ICommand
    {
        private readonly double x, y, factor;
        public ZoomCommand(double x, double y, double factor)
        {
            this.x = x;
            this.y = y;
            this.factor = factor;
        }
        public Options Execute(Options previous)
        {
            Options next = previous.Copy();
            next.X = previous.Real(x);
            next.Y = previous.Imag(y);
            next.Span *= factor;
            Validation.Check(next);
            return next;
        }
    }
}
