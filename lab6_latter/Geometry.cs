namespace Lab6;

public readonly record struct Tri(int A, int B, int C);
public sealed class Mesh
{
    public Vec[] Vertices = [];
    public List<Tri> Triangles = [];
    public List<(int A, int B)> Edges = [];
    public List<(int A, int B)> ContourEdges = [];
    (bool Closed,bool Oriented,bool Connected,bool Unique,bool Nondegenerate)? cachedTopology;
    public (bool Closed,bool Oriented,bool Connected,bool Unique,bool Nondegenerate) Topology => cachedTopology ??= Diagnose();
    public string Parameters = "";
    public int Seed, N, HoleCorners, Sections;
    public double Rin, Rhole, Dx, Dy, Height, Twist, Taper;
    public void BuildEdges() { Edges = Triangles.SelectMany(t => new[] { (t.A, t.B), (t.B, t.C), (t.C, t.A) }).Select(e => e.Item1 < e.Item2 ? e : (e.Item2, e.Item1)).Distinct().ToList(); }
    public (bool Closed, bool Oriented, bool Connected, bool Unique, bool Nondegenerate) Diagnose()
    {
        var edges = new Dictionary<(int, int), (int Count, int Sign)>();
        foreach (var t in Triangles) foreach (var e in new[] { (t.A, t.B), (t.B, t.C), (t.C, t.A) }) { var key = (Math.Min(e.Item1, e.Item2), Math.Max(e.Item1, e.Item2)); edges.TryGetValue(key, out var v); edges[key] = (v.Count + 1, v.Sign + (e.Item1 < e.Item2 ? 1 : -1)); }
        var visited = new HashSet<int> { 0 }; var queue = new Queue<int>(); queue.Enqueue(0); var adj = Enumerable.Range(0, Vertices.Length).Select(_ => new List<int>()).ToArray(); foreach (var e in Edges) { adj[e.A].Add(e.B); adj[e.B].Add(e.A); } while (queue.Count > 0) foreach (int n in adj[queue.Dequeue()]) if (visited.Add(n)) queue.Enqueue(n);
        return (edges.Values.All(v => v.Count == 2), edges.Values.All(v => v.Sign == 0), visited.Count == Vertices.Length, Vertices.Distinct().Count() == Vertices.Length, Triangles.All(t => Vec.Cross(Vertices[t.B] - Vertices[t.A], Vertices[t.C] - Vertices[t.A]).Length > 1e-8));
    }
    public (Vec Center, double Area) Measure(Mat m) { var v = Vertices.Select(p => m * p).ToArray(); return (new(v.Average(p => p.X), v.Average(p => p.Y), v.Average(p => p.Z)), Triangles.Sum(t => Vec.Cross(v[t.B] - v[t.A], v[t.C] - v[t.A]).Length / 2)); }
    public static Mesh Letter()
    {
        Vec[] outline = { new(-80,-90,0), new(-80,90,0), new(-48,90,0), new(0,5,0), new(48,90,0), new(80,90,0), new(80,-90,0), new(48,-90,0), new(48,25,0), new(0,-55,0), new(-48,25,0), new(-48,-90,0) };
        var m = new Mesh
        {
            Vertices = outline.Select(v => v with { Z=-25 }).Concat(outline.Select(v => v with { Z=25 })).ToArray(),
            Parameters = "Буква M: ширина 160, высота 180, глубина 50\n24 вершины; 44 треугольника; 66 рёбер сетки"
        };
        int n = outline.Length;
        var ring = Enumerable.Range(0,n).Reverse().ToList(); // CCW in XY.
        for (int i=0;i<n;i++)
        {
            int a=ring[i], b=ring[(i+1)%n];
            m.ContourEdges.Add((a,b)); m.ContourEdges.Add((a+n,b+n)); m.ContourEdges.Add((a,a+n));
            m.Triangles.Add(new(a,b,a+n)); m.Triangles.Add(new(b,b+n,a+n));
        }
        // Ear clipping of the concave M contour, without adding duplicate vertices.
        var remaining=ring.ToList();
        bool Inside(Vec p,Vec a,Vec b,Vec c) => Vec.Cross(b-a,p-a).Z>=-1e-9 && Vec.Cross(c-b,p-b).Z>=-1e-9 && Vec.Cross(a-c,p-c).Z>=-1e-9;
        void Cap(int a,int b,int c) { m.Triangles.Add(new(a,c,b)); m.Triangles.Add(new(a+n,b+n,c+n)); }
        while(remaining.Count>3)
        {
            bool found=false;
            for(int i=0;i<remaining.Count;i++)
            {
                int a=remaining[(i+remaining.Count-1)%remaining.Count],b=remaining[i],c=remaining[(i+1)%remaining.Count];
                if(Vec.Cross(outline[b]-outline[a],outline[c]-outline[a]).Z<=1e-9)continue;
                if(remaining.Any(j=>j!=a&&j!=b&&j!=c&&Inside(outline[j],outline[a],outline[b],outline[c])))continue;
                Cap(a,b,c); remaining.RemoveAt(i); found=true; break;
            }
            if(!found)throw new InvalidOperationException("Не удалось триангулировать контур буквы M.");
        }
        Cap(remaining[0],remaining[1],remaining[2]);
        m.BuildEdges();
        return m;
    }
    public static Mesh Generate(int seed, int sections)
    {
        if (sections < 4 || sections > 64) throw new ArgumentException("Число продольных интервалов: от 4 до 64.");
        var r = new Random(seed); var m = new Mesh { Seed = seed, N = r.Next(5, 9), HoleCorners = r.Next(3, 7), Sections = sections, Rin = 55 + 20 * r.NextDouble(), Rhole = 24 + 6 * r.NextDouble(), Dx = -6 + 12 * r.NextDouble(), Dy = -6 + 12 * r.NextDouble(), Height = 40 + 40 * r.NextDouble(), Twist = 15 + 30 * r.NextDouble(), Taper = .75 + .2 * r.NextDouble() };
        int a = 2 * m.N, b = m.HoleCorners, l = a + b; var front = new Vec[l]; for (int i = 0; i < a; i++) { double t = 2 * Math.PI * i / a, rad = i % 2 == 0 ? 100 : m.Rin; front[i] = new(rad * Math.Cos(t), rad * Math.Sin(t), 0); }
        for (int j = 0; j < b; j++) { double t = 2 * Math.PI * j / b; front[a + j] = new(m.Dx + m.Rhole * Math.Cos(t), m.Dy + m.Rhole * Math.Sin(t), 0); }
        // All hole vertices lie in the kernel of the star: short bridges are visible.
        for (int i = 0; i < a; i++) { var p = front[i]; var q = front[(i + 1) % a]; for (int j = 0; j < b; j++) if (Vec.Cross(q - p, front[a + j] - p).Z <= 0) throw new InvalidOperationException("Отверстие вне ядра внешнего контура."); }
        m.Vertices = new Vec[(sections + 1) * l]; for (int k = 0; k <= sections; k++) { double t = (double)k / sections, ang = m.Twist * t * Math.PI / 180, s = 1 + (m.Taper - 1) * t; for (int i = 0; i < l; i++) { var p = front[i]; m.Vertices[k * l + i] = new(s * (p.X * Math.Cos(ang) - p.Y * Math.Sin(ang)), s * (p.X * Math.Sin(ang) + p.Y * Math.Cos(ang)), m.Height * t); } }
        void Add(int x, int y, int z) => m.Triangles.Add(new(x, y, z));
        for (int k = 0; k < sections; k++) foreach (bool inner in new[] { false, true }) { int start = inner ? a : 0, n = inner ? b : a; for (int j = 0; j < n; j++) { int x = k * l + start + j, y = k * l + start + (j + 1) % n, u = x + l, v = y + l; if (inner) { Add(x, u, y); Add(y, u, v); } else { Add(x, y, u); Add(y, v, u); } } }
        // Angular sweep triangulates the annulus using only existing vertices.
        // Start with the hole vertex immediately preceding outer vertex 0.
        double origin = Math.Atan2(front[0].Y - m.Dy, front[0].X - m.Dx);
        double Unwrap(double t) { while (t < origin - 1e-10) t += 2 * Math.PI; return t; }
        var oa = Enumerable.Range(0, a).Select(i => Unwrap(Math.Atan2(front[i].Y - m.Dy, front[i].X - m.Dx))).ToArray();
        int h = (int)Math.Floor(origin * b / (2 * Math.PI)); h = (h % b + b) % b; double hbase = 2 * Math.PI * h / b; while (hbase > origin) hbase -= 2 * Math.PI;
        int oi = 0, hi = 0; for (int step = 0; step < a + b; step++)
        {
            int x = oi % a, y = a + (h + hi) % b; double nextO = oi + 1 < a ? oa[oi + 1] : origin + 2 * Math.PI; double nextH = hbase + (hi + 1) * 2 * Math.PI / b; int p, q, s; if (oi < a && (hi >= b || nextO <= nextH)) { p = x; q = (oi + 1) % a; s = y; oi++; } else { p = x; q = a + (h + hi + 1) % b; s = y; hi++; } // CCW in XY
            if (Vec.Cross(front[q] - front[p], front[s] - front[p]).Z <= 1e-8) throw new InvalidOperationException("Ошибка триангуляции торца.");
            Add(p, s, q); int back = sections * l; Add(back + p, back + q, back + s);
        }
        m.BuildEdges();
        m.ContourEdges=m.Edges.Where(e=>{
            int i=e.A%l,j=e.B%l;
            if(Math.Abs(e.A-e.B)==l)return true;
            if(e.A/l!=e.B/l)return false;
            if(i<a&&j<a)return Math.Abs(i-j)==1||Math.Abs(i-j)==a-1;
            return i>=a&&j>=a&&(Math.Abs(i-j)==1||Math.Abs(i-j)==b-1);
        }).ToList();
        var d = m.Diagnose(); if (!d.Closed || !d.Oriented || !d.Connected || !d.Unique || !d.Nondegenerate || m.Vertices.Length - m.Edges.Count + m.Triangles.Count != 0) throw new InvalidOperationException("Ошибка топологии.");
        m.Parameters = $"Seed = {seed}; N = {m.N}; M = {b}; интервалы = {sections}\nRout = 100; Rin = {m.Rin:F3}; rhole = {m.Rhole:F3}\nΔx = {m.Dx:F3}; Δy = {m.Dy:F3}; H = {m.Height:F3}\nЗакрутка = {m.Twist:F3}°; сужение = {m.Taper:F3}"; return m;
    }
}
