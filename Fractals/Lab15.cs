using System;
using System.Collections.Concurrent;
using System.Threading;
using System.Threading.Tasks;

namespace Fractals
{
    public sealed class FieldEngine : IField
    {
        private readonly int workers;
        public FieldEngine() : this(Math.Min(8, Environment.ProcessorCount)) { }
        public FieldEngine(int count)
        {
            if (count < 1 || count > 32) throw new ArgumentOutOfRangeException("count");
            workers = count;
        }

        public int[] Calculate(Options o, CancellationToken token)
        {
            Validation.Check(o);
            token.ThrowIfCancellationRequested();
            IFormula formula = FormulaCreator.All[o.Kind].Create(o);
            int[] field = new int[o.Width * o.Height];
            using (var queue = new BlockingCollection<Band>())
            {
                Task[] tasks = new Task[workers];
                for (int i = 0; i < tasks.Length; i++)
                    tasks[i] = Task.Run(() =>
                    {
                        foreach (Band band in queue.GetConsumingEnumerable(token))
                        {
                            for (int row = band.Start; row < band.End; row++)
                            {
                                token.ThrowIfCancellationRequested();
                                double y = o.Imag(row);
                                int offset = row * o.Width;
                                for (int x = 0; x < o.Width; x++)
                                    field[offset + x] = formula.Sample(o.Real(x), y, o.Iterations);
                            }
                        }
                    }, token);

                foreach (Band band in new Bands(o.Height, 16)) queue.Add(band);
                queue.CompleteAdding();
                try { Task.WaitAll(tasks); }
                catch (AggregateException e)
                {
                    if (token.IsCancellationRequested)
                        throw new OperationCanceledException(token);
                    throw e.Flatten().InnerExceptions[0];
                }
                token.ThrowIfCancellationRequested();
            }
            return field;
        }
    }
}
