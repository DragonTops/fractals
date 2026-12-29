using System;
using System.Collections.Generic;

namespace Fractals
{
    public sealed class Scene
    {
        private Options current;
        public Scene(Options initial) { Replace(initial); }
        public Options Read() { return current.Copy(); }

        public sealed class Snapshot
        {
            private readonly Options saved;
            internal Snapshot(Options o) { saved = o.Copy(); }
            internal Options RestoreCopy() { return saved.Copy(); }
        }

        public Snapshot Save() { return new Snapshot(current); }
        public void Restore(Snapshot snap) { current = snap.RestoreCopy(); }

        public void Replace(Options o)
        {
            Validation.Check(o);
            current = o.Copy();
        }
    }

    // История и расчёт поля связаны через одного посредника.
    public sealed class EditorMediator
    {
        private readonly Scene scene;
        private readonly Stack<Scene.Snapshot> history = new Stack<Scene.Snapshot>();
        public EditorMediator(Options initial) { scene = new Scene(initial); }
        public Options Current { get { return scene.Read(); } }
        public bool CanUndo { get { return history.Count > 0; } }

        public void Apply(Options next)
        {
            var before = scene.Save();
            scene.Replace(next);
            history.Push(before);
        }

        public void Run(ICommand command) { Apply(command.Execute(Current)); }

        public void Undo()
        {
            if (CanUndo) scene.Restore(history.Pop());
        }

        public void SwitchKind(int kind)
        {
            Options o = Current;
            Options first = FormulaCreator.All[kind].Initial();
            o.Kind = kind;
            o.X = first.X;
            o.Y = first.Y;
            o.Span = first.Span;
            Apply(o);
        }
    }
}
