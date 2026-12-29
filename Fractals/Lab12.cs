using System;
using System.Drawing;
using System.Threading;
using System.Threading.Tasks;

namespace Fractals
{
    public interface IEditorView
    {
        void ShowOptions(Options o);
        void SetState(JobState state, bool canUndo);
        void ShowFrame(Bitmap image);
        void Report(string message);
    }

    public sealed class EditorPresenter
    {
        private readonly IEditorView view;
        private readonly EditorMediator editor;
        private readonly RenderFacade renderer = new RenderFacade();
        private readonly Job job = new Job();
        private CancellationTokenSource pending;

        public EditorPresenter(IEditorView view, Options initial)
        {
            this.view = view;
            editor = new EditorMediator(initial);
            job.Changed += s => view.SetState(s, editor.CanUndo);
        }

        public bool Busy { get { return job.State.Busy; } }
        public Options Current { get { return editor.Current; } }

        public void Cancel()
        {
            if (pending != null) pending.Cancel();
        }

        public Task Update(Options next)
        {
            if (Busy) throw new InvalidOperationException();
            editor.Apply(next);
            return Refresh();
        }

        public Task Zoom(double x, double y, double ratio)
        {
            if (Busy) throw new InvalidOperationException();
            editor.Run(new ZoomCommand(x, y, ratio));
            return Refresh();
        }

        public Task Undo()
        {
            if (Busy) throw new InvalidOperationException();
            editor.Undo();
            return Refresh();
        }

        public async Task Refresh()
        {
            if (Busy) return;
            Options o = editor.Current;
            view.ShowOptions(o.Copy());
            pending = new CancellationTokenSource();
            CancellationToken token = pending.Token;
            job.Start();
            bool done = false;
            try
            {
                Bitmap result = await Task.Run(() => renderer.Render(o, token), token);
                if (token.IsCancellationRequested)
                {
                    result.Dispose();
                    token.ThrowIfCancellationRequested();
                }
                view.ShowFrame(result);
                done = true;
            }
            catch (OperationCanceledException) { view.Report("Расчёт отменён."); }
            catch (Exception e) { view.Report(e.Message); }
            finally
            {
                pending.Dispose();
                pending = null;
                job.Finish(done);
            }
        }
    }
}
