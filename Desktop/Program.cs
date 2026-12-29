using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using Fractals;

namespace FractalDesktop
{
    static class Program
    {
        [STAThread]
        static void Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            bool smoke = args.Length == 2 && args[0] == "--check-window";
            string directory = smoke ? Path.GetFullPath(args[1]) :
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Fractals");
            Directory.CreateDirectory(directory);
            using (var window = new MainWindow(directory, smoke))
                Application.Run(window);
        }
    }

    public sealed class MainWindow : Form, IEditorView
    {
        readonly FlowLayoutPanel panel = new FlowLayoutPanel();
        readonly PictureBox picture = new PictureBox();
        readonly Label status = new Label(), note = new Label();
        readonly ComboBox kind = new ComboBox(), palette = new ComboBox();
        readonly NumericUpDown widthBox = Number(64,4096,0,64), heightBox = Number(64,4096,0,64);
        readonly NumericUpDown iterations = Number(8,2000,0,16), contrast = Number(0.3m,3,2,0.1m);
        readonly NumericUpDown x = Number(-10,10,10,0.05m), y = Number(-10,10,10,0.05m);
        readonly NumericUpDown span = Number(0.00000001m,20,10,0.1m);
        readonly NumericUpDown jx = Number(-2,2,5,0.001m), jy = Number(-2,2,5,0.001m);
        readonly CheckBox axes = Check("Оси"), caption = Check("Подпись"), frame = Check("Рамка");
        readonly Button render = Btn("Построить"), cancel = Btn("Стоп"), undo = Btn("Назад");
        readonly Button export = Btn("Сохранить рисунок"), defaults = Btn("Сброс");
        readonly Button store = Btn("Запомнить"), load = Btn("Загрузить");
        readonly ISettingsRepository repo;
        readonly EditorPresenter presenter;
        readonly string directory;
        readonly bool smoke;
        bool changing, closeAfter;
        string failure = "";

        static NumericUpDown Number(decimal min, decimal max, int digits, decimal step)
        {
            return new NumericUpDown { Minimum = min, Maximum = max, DecimalPlaces = digits,
                Increment = step, Width = 130, TextAlign = HorizontalAlignment.Right };
        }

        static CheckBox Check(string text)
        {
            return new CheckBox { Text = text, AutoSize = true, Margin = new Padding(3,5,7,3) };
        }

        static Button Btn(string text)
        {
            return new Button { Text = text, Height = 32, Width = 122, FlatStyle = FlatStyle.Flat,
                BackColor = Color.White, ForeColor = Color.FromArgb(25,49,66), Cursor = Cursors.Hand };
        }

        void Row(string title, Control field)
        {
            var line = new FlowLayoutPanel { Width = 277, Height = 30, WrapContents = false, Margin = Padding.Empty };
            line.Controls.Add(new Label { Text = title, Width = 130, Height = 27, TextAlign = ContentAlignment.MiddleLeft });
            line.Controls.Add(field);
            panel.Controls.Add(line);
        }

        void Pair(params Control[] controls)
        {
            var line = new FlowLayoutPanel { Width = 275, Height = 38, WrapContents = false, Margin = Padding.Empty };
            line.Controls.AddRange(controls);
            panel.Controls.Add(line);
        }

        void Group(string text)
        {
            panel.Controls.Add(new Label { Text = text, Width = 259, Height = 24,
                Font = new Font(Font, FontStyle.Bold), ForeColor = Color.FromArgb(20,83,94),
                Margin = new Padding(3,9,0,0) });
        }

        public MainWindow(string folder, bool capture)
        {
            directory = folder;
            smoke = capture;
            repo = new XmlSettingsRepository(Path.Combine(directory, "settings.xml"));
            Text = "Фракталы";
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(1220, 838);
            MinimumSize = new Size(910, 640);
            Font = new Font("Segoe UI", 9.5f);
            BackColor = Color.FromArgb(236,241,244);
            AutoScaleMode = AutoScaleMode.Dpi;

            panel.Dock = DockStyle.Left;
            panel.Width = 318;
            panel.Padding = new Padding(14,6,0,14);
            panel.AutoScroll = true;
            panel.FlowDirection = FlowDirection.TopDown;
            panel.WrapContents = false;
            picture.BackColor = Color.FromArgb(11,17,26);
            picture.Dock = DockStyle.Fill;
            picture.SizeMode = PictureBoxSizeMode.Zoom;
            picture.Cursor = Cursors.Cross;
            status.Height = 34;
            status.Padding = new Padding(12,0,0,0);
            status.Dock = DockStyle.Bottom;
            status.TextAlign = ContentAlignment.MiddleLeft;
            status.BackColor = Color.White;
            Controls.Add(picture);
            Controls.Add(panel);
            Controls.Add(status);

            Group("Фрактал");
            kind.DropDownStyle = palette.DropDownStyle = ComboBoxStyle.DropDownList;
            kind.Width = palette.Width = 264;
            kind.Items.AddRange(FormulaCreator.All.Select(f => f.Name).ToArray());
            palette.Items.AddRange(PalettePool.Names);
            panel.Controls.Add(kind);
            Group("Цвет");
            panel.Controls.Add(palette);
            Row("Контраст", contrast);
            Pair(axes, caption, frame);

            Group("Параметры расчёта");
            Row("Ширина, px", widthBox);
            Row("Высота, px", heightBox);
            Row("Итерации", iterations);
            Row("Центр X", x);
            Row("Центр Y", y);
            Row("Область по X", span);
            Row("Жюлиа · Re c", jx);
            Row("Жюлиа · Im c", jy);
            render.BackColor = Color.FromArgb(15,100,106);
            render.ForeColor = Color.White;
            render.Width = 174;
            cancel.Width = 78;
            Pair(render, cancel);
            Pair(undo, defaults);
            Group("Профиль");
            Pair(store, load);
            export.Width = 254;
            panel.Controls.Add(export);
            note.Width = 265;
            note.Height = 63;
            note.Text = "Щелчок по рисунку приближает точку вдвое. Правая кнопка отдаляет. «Назад» возвращает прошлый вид.";
            note.Margin = new Padding(4,8,2,3);
            panel.Controls.Add(note);

            Options initial;
            try { initial = repo.Load(); }
            catch (Exception e) { initial = Defaults.Instance.Create(); MessageBox.Show("Профиль не прочитан. " + e.Message); }
            presenter = new EditorPresenter(this, initial);
            kind.SelectedIndexChanged += delegate { if (!changing && kind.SelectedIndex >= 0) SetFormula(); };
            render.Click += delegate { Act(() => presenter.Update(Read())); };
            cancel.Click += delegate { presenter.Cancel(); };
            undo.Click += delegate { Act(presenter.Undo); };
            defaults.Click += delegate { Act(() => presenter.Update(Defaults.Instance.Create())); };
            load.Click += delegate { Act(() => presenter.Update(repo.Load())); };
            store.Click += delegate {
                try { repo.Save(Read()); status.Text = "Профиль сохранён. При запуске он загрузится автоматически."; }
                catch (Exception e) { Report(e.Message); }
            };
            export.Click += delegate { Export(); };
            picture.MouseClick += ZoomAt;
            Shown += async delegate {
                await presenter.Refresh();
                if (smoke) await CheckWindow();
            };
            FormClosing += (s,e) => {
                if (presenter.Busy) { closeAfter = true; presenter.Cancel(); e.Cancel = true; }
            };
            FormClosed += delegate { if (picture.Image != null) picture.Image.Dispose(); };
        }

        void SetFormula()
        {
            Options o = FormulaCreator.All[kind.SelectedIndex].Initial();
            x.Value = (decimal)o.X;
            y.Value = (decimal)o.Y;
            span.Value = (decimal)o.Span;
            jx.Enabled = jy.Enabled = kind.SelectedIndex == 1;
        }

        Options Read()
        {
            var o = new OptionsBuilder().Size((int)widthBox.Value, (int)heightBox.Value)
                .View((double)x.Value, (double)y.Value, (double)span.Value)
                .Style(kind.SelectedIndex, palette.SelectedIndex, (int)iterations.Value).Build();
            o.JuliaX = (double)jx.Value;
            o.JuliaY = (double)jy.Value;
            o.Axes = axes.Checked;
            o.Caption = caption.Checked;
            o.Frame = frame.Checked;
            o.Contrast = (double)contrast.Value;
            return o;
        }

        async void Act(Func<Task> action)
        {
            if (presenter.Busy) return;
            try { await action(); }
            catch (Exception e) { Report(e.Message); }
        }

        void ZoomAt(object sender, MouseEventArgs e)
        {
            if (picture.Image == null || !export.Enabled || presenter.Busy) return;
            var img = picture.Image;
            double scale = Math.Min((double)picture.ClientSize.Width / img.Width,
                                    (double)picture.ClientSize.Height / img.Height);
            if (scale <= 0) return;
            double px = (e.X - (picture.ClientSize.Width - img.Width * scale) / 2) / scale;
            double py = (e.Y - (picture.ClientSize.Height - img.Height * scale) / 2) / scale;
            if (px < 0 || px >= img.Width || py < 0 || py >= img.Height) return;
            Act(() => presenter.Zoom(px, py, e.Button == MouseButtons.Right ? 2 : 0.5));
        }

        public void ShowOptions(Options o)
        {
            changing = true;
            kind.SelectedIndex = o.Kind;
            palette.SelectedIndex = o.Palette;
            widthBox.Value = o.Width; heightBox.Value = o.Height;
            x.Value = (decimal)o.X; y.Value = (decimal)o.Y;
            span.Value = (decimal)o.Span; iterations.Value = o.Iterations;
            contrast.Value = (decimal)o.Contrast;
            jx.Value = (decimal)o.JuliaX; jy.Value = (decimal)o.JuliaY;
            jx.Enabled = jy.Enabled = o.Kind == 1;
            axes.Checked = o.Axes; caption.Checked = o.Caption; frame.Checked = o.Frame;
            changing = false;
        }

        public void SetState(JobState state, bool canUndo)
        {
            foreach (Control c in panel.Controls) c.Enabled = !state.Busy;
            cancel.Parent.Enabled = true;
            cancel.Enabled = state.Busy;
            render.Enabled = !state.Busy;
            export.Enabled = state.CanSave;
            undo.Enabled = !state.Busy && canUndo;
            if (state.Busy) failure = "";
            var o = presenter.Current;
            status.Text = failure.Length > 0 ? failure : state.Title + "    |    " +
                FormulaCreator.All[o.Kind].Name + "    |    " + o.Width + " × " + o.Height +
                "    |    " + PalettePool.Names[o.Palette] + "    |    Итерации: " + o.Iterations;
            if (closeAfter && !state.Busy) BeginInvoke(new Action(Close));
        }

        public void ShowFrame(Bitmap image)
        {
            Image old = picture.Image;
            picture.Image = image;
            if (old != null) old.Dispose();
        }

        public void Report(string message) { status.Text = failure = message; }

        void Export()
        {
            using (var dialog = new SaveFileDialog { Filter = "PNG|*.png|JPEG|*.jpg|BMP|*.bmp",
                FileName = "fractal", AddExtension = true, OverwritePrompt = true })
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    new ExportHandler().Handle(new ExportCommand((Bitmap)picture.Image, dialog.FileName));
                    int count = new GalleryQuery().List(Path.GetDirectoryName(dialog.FileName)).Length;
                    status.Text = "Сохранено: " + dialog.FileName + "    |    Изображений в папке: " + count;
                }
                catch (Exception e) { Report(e.Message); }
            }
        }

        async Task CheckWindow()
        {
            try
            {
                if (!export.Enabled || picture.Image == null) throw new Exception(failure);
                await Task.Delay(150);
                using (var shot = new Bitmap(Width, Height))
                {
                    DrawToBitmap(shot, new Rectangle(0,0,Width,Height));
                    shot.Save(Path.Combine(directory, "window.png"), System.Drawing.Imaging.ImageFormat.Png);
                }
                kind.SelectedIndex = 1;
                palette.SelectedIndex = 4;
                await presenter.Update(Read());
                if (presenter.Current.Kind != 1 || !undo.Enabled || !export.Enabled) throw new Exception("Выбор вида");
                await presenter.Undo();
                if (presenter.Current.Kind != 0 || !export.Enabled) throw new Exception("Отмена");
                File.WriteAllText(Path.Combine(directory,"window.txt"),"OK: Mandelbrot, Julia, Undo");
            }
            catch (Exception e)
            {
                File.WriteAllText(Path.Combine(directory, "window-error.txt"), e.ToString());
                Environment.ExitCode = 1;
            }
            finally { Close(); }
        }
    }
}
