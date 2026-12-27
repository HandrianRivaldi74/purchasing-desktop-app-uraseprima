using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Text;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;

namespace PurchasingUP.Core
{
    public static class UiTheme
    {
        // Palet Warna Standar PT. Urase Prima
        public static readonly Color NavyDark = ColorTranslator.FromHtml("#1A2B4C");
        public static readonly Color NavyHover = ColorTranslator.FromHtml("#243B66");
        public static readonly Color NavyActive = ColorTranslator.FromHtml("#2A4759");
        public static readonly Color Slate = ColorTranslator.FromHtml("#2A4759");
        public static readonly Color Emerald = ColorTranslator.FromHtml("#1B7A4C");
        public static readonly Color EmeraldHover = ColorTranslator.FromHtml("#15623C");
        public static readonly Color EmeraldSoft = ColorTranslator.FromHtml("#E6F4EC");

        public static readonly Color Canvas = ColorTranslator.FromHtml("#F4F7FA");
        public static readonly Color CardBg = ColorTranslator.FromHtml("#FFFFFF");
        public static readonly Color Border = ColorTranslator.FromHtml("#E2E8F0");
        public static readonly Color RowAlt = ColorTranslator.FromHtml("#F8FAFC");
        public static readonly Color RowSelect = ColorTranslator.FromHtml("#E0F2FE");

        public static readonly Color TextPrimary = ColorTranslator.FromHtml("#0F172A");
        public static readonly Color TextSecondary = ColorTranslator.FromHtml("#475569");
        public static readonly Color TextMuted = ColorTranslator.FromHtml("#64748B");

        public static readonly Color Danger = ColorTranslator.FromHtml("#DC2626");
        public static readonly Color DangerSoft = ColorTranslator.FromHtml("#FEE2E2");
        public static readonly Color Warning = ColorTranslator.FromHtml("#D97706");
        public static readonly Color WarningSoft = ColorTranslator.FromHtml("#FEF3C7");
        public static readonly Color Info = ColorTranslator.FromHtml("#2563EB");
        public static readonly Color InfoSoft = ColorTranslator.FromHtml("#DBEAFE");
        public static readonly Color Indigo = ColorTranslator.FromHtml("#4F46E5");

        // Sistem Tipografi Modern (Windows 11 Fluent + Industrial Precision dengan fallback aman Windows 10)
        private static readonly HashSet<string> InstalledFonts = LoadInstalledFonts();

        public static readonly string DisplayFontFamily = PickFont("Bahnschrift SemiBold", "Bahnschrift", "Segoe UI Variable Display Semib", "Segoe UI Semibold", "Segoe UI");
        public static readonly string UiFontFamily = PickFont("Segoe UI Variable Text", "Segoe UI");
        public static readonly string UiSemiBoldFamily = PickFont("Segoe UI Variable Text Semibold", "Segoe UI Semibold", "Segoe UI");
        public static readonly string MonoFontFamily = PickFont("Cascadia Mono", "Consolas", "Courier New");

        public static readonly Font FontBrand = CreateFont(DisplayFontFamily, 14.5f, FontStyle.Regular);
        public static readonly Font FontPageTitle = CreateFont(DisplayFontFamily, 15.5f, FontStyle.Regular);
        public static readonly Font FontCardTitle = CreateFont(DisplayFontFamily, 11f, FontStyle.Regular);
        public static readonly Font FontKpiValue = CreateFont(DisplayFontFamily, 23f, FontStyle.Regular);
        public static readonly Font FontBody = CreateFont(UiFontFamily, 9.5f, FontStyle.Regular);
        public static readonly Font FontBodyBold = CreateFont(UiSemiBoldFamily, 9.5f, FontStyle.Bold);
        public static readonly Font FontSmall = CreateFont(UiFontFamily, 8.5f, FontStyle.Regular);
        public static readonly Font FontSmallBold = CreateFont(UiSemiBoldFamily, 8.5f, FontStyle.Bold);
        public static readonly Font FontMicroBold = CreateFont(UiSemiBoldFamily, 7.5f, FontStyle.Bold);
        public static readonly Font FontMono = CreateFont(MonoFontFamily, 8.5f, FontStyle.Regular);

        private static HashSet<string> LoadInstalledFonts()
        {
            try
            {
                using (var fc = new InstalledFontCollection())
                {
                    return new HashSet<string>(fc.Families.Select(f => f.Name), StringComparer.OrdinalIgnoreCase);
                }
            }
            catch
            {
                return new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            }
        }

        public static string PickFont(params string[] candidates)
        {
            foreach (var name in candidates)
            {
                if (InstalledFonts.Contains(name))
                    return name;
            }
            return "Segoe UI";
        }

        public static Font CreateFont(string family, float size, FontStyle style = FontStyle.Regular)
        {
            try
            {
                // Bahnschrift SemiBold / Segoe UI Semibold sudah memiliki bobot bawaan sehingga Regular tampil paling tajam
                if (family.IndexOf("Semibold", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    family.IndexOf("Semib", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return new Font(family, size, FontStyle.Regular);
                }
                return new Font(family, size, style);
            }
            catch
            {
                return new Font("Segoe UI", size, style);
            }
        }

        public static Color GetGudangColor(string kodeGudang)
        {
            switch ((kodeGudang ?? string.Empty).Trim().ToUpperInvariant())
            {
                case "OBAT": return Emerald;
                case "ENG": return Warning;
                case "WH": return Indigo;
                default: return Slate;
            }
        }

        public static void StyleDataGridView(DataGridView dgv)
        {
            if (dgv == null) return;

            EnableDoubleBuffering(dgv);

            dgv.BorderStyle = BorderStyle.None;
            dgv.BackgroundColor = CardBg;
            dgv.GridColor = Border;
            dgv.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            dgv.EnableHeadersVisualStyles = false;
            dgv.RowHeadersVisible = false;
            dgv.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgv.MultiSelect = false;
            dgv.ReadOnly = true;
            dgv.AllowUserToAddRows = false;
            dgv.AllowUserToDeleteRows = false;
            dgv.AllowUserToResizeRows = false;
            dgv.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            dgv.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
            dgv.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            dgv.ColumnHeadersHeight = 38;
            dgv.RowTemplate.Height = 34;

            dgv.ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
            {
                BackColor = NavyDark,
                ForeColor = Color.White,
                SelectionBackColor = NavyDark,
                SelectionForeColor = Color.White,
                Font = FontSmallBold,
                Alignment = DataGridViewContentAlignment.MiddleLeft,
                Padding = new Padding(10, 0, 10, 0)
            };

            dgv.DefaultCellStyle = new DataGridViewCellStyle
            {
                BackColor = CardBg,
                ForeColor = TextPrimary,
                Font = FontBody,
                SelectionBackColor = RowSelect,
                SelectionForeColor = NavyDark,
                Padding = new Padding(8, 4, 8, 4)
            };

            dgv.AlternatingRowsDefaultCellStyle = new DataGridViewCellStyle
            {
                BackColor = RowAlt,
                ForeColor = TextPrimary,
                SelectionBackColor = RowSelect,
                SelectionForeColor = NavyDark
            };
        }

        public static void EnableDoubleBuffering(Control control)
        {
            if (control == null) return;
            try
            {
                var prop = typeof(Control).GetProperty("DoubleBuffered", BindingFlags.Instance | BindingFlags.NonPublic);
                prop?.SetValue(control, true, null);
            }
            catch
            {
                // Abaikan bila gagal
            }
        }

        public static Image LoadBrandLogo(bool whiteVariant = true)
        {
            string fileName = whiteVariant ? "logo_urase_white.png" : "logo_urase_black.png";
            string asmDir = Path.GetDirectoryName(typeof(UiTheme).Assembly.Location) ?? AppDomain.CurrentDomain.BaseDirectory;
            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            string[] candidates =
            {
                Path.Combine(asmDir, "Assets", fileName),
                Path.Combine(baseDir, "Assets", fileName),
                Path.Combine(asmDir, "..", "..", "Assets", fileName),
                Path.Combine(baseDir, "..", "..", "Assets", fileName)
            };

            foreach (var p in candidates)
            {
                var full = Path.GetFullPath(p);
                if (File.Exists(full))
                {
                    try
                    {
                        using (var fs = new FileStream(full, FileMode.Open, FileAccess.Read))
                        using (var img = Image.FromStream(fs))
                        {
                            return new Bitmap(img);
                        }
                    }
                    catch
                    {
                        return null;
                    }
                }
            }
            return null;
        }

        public static Panel CreateCardPanel()
        {
            var panel = new Panel
            {
                BackColor = CardBg,
                Padding = new Padding(16)
            };
            panel.Paint += (s, e) =>
            {
                using (var pen = new Pen(Border, 1))
                {
                    e.Graphics.DrawRectangle(pen, 0, 0, panel.Width - 1, panel.Height - 1);
                }
            };
            return panel;
        }
    }
}
