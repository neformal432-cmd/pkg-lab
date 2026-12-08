namespace Lab6;

internal static class Program
{
    [STAThread]
    static int Main(string[] args)
    {
#if MODEL
        const bool model=true;
#else
        const bool model = false;
#endif
        ApplicationConfiguration.Initialize();
        if (args.Length >= 2 && args[0] == "--profile")
        {
            string output = Path.GetFullPath(args[1]); Directory.CreateDirectory(Path.GetDirectoryName(output)!);
            using var profile = new MainForm(model);
            profile.Shown += (_,_) => profile.BeginInvoke(new Action(() => {
                try { Verification.Save(Performance.Measure(profile,model),output); }
                catch(Exception ex) { File.WriteAllText(output+".error",ex.ToString()); Environment.ExitCode=1; }
                finally { profile.Close(); }
            }));
            Application.Run(profile); return Environment.ExitCode;
        }
        if (args.Length >= 2 && args[0] == "--verify")
        {
            string dir = Path.GetFullPath(args[1]); Directory.CreateDirectory(dir);
            try
            {
                var results = Verification.Run(model, dir); Verification.Save(results, Path.Combine(dir, "checks.json")); using var f = new MainForm(model); f.Shown += (_, _) =>
                {
                    f.BeginInvoke(new Action(() =>
                    {
                        try
                        {
                            Verification.Save(Verification.CheckInteractions(f),Path.Combine(dir,"mouse-checks.json")); f.SaveScreenshot(Path.Combine(dir, "default.png")); f.Apply(Mat.Translation(20, -15, 10) * Mat.Rotation(new(0, 0, 1, 0), 25) * Mat.Scale(-1, 1.3, .8)); f.SelectTab(1); f.SaveScreenshot(Path.Combine(dir, "mirror.png")); f.Scene.Model = Mat.Identity(); f.Scene.Yaw = -90; f.Scene.Pitch = 85; f.SelectTab(0); f.RefreshViews(); f.SaveScreenshot(Path.Combine(dir, "hole.png")); f.Scene.Yaw = -55; f.Scene.Pitch = 35; f.Scene.Model = Mat.Around(f.Scene.P1, f.Scene.P2, 30); f.Scene.Solid = false; f.SelectTab(2); f.SaveScreenshot(Path.Combine(dir, "axis.png")); f.Scene.Model = Mat.Identity(); f.Scene.Solid = model; f.Scene.Yaw = -55; f.Scene.Pitch = 35; f.ClientSize = new(1080, 700); f.SelectTab(3); f.SaveScreenshot(Path.Combine(dir, "small.png")); f.Font = new Font("Segoe UI", 14.25f); f.Scale(new SizeF(1.5f, 1.5f)); f.ClientSize = new(1620, 1050); f.SaveScreenshot(Path.Combine(dir, "scaled150.png"));
                        }
                        catch (Exception ex) { File.WriteAllText(Path.Combine(dir, "ui-error.txt"), ex.ToString()); Environment.ExitCode = 1; }
                        finally { f.Close(); }
                    }));
                }; Application.Run(f); return Environment.ExitCode;
            }
            catch (Exception ex) { File.WriteAllText(Path.Combine(dir, "error.txt"), ex.ToString()); return 1; }
        }
        Application.Run(new MainForm(model)); return 0;
    }
}
