namespace Lab6;

// Column vectors, right-handed world. New world-space operation A: M <- A*M.
public readonly record struct Vec(double X, double Y, double Z, double W = 1)
{
    public static Vec operator +(Vec a, Vec b) => new(a.X + b.X, a.Y + b.Y, a.Z + b.Z, a.W + b.W);
    public static Vec operator -(Vec a, Vec b) => new(a.X - b.X, a.Y - b.Y, a.Z - b.Z, a.W - b.W);
    public static Vec operator *(Vec a, double s) => new(a.X * s, a.Y * s, a.Z * s, a.W * s);
    public double Length => Math.Sqrt(X * X + Y * Y + Z * Z);
    public Vec Unit()
    {
        double length=Length;
        if(length<=1e-12)throw new ArgumentException("Направление оси не определено: точки совпадают.");
        return new(X/length,Y/length,Z/length,0);
    }
    public static double Dot(Vec a, Vec b) => a.X * b.X + a.Y * b.Y + a.Z * b.Z;
    public static Vec Cross(Vec a, Vec b) => new(a.Y * b.Z - a.Z * b.Y, a.Z * b.X - a.X * b.Z, a.X * b.Y - a.Y * b.X, 0);
    public override string ToString() => $"({X:F3}; {Y:F3}; {Z:F3})";
}
public sealed partial class Mat
{
    readonly double[,] a = new double[4, 4];
    public int Revision {get;private set;}
    public double this[int r, int c] { get => a[r, c]; set {a[r,c]=value;Revision++;} }
    public static Mat Identity() { var m = new Mat(); for (int i = 0; i < 4; i++) m[i, i] = 1; return m; }
    public static Mat operator *(Mat l, Mat r) { var m = new Mat(); for (int i = 0; i < 4; i++) for (int j = 0; j < 4; j++) for (int k = 0; k < 4; k++) m[i, j] += l[i, k] * r[k, j]; return m; }
    public static Vec operator *(Mat m, Vec v) => new(
        m.a[0,0]*v.X+m.a[0,1]*v.Y+m.a[0,2]*v.Z+m.a[0,3]*v.W,
        m.a[1,0]*v.X+m.a[1,1]*v.Y+m.a[1,2]*v.Z+m.a[1,3]*v.W,
        m.a[2,0]*v.X+m.a[2,1]*v.Y+m.a[2,2]*v.Z+m.a[2,3]*v.W,
        m.a[3,0]*v.X+m.a[3,1]*v.Y+m.a[3,2]*v.Z+m.a[3,3]*v.W);
    public double Determinant3 => a[0, 0] * (a[1, 1] * a[2, 2] - a[1, 2] * a[2, 1]) - a[0, 1] * (a[1, 0] * a[2, 2] - a[1, 2] * a[2, 0]) + a[0, 2] * (a[1, 0] * a[2, 1] - a[1, 1] * a[2, 0]);
    public bool Finite => a.Cast<double>().All(double.IsFinite);
    public static Mat LookAt(Vec eye, Vec target, Vec up) { var z = (eye - target).Unit(); var x = Vec.Cross(up, z).Unit(); var y = Vec.Cross(z, x); var m = Identity(); Vec[] rows = { x, y, z }; for (int i = 0; i < 3; i++) { m[i, 0] = rows[i].X; m[i, 1] = rows[i].Y; m[i, 2] = rows[i].Z; m[i, 3] = -Vec.Dot(rows[i], eye); } return m; }
    // OpenGL-style clip inequalities -w <= x,y,z <= w; camera looks along -Z.
    public static Mat Perspective(double fov, double aspect, double near, double far) { if (fov <= 0 || fov >= 180 || aspect <= 0 || near <= 0 || far <= near) throw new ArgumentException("Неверные параметры перспективы: 0 < Near < Far."); var m = new Mat(); double f = 1 / Math.Tan(fov * Math.PI / 360); m[0, 0] = f / aspect; m[1, 1] = f; m[2, 2] = (far + near) / (near - far); m[2, 3] = 2 * far * near / (near - far); m[3, 2] = -1; return m; }
}
