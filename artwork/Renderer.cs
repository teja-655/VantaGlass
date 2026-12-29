using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;

internal static class Renderer
{
    public const int Width = 1920, Height = 1080;
    public const int Seconds = 18, Fps = 20, Frames = Seconds * Fps;

    static int[] ReadPixels(Bitmap bitmap)
    {
        var pixels = new int[Width * Height];
        var bounds = new Rectangle(0, 0, Width, Height);
        var data = bitmap.LockBits(bounds, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        try
        {
            if (data.Stride != Width * 4)
                throw new InvalidDataException("Unexpected preview stride.");
            Marshal.Copy(data.Scan0, pixels, 0, pixels.Length);
        }
        finally { bitmap.UnlockBits(data); }
        return pixels;
    }

    // Check uncompressed pixels. A loop whose last sampled frame duplicates its
    // first would pause briefly, so sample t=1 for validation only.
    static void CheckLoop(string prefix, Bitmap frame, Action<Bitmap, int> draw)
    {
        draw(frame, 0);
        int[] start = ReadPixels(frame);
        frame.Save(prefix + "-000.png", ImageFormat.Png);
        draw(frame, Frames / 4);
        int[] quarter = ReadPixels(frame);
        frame.Save(prefix + "-090.png", ImageFormat.Png);
        draw(frame, Frames);
        int[] end = ReadPixels(frame);
        int moving = 0, mismatches = 0;
        for (int i = 0; i < start.Length; i++)
        {
            if (quarter[i] != start[i]) moving++;
            if (end[i] != start[i]) mismatches++;
        }
        Console.WriteLine("Changed pixels at quarter time: {0}. Loop mismatches: {1}.", moving, mismatches);
        if (moving == 0 || mismatches > 0)
            throw new InvalidDataException("Check the scene's motion and loop boundary before encoding.");
    }

    public static void Write(string scene, string output, bool encode, Action<Bitmap, int> draw)
    {
        Console.WriteLine(scene);
        string prefix = Path.Combine(output, scene);
        using (var frame = new Bitmap(Width, Height, PixelFormat.Format32bppArgb))
        {
            CheckLoop(prefix, frame, draw);
            if (!encode) return;
            string movie = prefix + "-Live.mp4";
            string working = prefix + "-in-progress.mp4";
            var timer = Stopwatch.StartNew();
            using (var writer = new NightEncoder(working, Width, Height, Fps))
            {
                for (int i = 0; i < Frames; i++)
                {
                    draw(frame, i);
                    writer.Write(frame);
                    if ((i + 1) % 60 == 0)
                        Console.WriteLine("{0}/{1} frames in {2:F1}s", i + 1, Frames, timer.Elapsed.TotalSeconds);
                }
            }
            File.Move(working, movie);
            Console.WriteLine("Saved {0}", movie);
        }
    }

    public static int Main(string[] args)
    {
        if (args.Length != 3 || (args[0] != "all" && args[0] != "crimson-eclipse" &&
            args[0] != "midnight-sakura") || (args[1] != "preview" && args[1] != "encode"))
        {
            Console.Error.WriteLine("Usage: Renderer (all|crimson-eclipse|midnight-sakura) (preview|encode) output-folder");
            return 2;
        }
        try
        {
            Process.GetCurrentProcess().PriorityClass = ProcessPriorityClass.BelowNormal;
            string output = Path.GetFullPath(args[2]);
            Directory.CreateDirectory(output);
            bool encode = args[1] == "encode";
            if (args[0] != "midnight-sakura") Eclipse.Run(output, encode);
            if (args[0] != "crimson-eclipse") Sakura.Run(output, encode);
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine("{0} (0x{1:X8})", ex.Message, ex.HResult);
            return 1;
        }
    }
}
