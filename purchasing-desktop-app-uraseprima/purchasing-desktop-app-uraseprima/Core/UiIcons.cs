using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace PurchasingUP.Core
{
    public enum UiIcon
    {
        Dashboard,
        Pengajuan,
        Order,
        TerimaBarang,
        KeluarBarang,
        ExportLaporan,
        Barang,
        Supplier,
        Gudang,
        Pengguna,
        Riwayat,
        Database,
        Logout,
        Plus,
        Search,
        Clear,
        Print,
        Sync,
        Refresh,
        ArrowRight,
        Trash,
        Cancel,
        Barcode,
        Excel,
        Xml,
        Save,
        Pdf,
        ChevronDown,
        Edit
    }

    /// <summary>
    /// Generator ikon vektor anti-aliased 16x16 (gaya Lucide/Fluent line icons)
    /// tanpa ketergantungan font atau aset eksternal, di-cache per (ikon, warna, ukuran).
    /// </summary>
    public static class UiIcons
    {
        private static readonly Dictionary<string, Bitmap> Cache = new Dictionary<string, Bitmap>();

        public static Bitmap Get(UiIcon icon, Color color, int size = 16)
        {
            string key = $"{icon}_{color.ToArgb()}_{size}";
            if (Cache.TryGetValue(key, out Bitmap existing))
                return existing;

            var bmp = new Bitmap(size, size);
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.Clear(Color.Transparent);

                float s = size / 16f;
                using (var pen = new Pen(color, Math.Max(1.4f, 1.55f * s))
                {
                    StartCap = LineCap.Round,
                    EndCap = LineCap.Round,
                    LineJoin = LineJoin.Round
                })
                using (var brush = new SolidBrush(color))
                {
                    DrawIcon(g, pen, brush, icon, s);
                }
            }

            Cache[key] = bmp;
            return bmp;
        }

        private static void DrawIcon(Graphics g, Pen p, Brush b, UiIcon icon, float s)
        {
            switch (icon)
            {
                case UiIcon.Dashboard:
                    DrawRoundRect(g, p, 2 * s, 2 * s, 5 * s, 5 * s, 1.2f * s);
                    DrawRoundRect(g, p, 9 * s, 2 * s, 5 * s, 5 * s, 1.2f * s);
                    DrawRoundRect(g, p, 2 * s, 9 * s, 5 * s, 5 * s, 1.2f * s);
                    DrawRoundRect(g, p, 9 * s, 9 * s, 5 * s, 5 * s, 1.2f * s);
                    break;

                case UiIcon.Pengajuan:
                    DrawRoundRect(g, p, 3 * s, 1.8f * s, 10 * s, 12.4f * s, 1.5f * s);
                    g.DrawLine(p, 5.5f * s, 5.5f * s, 10.5f * s, 5.5f * s);
                    g.DrawLine(p, 5.5f * s, 8.3f * s, 10.5f * s, 8.3f * s);
                    g.DrawLine(p, 5.5f * s, 11.1f * s, 8.5f * s, 11.1f * s);
                    break;

                case UiIcon.Order:
                    g.DrawLines(p, new[]
                    {
                        new PointF(1.8f * s, 2.8f * s),
                        new PointF(3.8f * s, 2.8f * s),
                        new PointF(5.2f * s, 10.2f * s),
                        new PointF(12.6f * s, 10.2f * s),
                        new PointF(14.0f * s, 5.0f * s),
                        new PointF(4.3f * s, 5.0f * s)
                    });
                    g.FillEllipse(b, 5.2f * s, 12.0f * s, 2.2f * s, 2.2f * s);
                    g.FillEllipse(b, 11.0f * s, 12.0f * s, 2.2f * s, 2.2f * s);
                    break;

                case UiIcon.TerimaBarang:
                    g.DrawLine(p, 8 * s, 2 * s, 8 * s, 9.5f * s);
                    g.DrawLines(p, new[] { new PointF(5.2f * s, 6.8f * s), new PointF(8 * s, 9.8f * s), new PointF(10.8f * s, 6.8f * s) });
                    g.DrawLines(p, new[] { new PointF(2.5f * s, 10.2f * s), new PointF(2.5f * s, 13.4f * s), new PointF(13.5f * s, 13.4f * s), new PointF(13.5f * s, 10.2f * s) });
                    break;

                case UiIcon.KeluarBarang:
                    g.DrawLine(p, 8 * s, 9.8f * s, 8 * s, 2.2f * s);
                    g.DrawLines(p, new[] { new PointF(5.2f * s, 5.0f * s), new PointF(8 * s, 2.0f * s), new PointF(10.8f * s, 5.0f * s) });
                    g.DrawLines(p, new[] { new PointF(2.5f * s, 10.2f * s), new PointF(2.5f * s, 13.4f * s), new PointF(13.5f * s, 13.4f * s), new PointF(13.5f * s, 10.2f * s) });
                    break;

                case UiIcon.ExportLaporan:
                    DrawRoundRect(g, p, 2.2f * s, 2.2f * s, 11.6f * s, 11.6f * s, 1.6f * s);
                    g.DrawLine(p, 5 * s, 11 * s, 5 * s, 8.2f * s);
                    g.DrawLine(p, 8 * s, 11 * s, 8 * s, 5.5f * s);
                    g.DrawLine(p, 11 * s, 11 * s, 11 * s, 7.0f * s);
                    break;

                case UiIcon.Barang:
                    g.DrawPolygon(p, new[]
                    {
                        new PointF(8 * s, 1.8f * s),
                        new PointF(13.8f * s, 4.8f * s),
                        new PointF(13.8f * s, 11.2f * s),
                        new PointF(8 * s, 14.2f * s),
                        new PointF(2.2f * s, 11.2f * s),
                        new PointF(2.2f * s, 4.8f * s)
                    });
                    g.DrawLine(p, 2.2f * s, 4.8f * s, 8 * s, 7.8f * s);
                    g.DrawLine(p, 13.8f * s, 4.8f * s, 8 * s, 7.8f * s);
                    g.DrawLine(p, 8 * s, 7.8f * s, 8 * s, 14.2f * s);
                    break;

                case UiIcon.Supplier:
                    DrawRoundRect(g, p, 2 * s, 3.5f * s, 8 * s, 7.2f * s, 1f * s);
                    g.DrawLines(p, new[] { new PointF(10 * s, 5.5f * s), new PointF(12.6f * s, 5.5f * s), new PointF(14.2f * s, 7.8f * s), new PointF(14.2f * s, 10.7f * s), new PointF(10 * s, 10.7f * s) });
                    g.FillEllipse(b, 3.6f * s, 11.2f * s, 2.4f * s, 2.4f * s);
                    g.FillEllipse(b, 10.6f * s, 11.2f * s, 2.4f * s, 2.4f * s);
                    break;

                case UiIcon.Gudang:
                    g.DrawLines(p, new[] { new PointF(2 * s, 6.2f * s), new PointF(8 * s, 2.2f * s), new PointF(14 * s, 6.2f * s) });
                    g.DrawLines(p, new[] { new PointF(3 * s, 6.2f * s), new PointF(3 * s, 13.6f * s), new PointF(13 * s, 13.6f * s), new PointF(13 * s, 6.2f * s) });
                    g.DrawRectangle(p, 6 * s, 9 * s, 4 * s, 4.6f * s);
                    break;

                case UiIcon.Pengguna:
                    g.DrawEllipse(p, 5.4f * s, 2.2f * s, 5.2f * s, 5.2f * s);
                    g.DrawArc(p, 2.6f * s, 9.0f * s, 10.8f * s, 8.5f * s, 190, 160);
                    break;

                case UiIcon.Riwayat:
                    g.DrawEllipse(p, 2.2f * s, 2.2f * s, 11.6f * s, 11.6f * s);
                    g.DrawLine(p, 8 * s, 4.8f * s, 8 * s, 8.2f * s);
                    g.DrawLine(p, 8 * s, 8.2f * s, 10.8f * s, 9.6f * s);
                    break;

                case UiIcon.Database:
                    g.DrawEllipse(p, 2.8f * s, 2.2f * s, 10.4f * s, 3.4f * s);
                    g.DrawLine(p, 2.8f * s, 3.9f * s, 2.8f * s, 12.0f * s);
                    g.DrawLine(p, 13.2f * s, 3.9f * s, 13.2f * s, 12.0f * s);
                    g.DrawArc(p, 2.8f * s, 6.2f * s, 10.4f * s, 3.4f * s, 0, 180);
                    g.DrawArc(p, 2.8f * s, 10.2f * s, 10.4f * s, 3.4f * s, 0, 180);
                    break;

                case UiIcon.Logout:
                    g.DrawLines(p, new[] { new PointF(7 * s, 2.5f * s), new PointF(3 * s, 2.5f * s), new PointF(3 * s, 13.5f * s), new PointF(7 * s, 13.5f * s) });
                    g.DrawLine(p, 6.8f * s, 8 * s, 13.5f * s, 8 * s);
                    g.DrawLines(p, new[] { new PointF(10.8f * s, 5.2f * s), new PointF(13.6f * s, 8 * s), new PointF(10.8f * s, 10.8f * s) });
                    break;

                case UiIcon.Plus:
                    g.DrawLine(p, 8 * s, 3 * s, 8 * s, 13 * s);
                    g.DrawLine(p, 3 * s, 8 * s, 13 * s, 8 * s);
                    break;

                case UiIcon.Search:
                    g.DrawEllipse(p, 2.4f * s, 2.4f * s, 8.2f * s, 8.2f * s);
                    g.DrawLine(p, 9.6f * s, 9.6f * s, 13.6f * s, 13.6f * s);
                    break;

                case UiIcon.Clear:
                    g.DrawLine(p, 4.2f * s, 4.2f * s, 11.8f * s, 11.8f * s);
                    g.DrawLine(p, 11.8f * s, 4.2f * s, 4.2f * s, 11.8f * s);
                    break;

                case UiIcon.Print:
                    g.DrawRectangle(p, 4.5f * s, 2.2f * s, 7 * s, 3.5f * s);
                    DrawRoundRect(g, p, 2.2f * s, 5.6f * s, 11.6f * s, 5.2f * s, 1.2f * s);
                    g.DrawRectangle(p, 4.5f * s, 9.2f * s, 7 * s, 4.5f * s);
                    break;

                case UiIcon.Sync:
                case UiIcon.Refresh:
                    g.DrawArc(p, 2.6f * s, 2.6f * s, 10.8f * s, 10.8f * s, 200, 140);
                    g.DrawLines(p, new[] { new PointF(11.4f * s, 2.8f * s), new PointF(13.4f * s, 5.4f * s), new PointF(10.4f * s, 5.8f * s) });
                    g.DrawArc(p, 2.6f * s, 2.6f * s, 10.8f * s, 10.8f * s, 20, 140);
                    g.DrawLines(p, new[] { new PointF(4.6f * s, 13.2f * s), new PointF(2.6f * s, 10.6f * s), new PointF(5.6f * s, 10.2f * s) });
                    break;

                case UiIcon.ArrowRight:
                    g.DrawLine(p, 3 * s, 8 * s, 13 * s, 8 * s);
                    g.DrawLines(p, new[] { new PointF(9.2f * s, 4.4f * s), new PointF(13.0f * s, 8 * s), new PointF(9.2f * s, 11.6f * s) });
                    break;

                case UiIcon.Trash:
                    g.DrawLine(p, 2.8f * s, 4.5f * s, 13.2f * s, 4.5f * s);
                    g.DrawLine(p, 6 * s, 2.4f * s, 10 * s, 2.4f * s);
                    g.DrawLines(p, new[] { new PointF(4.2f * s, 4.5f * s), new PointF(4.8f * s, 13.4f * s), new PointF(11.2f * s, 13.4f * s), new PointF(11.8f * s, 4.5f * s) });
                    g.DrawLine(p, 6.8f * s, 7.0f * s, 6.8f * s, 11.0f * s);
                    g.DrawLine(p, 9.2f * s, 7.0f * s, 9.2f * s, 11.0f * s);
                    break;

                case UiIcon.Cancel:
                    g.DrawEllipse(p, 2.2f * s, 2.2f * s, 11.6f * s, 11.6f * s);
                    g.DrawLine(p, 5.4f * s, 5.4f * s, 10.6f * s, 10.6f * s);
                    break;

                case UiIcon.Barcode:
                    g.DrawLine(p, 2.5f * s, 3.5f * s, 2.5f * s, 12.5f * s);
                    g.DrawLine(p, 5.0f * s, 3.5f * s, 5.0f * s, 12.5f * s);
                    g.DrawLine(p, 7.5f * s, 3.5f * s, 7.5f * s, 12.5f * s);
                    g.DrawLine(p, 10.5f * s, 3.5f * s, 10.5f * s, 12.5f * s);
                    g.DrawLine(p, 13.2f * s, 3.5f * s, 13.2f * s, 12.5f * s);
                    break;

                case UiIcon.Excel:
                    DrawRoundRect(g, p, 2.4f * s, 2.4f * s, 11.2f * s, 11.2f * s, 1.4f * s);
                    g.DrawLine(p, 2.4f * s, 6.4f * s, 13.6f * s, 6.4f * s);
                    g.DrawLine(p, 2.4f * s, 10.0f * s, 13.6f * s, 10.0f * s);
                    g.DrawLine(p, 7.0f * s, 6.4f * s, 7.0f * s, 13.6f * s);
                    break;

                case UiIcon.Xml:
                    g.DrawLines(p, new[] { new PointF(5.5f * s, 4.5f * s), new PointF(2.2f * s, 8 * s), new PointF(5.5f * s, 11.5f * s) });
                    g.DrawLines(p, new[] { new PointF(10.5f * s, 4.5f * s), new PointF(13.8f * s, 8 * s), new PointF(10.5f * s, 11.5f * s) });
                    g.DrawLine(p, 9.0f * s, 3.5f * s, 7.0f * s, 12.5f * s);
                    break;

                case UiIcon.Save:
                    g.DrawLines(p, new[] { new PointF(3.2f * s, 8.2f * s), new PointF(6.5f * s, 11.6f * s), new PointF(12.8f * s, 4.4f * s) });
                    break;

                case UiIcon.Pdf:
                    DrawRoundRect(g, p, 3 * s, 1.8f * s, 10 * s, 12.4f * s, 1.5f * s);
                    g.DrawLine(p, 5.5f * s, 8.2f * s, 10.5f * s, 8.2f * s);
                    g.DrawLine(p, 5.5f * s, 11.0f * s, 9.5f * s, 11.0f * s);
                    break;

                case UiIcon.ChevronDown:
                    g.DrawLines(p, new[] { new PointF(4.0f * s, 6.2f * s), new PointF(8.0f * s, 10.2f * s), new PointF(12.0f * s, 6.2f * s) });
                    break;

                case UiIcon.Edit:
                    g.DrawPolygon(p, new[]
                    {
                        new PointF(10.8f * s, 2.4f * s),
                        new PointF(13.6f * s, 5.2f * s),
                        new PointF(5.8f * s, 13.0f * s),
                        new PointF(2.6f * s, 13.4f * s),
                        new PointF(3.0f * s, 10.2f * s)
                    });
                    g.DrawLine(p, 9.0f * s, 4.2f * s, 11.8f * s, 7.0f * s);
                    break;
            }
        }

        private static void DrawRoundRect(Graphics g, Pen p, float x, float y, float w, float h, float r)
        {
            float d = r * 2f;
            using (var path = new GraphicsPath())
            {
                path.AddArc(x, y, d, d, 180, 90);
                path.AddArc(x + w - d, y, d, d, 270, 90);
                path.AddArc(x + w - d, y + h - d, d, d, 0, 90);
                path.AddArc(x, y + h - d, d, d, 90, 90);
                path.CloseFigure();
                g.DrawPath(p, path);
            }
        }
    }
}
