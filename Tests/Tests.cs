using System;
using System.Collections.Generic;
using System.IO;
using System.Drawing;
using System.Linq;
using System.Threading;
using Fractals;

namespace Checks
{
    sealed class Preview : IEditorView, IDisposable
    {
        public Bitmap Image;
        public Options Options;
        public JobState State;
        public string Error;
        public void SetState(JobState state, bool canUndo) { State = state; }
        public void Report(string text) { Error = text; }
        public void ShowOptions(Options o) { Options = o; }
        public void ShowFrame(Bitmap b) { Dispose(); Image = b; }
        public void Dispose() { if (Image != null) Image.Dispose(); }
    }

    class Tests
    {
        static readonly CancellationToken None = CancellationToken.None;
        static readonly List<string> lines = new List<string>();
        static string temp;

        static void Expect(bool value)
        {
            if (!value) throw new Exception("Проверка не пройдена.");
        }

        static void Fails<T>(Action action) where T : Exception
        {
            try { action(); }
            catch (T) { return; }
            throw new Exception("Ожидалось исключение " + typeof(T).Name);
        }

        static Options Basic()
        {
            return new OptionsBuilder().Size(160, 101).Style(0, 0, 64).Build();
        }

        static void Check(int number)
        {
            Options o = Basic();
            string message;
            switch (number)
            {
                case 1:
                {
                    var b = new OptionsBuilder().Size(640, 480).View(-0.5, 0, 3.2);
                    var a = b.Build();
                    var c = b.Size(800, 600).Build();
                    Expect(a.Width == 640 && a.Height == 480 && c.Width == 800 && c.Height == 600);
                    Expect(ReferenceEquals(Defaults.Instance, Defaults.Instance));
                    message = "Первое поле 640 x 480, второе 800 x 600. Исходный профиль не изменился.";
                    break;
                }
                case 2:
                {
                    var copy = o.Copy();
                    copy.Kind = 1;
                    copy.Palette = 4;
                    Expect(o.Kind == 0 && o.Palette == 0);
                    var types = FormulaCreator.All.Select(f => f.Create(o).GetType()).Distinct();
                    Expect(types.Count() == 6 && FormulaCreator.All[1].Create(copy) is Julia);
                    message = "6 формул. Оригинал Мандельброт, копия Жюлиа.";
                    break;
                }
                case 3:
                {
                    var c = new CountingCanvas();
                    new Axes(c).Draw(o); new Caption(c).Draw(o);
                    Expect(c.Lines == 2 && c.Labels == 1);
                    using (var bitmap = new Bitmap(o.Width, o.Height))
                    using (var g = Graphics.FromImage(bitmap))
                    {
                        new Axes(new GdiAdapter(g)).Draw(o);
                        Expect(bitmap.GetPixel(0, 50).A > 0 || bitmap.GetPixel(0,51).A > 0);
                    }
                    message = "Две оси, одна подпись. Линия видна на растровом холсте.";
                    break;
                }
                case 4:
                {
                    var c = new CountingCanvas();
                    var inner = new LayerGroup(); inner.Add(new Axes(c));
                    var root = new LayerGroup(); root.Add(inner); root.Add(new Caption(c));
                    new BorderLayer(root,c).Draw(o);
                    Expect(c.Lines == 6 && c.Labels == 1);
                    message = "Две оси и четыре стороны рамки. Одна подпись.";
                    break;
                }
                case 5:
                {
                    var p = new PalettePool();
                    Expect(ReferenceEquals(p.Get(2),p.Get(2)) && !ReferenceEquals(p.Get(1),p.Get(2)));
                    Expect(PalettePool.Names.Length == 7);
                    using (var b = new RenderFacade().Render(o, None))
                        Expect(b.Width == 160 && b.Height == 101);
                    message = "Палитра 2 использована повторно. Размер 160 x 101.";
                    break;
                }
                case 6:
                {
                    var cache = new FieldProxy(new FieldEngine(2));
                    var first = cache.Calculate(o,None);
                    o.Palette = 3;
                    var second = cache.Calculate(o,None);
                    o.Span /= 2;
                    var third = cache.Calculate(o,None);
                    Expect(ReferenceEquals(first,second) && !ReferenceEquals(second,third) && cache.Hits == 1);
                    message = "Три запроса, два расчёта поля, одно попадание в кэш.";
                    break;
                }
                case 7:
                {
                    var zoom = new ZoomCommand(79.5,50,0.5).Execute(o);
                    Expect(zoom.Span == 1.9 && zoom.X == o.X && zoom.Y == o.Y);
                    var bands = new Bands(101,16).ToArray();
                    Expect(bands.Length == 7 && bands.Last().Start == 96 && bands.Last().End == 101);
                    Expect(bands.Sum(b => b.End-b.Start) == 101);
                    message = "Ширина области 3,8 -> 1,9. Семь полос, последняя содержит пять строк.";
                    break;
                }
                case 8:
                {
                    var wrong = o.Copy(); wrong.Width = 48;
                    Fails<ArgumentException>(()=>Validation.Check(wrong));
                    wrong = o.Copy(); wrong.Height = wrong.Width = 4096;
                    Fails<ArgumentException>(()=>Validation.Check(wrong));
                    wrong = o.Copy(); wrong.Iterations = 0;
                    Fails<ArgumentException>(()=>Validation.Check(wrong));
                    wrong = o.Copy(); wrong.Span = double.NaN;
                    Fails<ArgumentException>(()=>Validation.Check(wrong));
                    wrong = o.Copy(); wrong.Palette = 7;
                    Fails<ArgumentException>(()=>Validation.Check(wrong));
                    Validation.Check(o);
                    message = "Отклонены 5 ошибочных профилей, допустимый профиль принят.";
                    break;
                }
                case 9:
                {
                    var editor = new EditorMediator(o);
                    editor.Run(new ZoomCommand(79.5,50,0.5));
                    editor.SwitchKind(1);
                    editor.Undo(); Expect(editor.Current.Kind == 0 && editor.Current.Span == 1.9);
                    editor.Undo(); Expect(!editor.CanUndo && editor.Current.Span == 3.8);
                    editor.Undo(); Expect(editor.Current.Span == 3.8);
                    message = "Две отмены вернули исходный вид. Пустая история обработана.";
                    break;
                }
                case 10:
                {
                    var job = new Job();
                    var events = new List<string>();
                    job.Changed += s => events.Add(s.Title);
                    job.Start(); Fails<InvalidOperationException>(job.Start);
                    Expect(!job.State.CanSave && job.State.Busy);
                    job.Finish(true); Expect(job.State.CanSave);
                    job.Start(); job.Finish(false);
                    Expect(events.Count == 4 && !job.State.CanSave);
                    message = string.Join(" -> ",events);
                    break;
                }
                case 11:
                {
                    IFormula f = new Mandelbrot();
                    Expect(f.Sample(0,0,64)==64 && f.Sample(2,0,64)==2);
                    f = new Julia(0,0);
                    Expect(f.Sample(2,0,64)==1);
                    f = new Carpet();
                    Expect(f.Sample(0,0,64)<64 && f.Sample(-1,-1,64)==64);
                    message = "Мандельброт: (0,0) = 64, (2,0) = 2. Жюлиа при c = 0: (2,0) = 1.";
                    break;
                }
                case 12:
                {
                    using (var v = new Preview())
                    {
                        var presenter = new EditorPresenter(v,o);
                        presenter.Refresh().GetAwaiter().GetResult();
                        Expect(v.Error==null && v.Image.Width==160 && v.Image.Height==101);
                        Expect(v.State.CanSave && v.Options.Kind==0);
                        presenter.Zoom(70,50,0.5).GetAwaiter().GetResult();
                        presenter.Undo().GetAwaiter().GetResult();
                        Expect(v.Options.Span==3.8);
                    }
                    message = "Тестовое представление получило кадр 160 x 101 и состояние «Готово».";
                    break;
                }
                case 13:
                {
                    var export = new ExportHandler();
                    var query = new GalleryQuery();
                    var dir = Path.Combine(temp,"gallery");
                    using (var b = new RenderFacade().Render(o,None))
                    {
                        foreach (var ext in new[] { ".png", ".bmp", ".jpg" })
                        {
                            var path = Path.Combine(dir,"sample"+ext);
                            export.Handle(new ExportCommand(b,path));
                            using (var img = Image.FromFile(path)) Expect(img.Width==160 && img.Height==101);
                        }
                        Fails<ArgumentException>(()=>export.Handle(new ExportCommand(b,Path.Combine(dir,"x.txt"))));
                    }
                    File.WriteAllText(Path.Combine(dir,"note.txt"),"test");
                    Expect(query.List(dir).Length==3 && query.List(dir).All(a => a.Bytes>0));
                    message = "PNG, BMP и JPEG открыты повторно. Запрос вернул 3 изображения.";
                    break;
                }
                case 14:
                {
                    var repo = new XmlSettingsRepository(Path.Combine(temp,"profile.xml"));
                    Expect(repo.Load().Width==960);
                    repo.Save(o); o.Palette=6; o.Width=800; o.Height=600;
                    repo.Save(o);
                    var next = repo.Load();
                    Expect(next.Palette==6 && next.Width==800 && next.Height==600 && next.Iterations==64);
                    o.Width=0;
                    Fails<ArgumentException>(()=>repo.Save(o));
                    Expect(repo.Load().Width==800);
                    message = "Профиль XML восстановлен. Поле 800 x 600, палитра 6, 64 итерации.";
                    break;
                }
                case 15:
                {
                    for (int k=0;k<6;k++)
                    {
                        o.Kind=k;
                        var a = new FieldEngine(1).Calculate(o,None);
                        var b = new FieldEngine(4).Calculate(o,None);
                        Expect(a.SequenceEqual(b));
                        var formula = FormulaCreator.All[k].Create(o);
                        for (int y=0;y<o.Height;y++)
                            for (int x=0;x<o.Width;x++)
                                Expect(b[y*o.Width+x]==formula.Sample(o.Real(x),o.Imag(y),o.Iterations));
                    }
                    using (var cancel = new CancellationTokenSource())
                    {
                        cancel.Cancel();
                        Fails<OperationCanceledException>(() => new FieldEngine().Calculate(o,cancel.Token));
                    }
                    message = "Шесть формул, 96 960 значений. При 1 и 4 обработчиках расхождений нет.";
                    break;
                }
                default: throw new ArgumentOutOfRangeException("number");
            }
            string row=string.Format("OK {0:00}  {1}",number,message);
            lines.Add(row);
            Console.WriteLine(row);
        }

        static void Gallery(string folder)
        {
            var renderer = new RenderFacade();
            for (int k=0;k<6;k++)
            {
                var o=FormulaCreator.All[k].Initial();
                o.Kind=k;
                o.Palette = new[] {0,4,1,6,2,5}[k];
                o.Contrast=1.35;
                using (var b=renderer.Render(o,None))
                {
                    new ExportHandler().Handle(new ExportCommand(b, Path.Combine(folder,"fractal-"+(k+1)+".png")));
                }
            }
        }

        static int Main(string[] args)
        {
            temp=Path.Combine(Path.GetTempPath(),"Fractals-"+Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(temp);
            try
            {
                if (args.Length==0 || args[0]=="--all")
                    for (int i=1;i<=15;i++) Check(i);
                else Check(int.Parse(args[0]));
                if (args.Length>1)
                {
                    Directory.CreateDirectory(args[1]);
                    File.WriteAllLines(Path.Combine(args[1],"checks.txt"),lines);
                    Gallery(args[1]);
                }
                return 0;
            }
            catch (Exception e) { Console.Error.WriteLine(e); return 1; }
            finally { Directory.Delete(temp,true); }
        }
    }
}
