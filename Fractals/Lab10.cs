using System;

namespace Fractals
{
    public abstract class JobState
    {
        public abstract string Title { get; }
        public virtual bool CanSave { get { return false; } }
        public virtual bool Busy { get { return false; } }
        public virtual JobState Start() { return new Running(); }
        public virtual JobState Finish(bool ok) { throw new InvalidOperationException(); }
    }

    public sealed class Idle : JobState
    {
        public override string Title { get { return "Ожидание"; } }
    }

    public sealed class Running : JobState
    {
        public override string Title { get { return "Расчёт"; } }
        public override bool Busy { get { return true; } }
        public override JobState Start() { throw new InvalidOperationException("Расчёт уже запущен."); }
        public override JobState Finish(bool ok)
        {
            if (ok) return new Ready();
            return new Idle();
        }
    }

    public sealed class Ready : JobState
    {
        public override string Title { get { return "Готово"; } }
        public override bool CanSave { get { return true; } }
    }

    public sealed class Job
    {
        public JobState State { get; private set; }
        public event Action<JobState> Changed;

        public Job() { State = new Idle(); }
        public void Start() { Set(State.Start()); }
        public void Finish(bool ok) { Set(State.Finish(ok)); }

        private void Set(JobState state)
        {
            State = state;
            var listener = Changed;
            if (listener != null) listener(state);
        }
    }
}
