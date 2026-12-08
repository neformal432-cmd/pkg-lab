using System.Diagnostics;
namespace Lab6;

public static class Performance
{
    // Synchronous complete WinForms frames, including model, diagnostics and all four views.
    public static object Measure(MainForm form, bool model)
    {
        var results = new List<object>();
        foreach (var setup in model
            ? new[] { (8, 1480, 920), (64, 1480, 920), (64, 1920, 1080) }
            : new[] { (0, 1480, 920), (0, 1920, 1080) })
        {
            if (model) form.Scene.Mesh = Mesh.Generate(42, setup.Item1);
            form.Scene.Model = Mat.Identity();
            form.ClientSize = new(setup.Item2, setup.Item3);
            form.RefreshViews();
            using var capture=new Bitmap(form.Width,form.Height);
            for (int i = 0; i < 5; i++) Frame();
            var times = new List<double>();
            long allocated = GC.GetAllocatedBytesForCurrentThread();
            long totalAllocated=GC.GetTotalAllocatedBytes(true);
            int renderCount=form.TotalRenderCount;
            int gen2 = GC.CollectionCount(2);
            for (int i = 0; i < 60; i++)
            {
                var watch = Stopwatch.StartNew();
                Frame();
                watch.Stop();
                times.Add(watch.Elapsed.TotalMilliseconds);
            }
            allocated = GC.GetAllocatedBytesForCurrentThread() - allocated;
            times.Sort();
            results.Add(new { detail = setup.Item1, clientWidth = setup.Item2, clientHeight = setup.Item3,
                frames = times.Count, medianMs = (times[29] + times[30]) / 2, p95Ms = times[56], maxMs = times[^1],
                managedBytesPerFrame = allocated / 60, totalManagedBytesPerFrame=(GC.GetTotalAllocatedBytes(true)-totalAllocated)/60, renderedViews=form.TotalRenderCount-renderCount, gen2Collections = GC.CollectionCount(2) - gen2 });
            void Frame()
            {
                form.Apply(form.Scene.DragRotation(3, 3, -1.5));
                form.Refresh();
                form.DrawToBitmap(capture,new Rectangle(0,0,form.Width,form.Height));
            }
        }
        return new { time = DateTimeOffset.Now, runtime = Environment.Version.ToString(), model, results };
    }
}
