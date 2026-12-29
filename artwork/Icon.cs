using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

// Offline artwork tool. The logo uses the same 40 by 40 coordinate space as Studio.xaml.
internal static class IconBuilder
{
    static Bitmap Paint(int size)
    {
        using (Bitmap large = new Bitmap(size * 4, size * 4, PixelFormat.Format32bppArgb))
        using (Graphics g = Graphics.FromImage(large))
        using (GraphicsPath tile = new GraphicsPath())
        using (Brush charcoal = new SolidBrush(Color.FromArgb(23, 22, 29)))
        using (Brush ruby = new SolidBrush(Color.FromArgb(255, 73, 99)))
        using (Brush light = new SolidBrush(Color.FromArgb(255, 188, 198)))
        using (Pen orbit = new Pen(Color.FromArgb(254, 80, 105), size < 32 ? 2.6f : 2f))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.ScaleTransform(large.Width / 50f, large.Height / 50f);
            tile.AddArc(0, 0, 22, 22, 180, 90);
            tile.AddArc(28, 0, 22, 22, 270, 90);
            tile.AddArc(28, 28, 22, 22, 0, 90);
            tile.AddArc(0, 28, 22, 22, 90, 90);
            tile.CloseFigure();
            g.FillPath(charcoal, tile);
            g.TranslateTransform(5, 4);
            g.FillPolygon(ruby, new[] {new Point(2, 6), new Point(12, 6), new Point(20, 24),
                new Point(28, 6), new Point(38, 6), new Point(24, 36), new Point(16, 36)});
            g.FillPolygon(light, new[] {new Point(2, 6), new Point(12, 6),
                new Point(20, 24), new Point(16, 34)});
            // Cubic form of the studio mark's quadratic curve.
            g.DrawBezier(orbit, 1f, 28f, 47f / 3f, 30f, 85f / 3f, 23f, 39f, 7f);
            Bitmap bitmap = new Bitmap(size, size, PixelFormat.Format32bppArgb);
            using (Graphics output = Graphics.FromImage(bitmap))
            {
                output.PixelOffsetMode = PixelOffsetMode.Half;
                output.InterpolationMode = InterpolationMode.HighQualityBicubic;
                output.DrawImage(large, new Rectangle(0, 0, size, size));
            }
            return bitmap;
        }
    }

    static byte[] Frame(int size)
    {
        using (Bitmap bitmap = Paint(size))
        using (MemoryStream stream = new MemoryStream())
        using (BinaryWriter data = new BinaryWriter(stream))
        {
            if (size == 256)
            {
                bitmap.Save(stream, ImageFormat.Png);
                return stream.ToArray();
            }
            // 32-bit bottom-up DIB followed by a DWORD-aligned transparency mask.
            int stride = (size + 31) / 32 * 4;
            byte[] mask = new byte[size * stride];
            data.Write(40);
            data.Write(size);
            data.Write(size * 2);
            data.Write((ushort)1);
            data.Write((ushort)32);
            data.Write(0);
            data.Write(4 * size * size);
            data.Write(new byte[16]);
            for (int row = 0; row < size; row++)
            {
                for (int col = 0; col < size; col++)
                {
                    Color pixel = bitmap.GetPixel(col, size - row - 1);
                    data.Write(pixel.ToArgb());
                    if (pixel.A == 0)
                        mask[row * stride + col / 8] |= (byte)(128 >> (col % 8));
                }
            }
            data.Write(mask);
            return stream.ToArray();
        }
    }

    public static void Main(string[] args)
    {
        if (args.Length != 1)
            throw new ArgumentException("Supply one destination .ico path.");
        int[] sizes = {16, 20, 24, 32, 40, 48, 64, 96, 128, 256};
        byte[][] frames = Array.ConvertAll(sizes, Frame);
        using (BinaryWriter file = new BinaryWriter(File.Create(args[0])))
        {
            file.Write((ushort)0);
            file.Write((ushort)1);
            file.Write((ushort)sizes.Length);
            int offset = 6 + sizes.Length * 16;
            for (int i = 0; i < sizes.Length; ++i)
            {
                byte side = sizes[i] == 256 ? (byte)0 : (byte)sizes[i];
                file.Write(side);
                file.Write(side);
                file.Write((ushort)0);
                file.Write((ushort)1);
                file.Write((ushort)32);
                file.Write(frames[i].Length);
                file.Write(offset);
                offset += frames[i].Length;
            }
            foreach (byte[] frame in frames)
                file.Write(frame);
        }
    }
}
