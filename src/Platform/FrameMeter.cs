using static Raylib_cs.Raylib;

// Measure complete frames including presentation, sleep and event polling.
sealed class FrameMeter
{
    readonly double[] samples = new double[1200];
    int count;
    long memory;
    double last;

    public void Record()
    {
        double now = GetTime();
        if (last != 0) samples[count++] = (now - last) * 1000;
        if (count == samples.Length)
        {
            long bytes = GC.GetAllocatedBytesForCurrentThread() - memory;
            Array.Sort(samples);
            Console.WriteLine($"Frame sample {1000 / samples.Average():F1} FPS, p99 {samples[1187]:F2} ms, max {samples[^1]:F2} ms, {bytes} managed bytes");
            count = 0;
        }
        if (count == 0) memory = GC.GetAllocatedBytesForCurrentThread();
        last = now;
    }
}
