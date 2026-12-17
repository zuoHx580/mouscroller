using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace ScrollSwitch;

static class AppIcon
{
    public static readonly Bitmap Image = Load();

    public static Icon Create()
    {
        using var stream = new MemoryStream(BuildIco(Image, [16, 24, 32, 48, 256]));
        return new Icon(stream);
    }

    static Bitmap Load()
    {
        using var stream = typeof(AppIcon).Assembly.GetManifestResourceStream("ScrollSwitch.logo.png")
            ?? throw new InvalidOperationException("缺少 logo。");
        using var source = new Bitmap(stream);
        return new Bitmap(source);
    }

    public static byte[] BuildIco(Bitmap source, int[] sizes)
    {
        var pngs = new List<byte[]>(sizes.Length);
        foreach (int size in sizes)
        {
            using var bitmap = new Bitmap(size, size, PixelFormat.Format32bppArgb);
            using (var graphics = Graphics.FromImage(bitmap))
            {
                graphics.Clear(Color.Transparent);
                graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
                graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
                graphics.CompositingQuality = CompositingQuality.HighQuality;
                graphics.DrawImage(source, new Rectangle(0, 0, size, size));
            }

            using var buffer = new MemoryStream();
            bitmap.Save(buffer, ImageFormat.Png);
            pngs.Add(buffer.ToArray());
        }

        using var output = new MemoryStream();
        using var writer = new BinaryWriter(output);
        writer.Write((ushort)0);
        writer.Write((ushort)1);
        writer.Write((ushort)pngs.Count);
        int offset = 6 + 16 * pngs.Count;
        for (int i = 0; i < pngs.Count; i++)
        {
            byte side = sizes[i] >= 256 ? (byte)0 : (byte)sizes[i];
            writer.Write(side);
            writer.Write(side);
            writer.Write((byte)0);
            writer.Write((byte)0);
            writer.Write((ushort)1);
            writer.Write((ushort)32);
            writer.Write(pngs[i].Length);
            writer.Write(offset);
            offset += pngs[i].Length;
        }

        foreach (byte[] png in pngs)
            writer.Write(png);
        writer.Flush();
        return output.ToArray();
    }
}
