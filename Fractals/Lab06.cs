using System.Threading;

namespace Fractals
{
    // Массив, возвращённый полем, клиент читает без изменения.
    public interface IField
    {
        int[] Calculate(Options o, CancellationToken token);
    }

    public sealed class FieldProxy : IField
    {
        private readonly IField source;
        private Options last;
        private int[] values;
        public int Hits { get; private set; }
        public FieldProxy(IField source) { this.source = source; }

        private bool Matches(Options o)
        {
            return last != null && last.Kind == o.Kind && last.Width == o.Width
                && last.Height == o.Height && last.Iterations == o.Iterations
                && last.X == o.X && last.Y == o.Y && last.Span == o.Span
                && last.JuliaX == o.JuliaX && last.JuliaY == o.JuliaY;
        }

        public int[] Calculate(Options o, CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            lock (source)
            {
                if (Matches(o))
                {
                    Hits++;
                    return values;
                }
                int[] next = source.Calculate(o, token);
                token.ThrowIfCancellationRequested();
                last = o.Copy();
                values = next;
                return values;
            }
        }
    }
}
