using System.Collections.Generic;

namespace Fractals
{
    public interface ILayer
    {
        void Draw(Options o);
    }

    public sealed class LayerGroup : ILayer
    {
        private readonly List<ILayer> children = new List<ILayer>();
        public void Add(ILayer layer) { children.Add(layer); }
        public void Draw(Options o)
        {
            foreach (ILayer layer in children) layer.Draw(o);
        }
    }

    public sealed class BorderLayer : ILayer
    {
        private readonly ILayer inner;
        private readonly ICanvas canvas;

        public BorderLayer(ILayer layer, ICanvas target)
        {
            inner = layer;
            canvas = target;
        }

        public void Draw(Options o)
        {
            inner.Draw(o);
            int right = o.Width - 5, bottom = o.Height - 5;
            canvas.Line(4, 4, right, 4);
            canvas.Line(right, 4, right, bottom);
            canvas.Line(right, bottom, 4, bottom);
            canvas.Line(4, bottom, 4, 4);
        }
    }
}
