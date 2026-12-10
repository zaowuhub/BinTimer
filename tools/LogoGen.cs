using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;

/// <summary>
/// 生成 BinTimer 的 LOGO 与多尺寸图标。
/// 三种图案（style）：
///   0 = 翠绿圆桶（默认）  1 = 石墨方桶  2 = 青色提手桶
/// 共同点：透明背景、没有底框、盖子只比桶身宽一点点、常态彩色 / 拦截态红色。
/// 16~64px 使用未压缩 32bpp DIB 帧（GDI/托盘图标最稳），256px 使用 PNG 帧。
/// 用法：logogen.exe [输出目录] [style]   或   logogen.exe [输出目录] sheet
/// </summary>
internal static class LogoGen
{
    private static readonly int[] DibSizes = new int[] { 16, 20, 24, 32, 48, 64 };

    private static void Main(string[] args)
    {
        string outDir = args.Length > 0 ? args[0] : "build";
        Directory.CreateDirectory(outDir);

        if (args.Length > 1 && args[1] == "sheet")
        {
            MakeSheet(Path.Combine(outDir, "style_sheet.png"));
            Console.WriteLine("style sheet written");
            return;
        }

        int style = 2;
        if (args.Length > 1)
        {
            int.TryParse(args[1], out style);
        }

        SaveIco(Path.Combine(outDir, "icon_normal.ico"), style, false);
        SaveIco(Path.Combine(outDir, "icon_alert.ico"), style, true);
        File.Copy(Path.Combine(outDir, "icon_normal.ico"), Path.Combine(outDir, "app.ico"), true);

        using (Bitmap big = Draw(256, style, false))
        {
            big.Save(Path.Combine(outDir, "logo.png"), ImageFormat.Png);
        }

        Console.WriteLine("logo + icons written to " + outDir + " (style " + style + ")");
    }

    // ---------------- 入口 ----------------

    private static Bitmap Draw(int size, int style, bool alert)
    {
        // 第一遍：按原始坐标画一次，量出真正的着色范围
        Rectangle bbox;
        using (Bitmap probe = new Bitmap(size, size, PixelFormat.Format32bppArgb))
        {
            using (Graphics g = Graphics.FromImage(probe))
            {
                Setup(g);
                g.Clear(Color.Transparent);
                DrawRaw(g, size, style, alert);
            }
            bbox = AlphaBounds(probe);
        }

        // 第二遍：整体等比缩放并居中，让图形尽量铺满画布
        // （否则图标在任务栏/托盘里会比别的程序明显小一圈）
        float pad = size <= 20 ? 0.5f : Math.Max(1f, size * 0.030f);
        float box = size - pad * 2f;
        float k = 1f;
        if (bbox.Width > 0 && bbox.Height > 0)
        {
            k = Math.Min(box / bbox.Width, box / bbox.Height);
            if (k < 1f) k = 1f;   // 只放大不缩小
        }

        Bitmap bmp = new Bitmap(size, size, PixelFormat.Format32bppArgb);
        using (Graphics g = Graphics.FromImage(bmp))
        {
            Setup(g);
            g.Clear(Color.Transparent);
            float cx = bbox.X + bbox.Width / 2f;
            float cy = bbox.Y + bbox.Height / 2f;
            g.TranslateTransform(size / 2f, size / 2f);
            g.ScaleTransform(k, k);
            g.TranslateTransform(-cx, -cy);
            DrawRaw(g, size, style, alert);
        }
        return bmp;
    }

    private static void Setup(Graphics g)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.CompositingQuality = CompositingQuality.HighQuality;
    }

    private static void DrawRaw(Graphics g, float s, int style, bool alert)
    {
        if (style == 1) DrawSquare(g, s, alert);
        else if (style == 2) DrawPail(g, s, alert);
        else DrawGreen(g, s, alert);
    }

    /// <summary>非透明像素的外接矩形。</summary>
    private static Rectangle AlphaBounds(Bitmap bmp)
    {
        int minX = bmp.Width, minY = bmp.Height, maxX = -1, maxY = -1;
        for (int y = 0; y < bmp.Height; y++)
        {
            for (int x = 0; x < bmp.Width; x++)
            {
                if (bmp.GetPixel(x, y).A > 8)
                {
                    if (x < minX) minX = x;
                    if (x > maxX) maxX = x;
                    if (y < minY) minY = y;
                    if (y > maxY) maxY = y;
                }
            }
        }
        if (maxX < 0) return Rectangle.Empty;
        return new Rectangle(minX, minY, maxX - minX + 1, maxY - minY + 1);
    }

    private static Color Hx(string hex)
    {
        return ColorTranslator.FromHtml(hex);
    }

    /// <summary>圆角矩形路径。</summary>
    private static GraphicsPath Round(RectangleF r, float radius)
    {
        GraphicsPath p = new GraphicsPath();
        float d = radius * 2f;
        if (d <= 0.01f || r.Width <= 0.01f || r.Height <= 0.01f)
        {
            p.AddRectangle(r);
            return p;
        }
        if (d > r.Width) d = r.Width;
        if (d > r.Height) d = r.Height;
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    /// <summary>桶身：上沿 tL..tR，下沿 dL..dR，四角可分别倒圆。</summary>
    private static GraphicsPath Body(float tL, float tR, float dL, float dR,
        float top, float bot, float rTop, float rBot)
    {
        GraphicsPath p = new GraphicsPath();
        if (rTop > 0.01f)
        {
            p.AddArc(tL, top, rTop * 2f, rTop * 2f, 180, 90);
            p.AddLine(tL + rTop, top, tR - rTop, top);
            p.AddArc(tR - rTop * 2f, top, rTop * 2f, rTop * 2f, 270, 90);
        }
        else
        {
            p.AddLine(tL, top, tR, top);
        }

        p.AddLine(tR, top + rTop, dR, bot - rBot);

        if (rBot > 0.01f)
        {
            p.AddArc(dR - rBot * 2f, bot - rBot * 2f, rBot * 2f, rBot * 2f, 0, 90);
            p.AddLine(dR - rBot, bot, dL + rBot, bot);
            p.AddArc(dL, bot - rBot * 2f, rBot * 2f, rBot * 2f, 90, 90);
        }
        else
        {
            p.AddLine(dR, bot, dL, bot);
        }

        p.AddLine(dL, bot - rBot, tL, top + rTop);
        p.CloseFigure();
        return p;
    }

    private static void Ribs(Graphics g, float s, float[] centers, float y1, float y2, float w, int alpha)
    {
        using (Pen pen = new Pen(Color.FromArgb(alpha, 255, 255, 255), Math.Max(1f, w)))
        {
            pen.StartCap = LineCap.Round;
            pen.EndCap = LineCap.Round;
            foreach (float cx in centers)
            {
                g.DrawLine(pen, s * cx, y1, s * cx, y2);
            }
        }
    }

    // ---------------- 0：翠绿圆桶 ----------------

    private static void DrawGreen(Graphics g, float s, bool alert)
    {
        Color bodyTop = alert ? Hx("#F2705F") : Hx("#4CC48D");
        Color bodyBot = alert ? Hx("#CE3B2A") : Hx("#25996A");
        Color lid = alert ? Hx("#B2352A") : Hx("#1E7D53");
        bool tiny = s <= 20.5f;

        // 提手：一小段圆角横条，下半截被桶盖压住
        if (!tiny)
        {
            float tw = s * 0.150f, th = s * 0.090f;
            using (GraphicsPath p = Round(new RectangleF((s - tw) / 2f, s * 0.190f, tw, th), s * 0.026f))
            using (SolidBrush b = new SolidBrush(lid))
            {
                g.FillPath(b, p);
            }
        }

        // 桶盖
        float lidL = s * 0.152f, lidR = s * 0.848f;
        float lidT = s * 0.252f, lidH = tiny ? s * 0.098f : s * 0.070f;
        using (GraphicsPath p = Round(new RectangleF(lidL, lidT, lidR - lidL, lidH), s * 0.024f))
        using (SolidBrush b = new SolidBrush(lid))
        {
            g.FillPath(b, p);
        }

        // 桶身（圆桶，上宽下窄）
        float top = lidT + lidH + s * 0.026f;
        float bot = s * 0.905f;
        using (GraphicsPath p = Body(s * 0.195f, s * 0.805f, s * 0.268f, s * 0.732f,
            top, bot, s * 0.030f, s * 0.062f))
        using (LinearGradientBrush br = new LinearGradientBrush(
            new PointF(0, top), new PointF(0, bot), bodyTop, bodyBot))
        {
            g.FillPath(br, p);
        }

        int n = s >= 40f ? 3 : (s >= 26f ? 2 : 1);
        float[] c = n == 3 ? new float[] { 0.415f, 0.5f, 0.585f }
                 : (n == 2 ? new float[] { 0.442f, 0.558f } : new float[] { 0.5f });
        Ribs(g, s, c, top + s * 0.098f, bot - s * 0.112f, s * 0.030f, 150);
    }

    // ---------------- 1：石墨方桶 ----------------

    private static void DrawSquare(Graphics g, float s, bool alert)
    {
        Color body = alert ? Hx("#D2503F") : Hx("#5B6674");
        Color lid = alert ? Hx("#9E3326") : Hx("#3B4552");
        bool tiny = s <= 20.5f;

        if (!tiny)
        {
            float tw = s * 0.160f, th = s * 0.080f;
            using (GraphicsPath p = Round(new RectangleF((s - tw) / 2f, s * 0.200f, tw, th), s * 0.014f))
            using (SolidBrush b = new SolidBrush(lid))
            {
                g.FillPath(b, p);
            }
        }

        float lidL = s * 0.148f, lidR = s * 0.852f;
        float lidT = s * 0.258f, lidH = tiny ? s * 0.092f : s * 0.058f;
        using (GraphicsPath p = Round(new RectangleF(lidL, lidT, lidR - lidL, lidH), s * 0.012f))
        using (SolidBrush b = new SolidBrush(lid))
        {
            g.FillPath(b, p);
        }

        float top = lidT + lidH + s * 0.024f;
        float bot = s * 0.905f;
        using (GraphicsPath p = Body(s * 0.196f, s * 0.804f, s * 0.232f, s * 0.768f,
            top, bot, s * 0.010f, s * 0.030f))
        using (SolidBrush b = new SolidBrush(body))
        {
            g.FillPath(b, p);
        }

        int n = s >= 26f ? 2 : 1;
        float[] c = n == 2 ? new float[] { 0.440f, 0.560f } : new float[] { 0.5f };
        Ribs(g, s, c, top + s * 0.095f, bot - s * 0.105f, s * 0.028f, 150);
    }

    // ---------------- 2：青色提手桶 ----------------

    private static void DrawPail(Graphics g, float s, bool alert)
    {
        Color bodyTop = alert ? Hx("#F07A63") : Hx("#3CBFC5");
        Color bodyBot = alert ? Hx("#CE3E2C") : Hx("#12868C");
        Color lid = alert ? Hx("#A9372A") : Hx("#0E7176");
        bool tiny = s <= 20.5f;

        // 弧形提手：两端落在桶盖边缘
        if (!tiny)
        {
            float w = Math.Max(1.6f, s * 0.050f);
            float r = s * 0.112f;
            using (Pen pen = new Pen(lid, w))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                using (GraphicsPath p = new GraphicsPath())
                {
                    p.AddArc(s * 0.5f - r, s * 0.262f - r, r * 2f, r * 2f, 188, 164);
                    g.DrawPath(pen, p);
                }
            }
        }

        float lidL = s * 0.158f, lidR = s * 0.842f;
        float lidT = s * 0.258f, lidH = tiny ? s * 0.100f : s * 0.066f;

        // 小尺寸下弧线会糊成一团，改成一小段提手条，仍能看出是“带盖的桶”
        if (tiny)
        {
            float tw = s * 0.240f, th = s * 0.070f;
            using (GraphicsPath p = Round(new RectangleF((s - tw) / 2f, lidT - th * 0.60f, tw, th * 1.6f), th * 0.6f))
            using (SolidBrush b = new SolidBrush(lid))
            {
                g.FillPath(b, p);
            }
        }

        using (GraphicsPath p = Round(new RectangleF(lidL, lidT, lidR - lidL, lidH), s * 0.020f))
        using (SolidBrush b = new SolidBrush(lid))
        {
            g.FillPath(b, p);
        }

        float top = lidT + lidH + s * 0.024f;
        float bot = s * 0.905f;
        using (GraphicsPath p = Body(s * 0.200f, s * 0.800f, s * 0.268f, s * 0.732f,
            top, bot, s * 0.026f, s * 0.058f))
        using (LinearGradientBrush br = new LinearGradientBrush(
            new PointF(0, top), new PointF(0, bot), bodyTop, bodyBot))
        {
            g.FillPath(br, p);
        }

        int n = s >= 40f ? 3 : (s >= 26f ? 2 : 1);
        float[] c = n == 3 ? new float[] { 0.418f, 0.5f, 0.582f }
                 : (n == 2 ? new float[] { 0.444f, 0.556f } : new float[] { 0.5f });
        Ribs(g, s, c, top + s * 0.098f, bot - s * 0.110f, s * 0.028f, 140);
    }

    // ---------------- 对比图 ----------------

    private static void MakeSheet(string path)
    {
        int colW = 300, pad = 22, top = 300;
        int w = pad * 2 + colW * 3;
        int h = pad * 2 + top + 132;

        using (Bitmap bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb))
        {
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;
                g.Clear(Hx("#2B2B2B"));
                RenderSheet(g, pad, colW, top);
            }
            bmp.Save(path, ImageFormat.Png);
        }
    }

    private static void RenderSheet(Graphics g, int pad, int colW, int top)
    {
        string[] names = new string[] { "1  翠绿圆桶", "2  石墨方桶", "3  青色提手桶" };
        int[] sizes = new int[] { 16, 24, 32, 48 };

        for (int st = 0; st < 3; st++)
        {
            int x = pad + st * colW;

            using (SolidBrush b = new SolidBrush(Hx("#383838")))
                g.FillRectangle(b, x, pad, colW - 16, top);
            using (Bitmap big = Draw(240, st, false))
                g.DrawImage(big, x + (colW - 16 - 240) / 2, pad + 26, 240, 240);

            using (Font f = new Font("Microsoft YaHei UI", 10f))
            using (SolidBrush b = new SolidBrush(Hx("#CFCFCF")))
                g.DrawString(names[st], f, b, x + 10, pad + top - 26);

            int sy = pad + top + 8;
            using (SolidBrush b = new SolidBrush(Hx("#383838")))
                g.FillRectangle(b, x, sy, colW - 16, 46);
            int cx = x + 10;
            foreach (int sz in sizes)
            {
                using (Bitmap sm = Draw(sz, st, false))
                    g.DrawImage(sm, cx, sy + (46 - sz) / 2, sz, sz);
                cx += sz + 8;
            }

            int ly = sy + 54;
            using (SolidBrush b = new SolidBrush(Hx("#F0F0F0")))
                g.FillRectangle(b, x, ly, colW - 16, 46);
            cx = x + 10;
            foreach (int sz in sizes)
            {
                using (Bitmap sm = Draw(sz, st, false))
                    g.DrawImage(sm, cx, ly + (46 - sz) / 2, sz, sz);
                cx += sz + 8;
            }

            using (Bitmap al = Draw(32, st, true))
                g.DrawImage(al, x + colW - 56, ly + 7, 32, 32);
        }
    }

    // ---------------- ICO 写入 ----------------

    private static void SaveIco(string path, int style, bool alert)
    {
        List<byte[]> frames = new List<byte[]>();
        List<int> dims = new List<int>();

        foreach (int sz in DibSizes)
        {
            using (Bitmap b = Draw(sz, style, alert))
            {
                frames.Add(ToDibFrame(b));
                dims.Add(sz);
            }
        }

        using (Bitmap b256 = Draw(256, style, alert))
        using (MemoryStream ms = new MemoryStream())
        {
            b256.Save(ms, ImageFormat.Png);
            frames.Add(ms.ToArray());
            dims.Add(256);
        }

        using (FileStream fs = File.Create(path))
        using (BinaryWriter bw = new BinaryWriter(fs))
        {
            bw.Write((ushort)0);
            bw.Write((ushort)1);
            bw.Write((ushort)frames.Count);

            int offset = 6 + 16 * frames.Count;
            for (int i = 0; i < frames.Count; i++)
            {
                int sz = dims[i];
                byte dim = (byte)(sz >= 256 ? 0 : sz);
                bw.Write(dim);
                bw.Write(dim);
                bw.Write((byte)0);
                bw.Write((byte)0);
                bw.Write((ushort)1);
                bw.Write((ushort)32);
                bw.Write((uint)frames[i].Length);
                bw.Write((uint)offset);
                offset += frames[i].Length;
            }
            foreach (byte[] f in frames)
            {
                bw.Write(f);
            }
        }
    }

    private static byte[] ToDibFrame(Bitmap bmp)
    {
        int w = bmp.Width;
        int h = bmp.Height;
        BitmapData data = bmp.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        byte[] raw = new byte[data.Stride * h];
        Marshal.Copy(data.Scan0, raw, 0, raw.Length);
        bmp.UnlockBits(data);

        int maskRow = ((w + 31) / 32) * 4;
        int maskSize = maskRow * h;
        int imgSize = w * h * 4;

        using (MemoryStream ms = new MemoryStream())
        using (BinaryWriter bw = new BinaryWriter(ms))
        {
            bw.Write((uint)40);
            bw.Write(w);
            bw.Write(h * 2);
            bw.Write((ushort)1);
            bw.Write((ushort)32);
            bw.Write((uint)0);
            bw.Write((uint)(imgSize + maskSize));
            bw.Write(0);
            bw.Write(0);
            bw.Write((uint)0);
            bw.Write((uint)0);

            for (int y = h - 1; y >= 0; y--)
            {
                bw.Write(raw, y * data.Stride, w * 4);
            }
            bw.Write(new byte[maskSize]);
            bw.Flush();
            return ms.ToArray();
        }
    }
}
