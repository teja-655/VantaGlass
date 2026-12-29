using System;
using System.IO;
using System.Linq;
using System.Text;

namespace VantaGlass
{
    // Exercise the actual exporter and Windows cursor loader. The private handles
    // are released here and never passed to the system pointer scheme.
    internal static class PointerChecks
    {
        internal static int Run()
        {
            int[] sizes = { 24, 32, 40, 48, 56, 64, 72, 32 };
            Require(Options.Packs.Length == 8 && Options.Packs.Distinct().Count() == 8, "Expected eight pointer designs.");
            Require(PointerKit.Names.Length == 17 && PointerKit.Names.Distinct().Count() == 17 &&
                PointerKit.Ids.Length == 17 && PointerKit.Ids.Distinct().Count() == 17, "Expected 17 distinct cursor roles.");
            string root = Path.Combine(Path.GetTempPath(), "VantaGlass-cursors-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            int count = 0;
            try
            {
                for (int i = 0; i < Options.Packs.Length; i++)
                {
                    var options = new Options { PointerPack = Options.Packs[i], PointerSize = sizes[i],
                        PointerSpeed = new[] { 3, 6, 10 }[i % 3], Animated = true };
                    string folder = PointerKit.Pack(root, options, "#F23267");
                    Require(Directory.GetFiles(folder).Length == 17, "Incomplete export for " + options.PointerPack);
                    for (int role = 0; role < 17; role++)
                    {
                        bool animated = role == 0 || role == 4 || role == 5;
                        string file = PointerKit.RoleFile(folder, role, options);
                        try
                        {
                            Require(Path.GetExtension(file) == (animated ? ".ani" : ".cur"), "Wrong cursor type.");
                            using (var input = new BinaryReader(File.OpenRead(file)))
                            {
                                if (animated) CheckAnimation(input, options);
                                else CheckFrame(input, options.PointerSize, (int)input.BaseStream.Length);
                                Require(input.BaseStream.Position == input.BaseStream.Length, "Unexpected trailing cursor data.");
                            }
                            IntPtr cursor = NativeStyle.PrepareCursor(file, options.PointerSize);
                            try { Require(cursor != IntPtr.Zero, "Windows returned an empty cursor."); }
                            finally
                            {
                                if (cursor != IntPtr.Zero)
                                    Require(NativeStyle.DestroyCursor(cursor), "Windows could not release the test cursor.");
                            }
                            count++;
                        }
                        catch (Exception error)
                        {
                            throw new InvalidDataException(options.PointerPack + " / " + Path.GetFileName(file) +
                                " (" + sizes[i] + " px) failed the pointer check.", error);
                        }
                    }
                }
            }
            finally
            {
                // Only remove direct outputs of this run, including partial exports.
                foreach (string folder in Directory.GetDirectories(root))
                {
                    if ((File.GetAttributes(folder) & FileAttributes.ReparsePoint) != 0) continue;
                    foreach (string file in Directory.GetFiles(folder)) File.Delete(file);
                    Directory.Delete(folder);
                }
                Directory.Delete(root);
            }
            return count;
        }

        static void CheckAnimation(BinaryReader input, Options options)
        {
            long length = input.BaseStream.Length;
            Require(Code(input) == "RIFF" && input.ReadUInt32() == length - 8 && Code(input) == "ACON", "Invalid ANI container.");
            Require(Code(input) == "anih" && input.ReadInt32() == 36 && input.ReadInt32() == 36, "Invalid animation header.");
            Require(input.ReadInt32() == 12 && input.ReadInt32() == 12, "Expected 12 frames and 12 steps.");
            input.BaseStream.Position += 16;
            Require(input.ReadInt32() == options.PointerSpeed && input.ReadInt32() == 1, "Incorrect timing or cursor flags.");
            Require(Code(input) == "LIST" && input.ReadUInt32() == length - input.BaseStream.Position &&
                Code(input) == "fram", "Invalid animation frame list.");
            byte[] first = null;
            bool changed = false;
            for (int frame = 0; frame < 12; frame++)
            {
                Require(Code(input) == "icon", "Missing cursor frame.");
                int size = input.ReadInt32();
                byte[] pixels = CheckFrame(input, options.PointerSize, size);
                if (first == null) first = pixels;
                else if (!first.SequenceEqual(pixels)) changed = true;
                if ((size & 1) != 0) input.ReadByte();
            }
            Require(changed, "The animation has no visible changes.");
        }

        static byte[] CheckFrame(BinaryReader input, int size, int bytes)
        {
            Require(input.ReadUInt16() == 0 && input.ReadUInt16() == 2 && input.ReadUInt16() == 1, "Invalid CUR header.");
            Require(input.ReadByte() == size && input.ReadByte() == size && input.ReadUInt16() == 0, "Incorrect cursor dimensions.");
            Require(input.ReadUInt16() < size && input.ReadUInt16() < size, "Hotspot lies outside the cursor.");
            int maskBytes = ((size + 31) / 32) * 4 * size;
            Require(input.ReadInt32() == bytes - 22 && input.ReadInt32() == 22 &&
                bytes == 22 + 40 + size * size * 4 + maskBytes, "Invalid bitmap length or offset.");
            Require(input.ReadInt32() == 40 && input.ReadInt32() == size && input.ReadInt32() == 2 * size &&
                input.ReadUInt16() == 1 && input.ReadUInt16() == 32, "Invalid cursor bitmap.");
            input.BaseStream.Position += 24;
            byte[] pixels = input.ReadBytes(size * size * 4);
            bool clear = false, opaque = false;
            for (int i = 3; i < pixels.Length; i += 4)
            {
                clear |= pixels[i] == 0;
                opaque |= pixels[i] >= 128;
            }
            Require(clear && opaque && input.ReadBytes(maskBytes).Length == maskBytes, "Missing cursor silhouette or mask.");
            return pixels;
        }

        static string Code(BinaryReader input) { return Encoding.ASCII.GetString(input.ReadBytes(4)); }
        static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidDataException(message);
        }
    }
}
