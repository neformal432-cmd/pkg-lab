using System.Globalization;
namespace Lab6;

public sealed class Viewport : Control
{
    public int RenderCount {get;private set;}
    public double LastRenderMilliseconds {get;private set;}
    internal Action? EnsureFrameBatch;
    RenderStamp pendingStamp;
    readonly Scene scene;
    readonly int view;
    readonly Action<Mat> applyModel;
    Point last;
    int pendingDx,pendingDy;
    readonly System.Windows.Forms.Timer motionTimer=new(){Interval=16};
    RenderSurface? surface;
    RenderStamp? renderedStamp;
    MouseButtons dragging=MouseButtons.None;
    public Viewport(Scene s,int index,Action<Mat> apply)
    {
        scene=s;view=index;applyModel=apply;motionTimer.Tick+=(_,_)=>FlushMotion();
        DoubleBuffered=true;ResizeRedraw=true;Dock=DockStyle.Fill;Margin=new Padding(4);TabStop=true;
        AccessibleName=new[]{"Проекция Oxy","Проекция Oxz","Проекция Oyz","Перспективный вид"}[index];
        BackColor=Color.FromArgb(11,18,32);
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);if(Width<2||Height<2)return;
        EnsureFrameBatch?.Invoke();
        if(PrepareRender())RenderPrepared();
        e.Graphics.DrawImageUnscaled(surface!.Image,0,0);
        if(Focused)ControlPaint.DrawBorder(e.Graphics,ClientRectangle,Color.Orange,ButtonBorderStyle.Solid);
    }
    // Size/control access stays on the UI thread; workers touch only their own bitmap and numeric buffers.
    internal bool PrepareRender()
    {
        if(Width<2||Height<2)return false;
        if(surface is null||surface.Width!=Width||surface.Height!=Height)
        {surface?.Dispose();surface=new RenderSurface(Width,Height);renderedStamp=null;}
        pendingStamp=RenderStamp.From(scene,view);
        return renderedStamp!=pendingStamp;
    }
    internal void RenderPrepared()
    {
        long start=System.Diagnostics.Stopwatch.GetTimestamp();
        Renderer.RenderInto(scene,view,surface!);renderedStamp=pendingStamp;RenderCount++;
        LastRenderMilliseconds=System.Diagnostics.Stopwatch.GetElapsedTime(start).TotalMilliseconds;
    }
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);Focus();
        if(e.Button==MouseButtons.Middle||(view==3&&e.Button==MouseButtons.Left))
        {last=e.Location;dragging=e.Button;Capture=true;Cursor=Cursors.SizeAll;}
    }
    protected override void OnMouseUp(MouseEventArgs e)
    {
        if(e.Button==dragging){FlushMotion();motionTimer.Stop();dragging=MouseButtons.None;Capture=false;Cursor=Cursors.Default;}
        base.OnMouseUp(e);
    }
    protected override void OnMouseCaptureChanged(EventArgs e)
    {
        if(!Capture){FlushMotion();motionTimer.Stop();dragging=MouseButtons.None;Cursor=Cursors.Default;}
        base.OnMouseCaptureChanged(e);
    }
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);if(dragging==MouseButtons.None)return;
        int dx=e.X-last.X,dy=e.Y-last.Y;last=e.Location;
        if(dx==0&&dy==0)return;
        // Thousands of input events must not queue thousands of complete rendered frames.
        pendingDx+=dx;pendingDy+=dy;
        if(!motionTimer.Enabled)motionTimer.Start();
    }
    void FlushMotion()
    {
        int dx=pendingDx,dy=pendingDy;pendingDx=0;pendingDy=0;
        if((dx==0&&dy==0)||dragging==MouseButtons.None)return;
        if(dragging==MouseButtons.Middle)applyModel(scene.DragRotation(view,dx,dy));
        else{scene.Yaw+=dx*.5;scene.Pitch=Math.Clamp(scene.Pitch+dy*.5,-85,85);Invalidate();}
    }
    protected override void Dispose(bool disposing)
    {
        if(disposing){motionTimer.Stop();motionTimer.Dispose();surface?.Dispose();surface=null;}
        base.Dispose(disposing);
    }
    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        if(view==3){scene.Zoom=Math.Clamp(scene.Zoom*Math.Exp(-e.Delta/120.0*.12),.08,15);Invalidate();}
    }
}
public sealed class MainForm : Form
{
    public readonly Scene Scene = new();
    public static readonly Color Background = Color.FromArgb(11, 18, 32), PanelColor = Color.FromArgb(20, 34, 56), Accent = Color.FromArgb(245, 158, 11), TextColor = Color.FromArgb(231, 238, 248);
    readonly Dictionary<string, TextBox> fields = new(); readonly Label diagnostic = new(), parameters = new(), status = new(); readonly MatrixDisplay matrix = new(); readonly TabControl tabs = new();
    readonly List<Viewport> viewports = [];
    internal int TotalRenderCount=>viewports.Sum(v=>v.RenderCount);
    readonly bool model;
    public MainForm(bool isModel)
    {
        model = isModel; Text = model ? "Лабораторная № 6 · Процедурная деталь" : "Лабораторная № 6 · Трёхмерная буква M"; Name = model ? "Lab6Model" : "Lab6Letter"; AutoScaleMode = AutoScaleMode.Dpi; Font = new Font("Segoe UI", 9.5f); BackColor = Background; ForeColor = TextColor; ClientSize = new Size(1480, 920); MinimumSize = new Size(1080, 700); StartPosition = FormStartPosition.CenterScreen; Scene.Mesh = model ? Mesh.Generate(42, 8) : Mesh.Letter(); Scene.Solid = model;
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 2, BackColor = Background, Padding = new Padding(8) }; root.ColumnStyles.Add(new(SizeType.Absolute, 370)); root.ColumnStyles.Add(new(SizeType.Percent, 100)); root.RowStyles.Add(new(SizeType.Percent, 100)); root.RowStyles.Add(new(SizeType.AutoSize)); Controls.Add(root);
        var sidebar = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, BackColor = PanelColor, Padding = new Padding(8), Margin = new Padding(0, 0, 6, 0) }; sidebar.RowStyles.Add(new(SizeType.Percent, 100)); sidebar.RowStyles.Add(new(SizeType.AutoSize)); sidebar.RowStyles.Add(new(SizeType.Absolute, 128)); sidebar.RowStyles.Add(new(SizeType.Absolute, 154)); root.Controls.Add(sidebar, 0, 0);
        tabs.Dock = DockStyle.Fill; tabs.Font = Font; tabs.DrawMode = TabDrawMode.OwnerDrawFixed; tabs.DrawItem += (_, e) => { bool selected = e.Index == tabs.SelectedIndex; using var bg = new SolidBrush(selected ? Accent : PanelColor); using var fg = new SolidBrush(selected ? Background : TextColor); e.Graphics.FillRectangle(bg, e.Bounds); var format = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center }; e.Graphics.DrawString(tabs.TabPages[e.Index].Text, e.Font!, fg, e.Bounds, format); if ((e.State & DrawItemState.Focus) != 0) ControlPaint.DrawFocusRectangle(e.Graphics, e.Bounds); }; sidebar.Controls.Add(tabs, 0, 0);
        var geometry = Page("Модель"); if (model) { Input(geometry, "Seed (целое)", "seed", "42"); Input(geometry, "Продольные интервалы: 4–64", "detail", "8"); Button(geometry, "Сгенерировать", () => Generate()); } else Label(geometry, "Каркасная объёмная буква M\n24 вершины, 44 треугольника.\nИсходная геометрия неизменна.", 75);
        parameters.AutoSize = false; parameters.Height = 150; parameters.Dock = DockStyle.Top; parameters.ForeColor = TextColor; geometry.Controls.Add(parameters); Label(geometry, "Все виды обновляются синхронно.\nОртографические виды вписываются автоматически.\nОперации задаются в мировых координатах.", 85);
        var transform = Page("Операции"); Triplet(transform, "Перенос ΔX, ΔY, ΔZ", "t", new[] { "10", "0", "0" }); Button(transform, "Применить перенос", () => Apply(Mat.Translation(Value("t0"), Value("t1"), Value("t2")))); Triplet(transform, "Масштаб Sx, Sy, Sz", "s", new[] { "1.2", "1", "1" }); Button(transform, "Применить масштаб", () => Apply(Mat.Scale(Value("s0"), Value("s1"), Value("s2")))); Triplet(transform, "Углы Ox, Oy, Oz (градусы)", "r", new[] { "0", "0", "15" }); Button(transform, "Повернуть: Rx → Ry → Rz", () => Apply(Mat.Rotation(new(0, 0, 1, 0), Value("r2")) * Mat.Rotation(new(0, 1, 0, 0), Value("r1")) * Mat.Rotation(new(1, 0, 0, 0), Value("r0"))));
        var axis = Page("Ось P1P2"); Triplet(axis, "P1: X, Y, Z", "p", new[] { "-40", "-30", "0" }); Triplet(axis, "P2: X, Y, Z", "q", new[] { "60", "60", "100" }); Input(axis, "Угол θ (градусы)", "angle", "30"); Button(axis, "Показать заданную ось", ReadAxis); Button(axis, "Повернуть вокруг P1P2", () => { ReadAxis(); Apply(Mat.Around(Scene.P1, Scene.P2, Value("angle"))); }); Label(axis, "Mось = T(P1) · R(u, θ) · T(−P1)\nu = (P2 − P1) / |P2 − P1|\nТочки оси при повороте неподвижны.", 90);
        var camera = Page("Камера"); Check(camera, "Треугольная сетка", true, () => { Scene.ShowTriangulation = !Scene.ShowTriangulation; RefreshViews(); }); if (model) { Check(camera, "Закрашенные треугольники", true, () => { Scene.Solid = !Scene.Solid; RefreshViews(); }); Check(camera, "Отсечение нелицевых граней", true, () => { Scene.Culling = !Scene.Culling; RefreshViews(); }); }
        Check(camera, "Пунктирная ось P1P2", true, () => { Scene.ShowAxis = !Scene.ShowAxis; RefreshViews(); }); if (model) { Triplet(camera, "Точечный свет: X, Y, Z", "light", new[] { "-180", "220", "300" }); Button(camera, "Установить источник света", () => { Scene.Light = new(Value("light0"), Value("light1"), Value("light2")); RefreshViews(); }); }
        Input(camera, "FOV: 10–120°", "fov", "45"); Input(camera, "Near (> 0)", "near", "1"); Input(camera, "Far (> Near)", "far", "5000"); Button(camera, "Применить перспективу", () => { double f = Value("fov"), n = Value("near"), far = Value("far"); if (f < 10 || f > 120) throw new ArgumentException("FOV должен быть от 10 до 120°."); _ = Mat.Perspective(f, 1, n, far); Scene.Fov = f; Scene.Near = n; Scene.Far = far; RefreshViews(); }); Button(camera, "Вернуть камеру", () => { Scene.Yaw = -55; Scene.Pitch = 35; Scene.Zoom = 1; RefreshViews(); });
        var reset = new Button { Text = "Сброс преобразований", Dock = DockStyle.Fill, Height = 36, Margin = new Padding(0, 8, 0, 4) }; StyleButton(reset); reset.Click += (_, _) => { Scene.Model = Mat.Identity(); RefreshViews(); }; sidebar.Controls.Add(reset, 0, 1);
        matrix.Dock=DockStyle.Fill;matrix.Margin=new Padding(0,3,0,3);sidebar.Controls.Add(matrix,0,2);
        diagnostic.Dock = DockStyle.Fill; diagnostic.ForeColor = TextColor; diagnostic.Font = new Font("Segoe UI", 9); sidebar.Controls.Add(diagnostic, 0, 3);
        var views = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 2 }; for (int i = 0; i < 2; i++) { views.ColumnStyles.Add(new(SizeType.Percent, 50)); views.RowStyles.Add(new(SizeType.Percent, 50)); }
        for (int i = 0; i < 4; i++)
        {
            var viewport=new Viewport(Scene,i,op=>Guard(()=>Apply(op))){EnsureFrameBatch=EnsureFrames};viewports.Add(viewport);views.Controls.Add(viewport,i%2,i/2);
        } root.Controls.Add(views, 1, 0); status.AutoSize = true; status.ForeColor = Color.FromArgb(166, 185, 211); status.MaximumSize = new Size(2000, 0); status.Text = "СКМ + движение: вращать фигуру. ЛКМ: орбита камеры. Колесо: приближение. Матрица: Mнов = A · M."; root.Controls.Add(status, 0, 1); root.SetColumnSpan(status, 2); RefreshViews();
    }
    void EnsureFrames()
    {
        Scene.Prepare();
        var dirty=new List<Viewport>(4);
        foreach(var viewport in viewports)if(viewport.PrepareRender())dirty.Add(viewport);
        if(dirty.Count==1)dirty[0].RenderPrepared();
        else if(dirty.Count>1)Parallel.ForEach(dirty,viewport=>viewport.RenderPrepared());
    }
    FlowLayoutPanel Page(string title) { var tab = new TabPage(title) { BackColor = PanelColor, ForeColor = TextColor, Padding = new Padding(5) }; var flow = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, BackColor = PanelColor }; tab.Controls.Add(flow); tabs.TabPages.Add(tab); flow.SizeChanged += (_, _) => { foreach (Control c in flow.Controls) c.Width = Math.Max(200, flow.ClientSize.Width - 24); }; return flow; }
    void Label(FlowLayoutPanel p, string text, int h) { p.Controls.Add(new Label { Text = text, Width = 312, Height = h, ForeColor = TextColor, Margin = new Padding(3, 8, 3, 4) }); }
    TextBox Field(string key, string value) { var t = new TextBox { Text = value, BackColor = Background, ForeColor = TextColor, BorderStyle = BorderStyle.FixedSingle, AccessibleName = key, Width = 95 }; t.Enter += (_, _) => t.BackColor = Color.FromArgb(32, 50, 72); t.Leave += (_, _) => t.BackColor = Background; fields.Add(key, t); return t; }
    void Input(FlowLayoutPanel p, string title, string key, string value) { Label(p, title, 23); var t = Field(key, value); t.Width = 310; p.Controls.Add(t); }
    void Triplet(FlowLayoutPanel p, string title, string key, string[] values) { Label(p, title, 24); var row = new TableLayoutPanel { ColumnCount = 3, Width = 312, Height = 32, Margin = new Padding(3) }; for (int i = 0; i < 3; i++) { row.ColumnStyles.Add(new(SizeType.Percent, 33.333f)); var t = Field(key + i, values[i]); t.Dock = DockStyle.Fill; row.Controls.Add(t, i, 0); } p.Controls.Add(row); }
    void Button(FlowLayoutPanel p, string text, Action action) { var b = new Button { Text = text, Width = 312, Height = 36, Margin = new Padding(3, 5, 3, 5) }; StyleButton(b); b.Click += (_, _) => Guard(action); p.Controls.Add(b); }
    public static void StyleButton(Button b) { b.BackColor = Accent; b.ForeColor = Background; b.FlatStyle = FlatStyle.Flat; b.FlatAppearance.BorderColor = Accent; b.FlatAppearance.MouseOverBackColor = Color.FromArgb(251, 191, 36); b.FlatAppearance.MouseDownBackColor = Color.FromArgb(217, 119, 6); b.UseVisualStyleBackColor = false; b.Cursor = Cursors.Hand; }
    CheckBox Check(FlowLayoutPanel p, string title, bool value, Action action) { var c = new CheckBox { Text = title, Checked = value, Width = 312, Height = 32, ForeColor = TextColor, FlatStyle = FlatStyle.Flat }; c.FlatAppearance.CheckedBackColor = Accent; c.FlatAppearance.BorderColor = Accent; c.FlatAppearance.MouseOverBackColor = Color.FromArgb(40, 59, 80); c.CheckedChanged += (_, _) => Guard(action); p.Controls.Add(c); return c; }
    double Value(string key) { var box = fields[key]; string s = box.Text.Trim().Replace(',', '.'); if (!double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out double v) || !double.IsFinite(v) || Math.Abs(v) > 1e7) { box.Focus(); box.SelectAll(); throw new ArgumentException("Введите конечное число по модулю не более 10 000 000. Допустима точка или запятая."); } return v; }
    void Guard(Action action) { try { action(); status.Text = "Готово. Все проекции согласованы с текущей матрицей M."; } catch (Exception ex) when (ex is ArgumentException || ex is InvalidOperationException || ex is OverflowException) { MessageBox.Show(this, ex.Message, "Проверка параметров", MessageBoxButtons.OK, MessageBoxIcon.Warning); } }
    public void Apply(Mat operation) { var next = operation * Scene.Model; if (!next.Finite || Math.Abs(next.Determinant3) < 1e-12 || Scene.Mesh.Vertices.Any(p => { var v = next * p; return !double.IsFinite(v.Length) || v.Length > 1e8; })) throw new ArgumentException("Преобразование вырождено или выходит за допустимый диапазон координат. Выполните сброс."); Scene.Model = next; RefreshViews(); }
    void ReadAxis() { var p = new Vec(Value("p0"), Value("p1"), Value("p2")); var q = new Vec(Value("q0"), Value("q1"), Value("q2")); _ = (q - p).Unit(); Scene.P1 = p; Scene.P2 = q; RefreshViews(); }
    void Generate() { if (!int.TryParse(fields["seed"].Text, out int seed)) throw new ArgumentException("Seed должен быть целым 32-битным числом."); if (!int.TryParse(fields["detail"].Text, out int detail)) throw new ArgumentException("Детализация должна быть целым числом от 4 до 64."); Scene.Mesh = Mesh.Generate(seed, detail); Scene.Model = Mat.Identity(); RefreshViews(); }
    public void RefreshViews() { parameters.Text = Scene.Mesh.Parameters;
        matrix.SetMatrix(Scene.Model);
        var m = Scene.Mesh; var measure = Scene.Prepare(); if (model) { var d = m.Topology; diagnostic.Text = $"V = {m.Vertices.Length}   E = {m.Edges.Count}   F = {m.Triangles.Count}\nV − E + F = {m.Vertices.Length - m.Edges.Count + m.Triangles.Count}\nКаждое ребро в двух гранях: {(d.Closed ? "да" : "НЕТ")}\nСвязность / ориентация: {(d.Connected && d.Oriented ? "да" : "НЕТ")}\nСреднее вершин: {measure.Center}\nПлощадь: {measure.Area:F3} ед.²\ndet M = {Scene.Model.Determinant3:G5}"; } else diagnostic.Text = $"V = {m.Vertices.Length}; E = {m.Edges.Count}; F = {m.Triangles.Count}\nСреднее вершин: {measure.Center}\nГлубина исходной модели: 50 ед.\ndet M = {Scene.Model.Determinant3:G5}\nСКМ: вращение самой буквы\nЛКМ: орбита камеры"; foreach(var viewport in viewports)viewport.Invalidate(); }
    public void SaveScreenshot(string path) { RefreshViews(); Refresh(); using var b = new Bitmap(Width, Height); DrawToBitmap(b, new(0, 0, Width, Height)); b.Save(path); }
    public void SelectTab(int i) => tabs.SelectedIndex = i;
}
