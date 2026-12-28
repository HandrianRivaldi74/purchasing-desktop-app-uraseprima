using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Windows.Forms;
using Guna.UI2.WinForms;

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
        public static readonly Color Border = ColorTranslator.FromHtml("#DCE4EE");
        public static readonly Color InputBorder = ColorTranslator.FromHtml("#CBD5E1");
        public static readonly Color InputReadOnlyBg = ColorTranslator.FromHtml("#F8FAFC");
        public static readonly Color PlaceholderColor = ColorTranslator.FromHtml("#94A3B8");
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

        private static Icon _cachedAppIcon;

        public static Icon AppIcon
        {
            get
            {
                if (_cachedAppIcon != null) return _cachedAppIcon;
                try
                {
                    string asmDir = Path.GetDirectoryName(typeof(UiTheme).Assembly.Location) ?? AppDomain.CurrentDomain.BaseDirectory;
                    string[] candidates =
                    {
                        Path.Combine(asmDir, "Assets", "app_icon.ico"),
                        Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Assets", "app_icon.ico"),
                        Path.Combine(asmDir, "..", "..", "Assets", "app_icon.ico")
                    };
                    foreach (var p in candidates)
                    {
                        var full = Path.GetFullPath(p);
                        if (File.Exists(full))
                        {
                            _cachedAppIcon = new Icon(full);
                            return _cachedAppIcon;
                        }
                    }
                    _cachedAppIcon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
                }
                catch { }
                return _cachedAppIcon;
            }
        }

        public static void ApplyFormIcon(Form form)
        {
            if (form == null) return;
            try
            {
                if (AppIcon != null) form.Icon = AppIcon;
            }
            catch { }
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
            EnableDoubleBuffering(panel);
            panel.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                var rect = new Rectangle(0, 0, Math.Max(1, panel.Width - 1), Math.Max(1, panel.Height - 1));
                using (var path = CreateRoundedRectPath(rect, 8))
                using (var pen = new Pen(Border, 1f))
                {
                    e.Graphics.DrawPath(pen, path);
                }
            };
            panel.Resize += (s, e) => panel.Invalidate();
            return panel;
        }

        private static GraphicsPath CreateRoundedRectPath(Rectangle bounds, int radius)
        {
            int d = radius * 2;
            var path = new GraphicsPath();
            if (bounds.Width <= d || bounds.Height <= d)
            {
                path.AddRectangle(bounds);
                return path;
            }
            path.AddArc(bounds.X, bounds.Y, d, d, 180, 90);
            path.AddArc(bounds.Right - d, bounds.Y, d, d, 270, 90);
            path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
            path.AddArc(bounds.X, bounds.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        public static Panel CreateDialogHeader(string title, string subtitle = null)
        {
            var pnl = new Panel
            {
                Dock = DockStyle.Top,
                Height = 56,
                BackColor = NavyDark,
                Padding = new Padding(20, 0, 20, 0)
            };

            var lblTitle = new Label
            {
                Text = title,
                Font = FontPageTitle,
                ForeColor = Color.White,
                AutoSize = true,
                Location = new Point(20, 14),
                UseMnemonic = false
            };
            pnl.Controls.Add(lblTitle);

            if (!string.IsNullOrWhiteSpace(subtitle))
            {
                var lblSub = new Label
                {
                    Text = subtitle,
                    Font = FontSmall,
                    ForeColor = ColorTranslator.FromHtml("#94A3B8"),
                    AutoSize = false,
                    Width = 240,
                    Dock = DockStyle.Right,
                    TextAlign = ContentAlignment.MiddleRight,
                    Padding = new Padding(0, 0, 2, 3),
                    UseMnemonic = false
                };
                pnl.Controls.Add(lblSub);
            }

            var accent = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 3,
                BackColor = Emerald
            };
            pnl.Controls.Add(accent);
            return pnl;
        }

        public static Label CreateFieldLabel(string text, int x, int y)
        {
            return new Label
            {
                Text = text,
                Font = FontSmallBold,
                ForeColor = TextSecondary,
                AutoSize = true,
                Location = new Point(x, y),
                UseMnemonic = false
            };
        }

        public static Guna2TextBox CreateTextBox(int x, int y, int width, string placeholder = "", bool readOnly = false, bool mono = false)
        {
            return new Guna2TextBox
            {
                AutoScaleMode = AutoScaleMode.None,
                Font = mono ? FontMono : FontBody,
                ForeColor = TextPrimary,
                PlaceholderForeColor = PlaceholderColor,
                FillColor = readOnly ? InputReadOnlyBg : Color.White,
                Location = new Point(x, y),
                Size = new Size(width, 34),
                BorderRadius = 6,
                BorderThickness = 1,
                BorderColor = InputBorder,
                HoverState = { BorderColor = ColorTranslator.FromHtml("#94A3B8") },
                FocusedState = { BorderColor = NavyDark },
                PlaceholderText = placeholder,
                ReadOnly = readOnly
            };
        }

        public static Guna2ComboBox CreateComboBox(int x, int y, int width, bool editable = false, bool smallFont = false)
        {
            var cmb = new Guna2ComboBox
            {
                Location = new Point(x, y),
                Size = new Size(width, 34),
                BorderRadius = 6,
                BorderThickness = 1,
                BorderColor = InputBorder,
                FillColor = Color.White,
                ForeColor = TextPrimary,
                FocusedColor = NavyDark,
                FocusedState = { BorderColor = NavyDark },
                HoverState = { BorderColor = ColorTranslator.FromHtml("#94A3B8") },
                ItemsAppearance =
                {
                    BackColor = Color.White,
                    ForeColor = TextPrimary,
                    SelectedBackColor = RowSelect,
                    SelectedForeColor = NavyDark
                },
                ItemHeight = 28,
                DropDownStyle = editable ? ComboBoxStyle.DropDown : ComboBoxStyle.DropDownList,
                Font = smallFont ? FontSmall : FontBody
            };
            if (editable)
            {
                cmb.AutoCompleteSource = AutoCompleteSource.ListItems;
                cmb.AutoCompleteMode = AutoCompleteMode.SuggestAppend;
            }
            AttachAutoDropDownWidth(cmb);
            return cmb;
        }

        private static readonly ConditionalWeakTable<Guna2ComboBox, object> AutoDropDownBound = new ConditionalWeakTable<Guna2ComboBox, object>();

        public static void AttachAutoDropDownWidth(Guna2ComboBox cb)
        {
            if (cb == null || AutoDropDownBound.TryGetValue(cb, out _)) return;
            AutoDropDownBound.Add(cb, new object());
            cb.DropDown += (s, e) =>
            {
                try
                {
                    int maxW = Math.Max(cb.Width, 140);
                    foreach (var item in cb.Items)
                    {
                        string text = cb.GetItemText(item) ?? string.Empty;
                        int w = TextRenderer.MeasureText(text, cb.Font).Width + 56;
                        if (w > maxW) maxW = w;
                    }
                    cb.DropDownWidth = Math.Min(maxW, 440);
                }
                catch { }
            };
        }

        public static Guna2DateTimePicker CreateDatePicker(int x, int y, int width, DateTime value, bool smallFont = false)
        {
            return new Guna2DateTimePicker
            {
                Location = new Point(x, y),
                Size = new Size(width, 34),
                BorderRadius = 6,
                BorderThickness = 1,
                BorderColor = InputBorder,
                FillColor = Color.White,
                ForeColor = TextPrimary,
                CheckedState = { FillColor = Color.White, BorderColor = InputBorder, ForeColor = TextPrimary },
                HoverState = { FillColor = Color.White, BorderColor = NavyDark, ForeColor = TextPrimary },
                FocusedColor = NavyDark,
                Font = smallFont ? FontSmall : FontBody,
                Format = DateTimePickerFormat.Short,
                Value = value,
                Checked = true
            };
        }

        public static Guna2TextBox CreateSearchBox(int x, int y, int width, string placeholder, Action<string> onSearch, int debounceMs = 260, bool smallFont = true)
        {
            var tb = new Guna2TextBox
            {
                AutoScaleMode = AutoScaleMode.None,
                Font = smallFont ? FontSmall : FontBody,
                ForeColor = TextPrimary,
                PlaceholderForeColor = PlaceholderColor,
                FillColor = Color.White,
                Location = new Point(x, y),
                Size = new Size(width, 34),
                BorderRadius = 6,
                BorderThickness = 1,
                BorderColor = InputBorder,
                HoverState = { BorderColor = ColorTranslator.FromHtml("#94A3B8") },
                FocusedState = { BorderColor = NavyDark },
                PlaceholderText = placeholder,
                IconLeft = UiIcons.Get(UiIcon.Search, PlaceholderColor, 15),
                IconLeftSize = new Size(15, 15),
                IconLeftOffset = new Point(4, 0),
                IconRightSize = new Size(14, 14),
                IconRightOffset = new Point(4, 0),
                IconRightCursor = Cursors.Hand
            };

            var timer = new Timer { Interval = Math.Max(80, debounceMs) };
            bool suppressTextChanged = false;

            timer.Tick += (s, e) =>
            {
                timer.Stop();
                onSearch?.Invoke(tb.Text.Trim());
            };

            tb.TextChanged += (s, e) =>
            {
                bool hasText = !string.IsNullOrEmpty(tb.Text);
                tb.IconRight = hasText ? UiIcons.Get(UiIcon.Clear, TextMuted, 14) : null;
                if (suppressTextChanged) return;
                timer.Stop();
                timer.Start();
            };

            tb.IconRightClick += (s, e) =>
            {
                if (string.IsNullOrEmpty(tb.Text)) return;
                timer.Stop();
                suppressTextChanged = true;
                tb.Text = string.Empty;
                suppressTextChanged = false;
                tb.IconRight = null;
                onSearch?.Invoke(string.Empty);
                tb.Focus();
            };

            tb.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.SuppressKeyPress = true;
                    timer.Stop();
                    onSearch?.Invoke(tb.Text.Trim());
                }
                else if (e.KeyCode == Keys.Escape && !string.IsNullOrEmpty(tb.Text))
                {
                    e.SuppressKeyPress = true;
                    timer.Stop();
                    suppressTextChanged = true;
                    tb.Text = string.Empty;
                    suppressTextChanged = false;
                    tb.IconRight = null;
                    onSearch?.Invoke(string.Empty);
                }
            };

            tb.Disposed += (s, e) => timer.Dispose();
            return tb;
        }

        public static Guna2Button CreatePrimaryButton(string text, int width, int height = 36, UiIcon? icon = null)
        {
            var btn = new Guna2Button
            {
                Text = text,
                Size = new Size(width, height),
                BorderRadius = 6,
                FillColor = Emerald,
                HoverState = { FillColor = EmeraldHover },
                ForeColor = Color.White,
                Font = FontSmallBold,
                Cursor = Cursors.Hand
            };
            ApplyButtonIcon(btn, icon, Color.White);
            return btn;
        }

        public static Guna2Button CreateSecondaryButton(string text, int width, int height = 36, UiIcon? icon = null)
        {
            var btn = new Guna2Button
            {
                Text = text,
                Size = new Size(width, height),
                BorderRadius = 6,
                FillColor = NavyDark,
                HoverState = { FillColor = NavyHover },
                ForeColor = Color.White,
                Font = FontSmallBold,
                Cursor = Cursors.Hand
            };
            ApplyButtonIcon(btn, icon, Color.White);
            return btn;
        }

        public static Guna2Button CreateGhostButton(string text, int width, int height = 36, UiIcon? icon = null)
        {
            var btn = new Guna2Button
            {
                Text = text,
                Size = new Size(width, height),
                BorderRadius = 6,
                FillColor = Color.White,
                BorderColor = InputBorder,
                BorderThickness = 1,
                ForeColor = TextSecondary,
                HoverState = { FillColor = RowAlt, BorderColor = ColorTranslator.FromHtml("#94A3B8"), ForeColor = TextPrimary },
                Font = FontSmallBold,
                Cursor = Cursors.Hand
            };
            ApplyButtonIcon(btn, icon, TextSecondary);
            return btn;
        }

        public static Guna2Button CreateDangerSoftButton(string text, int width, int height = 30, UiIcon? icon = null)
        {
            var btn = new Guna2Button
            {
                Text = text,
                Size = new Size(width, height),
                BorderRadius = 6,
                FillColor = ColorTranslator.FromHtml("#FEF2F2"),
                BorderColor = ColorTranslator.FromHtml("#FECACA"),
                BorderThickness = 1,
                ForeColor = Danger,
                HoverState = { FillColor = DangerSoft, BorderColor = Danger },
                DisabledState = { FillColor = RowAlt, BorderColor = Border, ForeColor = PlaceholderColor },
                Font = FontSmallBold,
                Cursor = Cursors.Hand
            };
            ApplyButtonIcon(btn, icon, Danger);
            return btn;
        }

        private static void ApplyButtonIcon(Guna2Button btn, UiIcon? icon, Color color)
        {
            if (!icon.HasValue) return;
            btn.Image = UiIcons.Get(icon.Value, color, 15);
            btn.ImageSize = new Size(15, 15);
            btn.ImageOffset = new Point(-2, 0);
            btn.TextOffset = new Point(2, 0);
        }

        public static void AttachComboTextPicker(Guna2TextBox tb, IList<string> items, Action<string> onSelected = null, string emptyHint = "Belum ada data — ketik langsung untuk menambah")
        {
            AttachComboTextPicker(tb, () => items, onSelected, emptyHint);
        }

        public static void AttachComboTextPicker(Guna2TextBox tb, Func<IList<string>> getItems, Action<string> onSelected = null, string emptyHint = "Belum ada data — ketik langsung untuk menambah")
        {
            if (tb == null) return;

            var initial = getItems?.Invoke();
            RefreshComboTextPickerSource(tb, initial);

            tb.IconRight = UiIcons.Get(UiIcon.ChevronDown, TextMuted, 14);
            tb.IconRightSize = new Size(14, 14);
            tb.IconRightOffset = new Point(4, 0);
            tb.IconRightCursor = Cursors.Hand;

            tb.IconRightClick += (s, e) =>
            {
                var currentItems = getItems?.Invoke();
                var menu = new ContextMenuStrip
                {
                    Font = FontBody,
                    BackColor = Color.White,
                    ShowImageMargin = false,
                    MaximumSize = new Size(Math.Max(200, tb.Width + 40), 280)
                };

                string kw = (tb.Text ?? string.Empty).Trim();
                int added = 0;
                if (currentItems != null)
                {
                    foreach (var it in currentItems)
                    {
                        if (string.IsNullOrWhiteSpace(it)) continue;
                        if (!string.IsNullOrEmpty(kw) && it.IndexOf(kw, StringComparison.OrdinalIgnoreCase) < 0)
                            continue;

                        string val = it.Trim();
                        var mi = new ToolStripMenuItem(val) { ForeColor = TextPrimary };
                        mi.Click += (ms, me) =>
                        {
                            tb.Text = val;
                            tb.SelectionStart = val.Length;
                            onSelected?.Invoke(val);
                        };
                        menu.Items.Add(mi);
                        added++;
                        if (added >= 30) break;
                    }
                }

                // Jika filter teks tidak cocok dengan daftar, tampilkan semua agar user tetap bisa pilih
                if (added == 0 && currentItems != null && currentItems.Count > 0 && !string.IsNullOrEmpty(kw))
                {
                    foreach (var it in currentItems)
                    {
                        if (string.IsNullOrWhiteSpace(it)) continue;
                        string val = it.Trim();
                        var mi = new ToolStripMenuItem(val) { ForeColor = TextPrimary };
                        mi.Click += (ms, me) =>
                        {
                            tb.Text = val;
                            tb.SelectionStart = val.Length;
                            onSelected?.Invoke(val);
                        };
                        menu.Items.Add(mi);
                        added++;
                        if (added >= 30) break;
                    }
                }

                if (added == 0)
                {
                    var emptyItem = new ToolStripMenuItem(emptyHint) { Enabled = false, ForeColor = TextMuted };
                    menu.Items.Add(emptyItem);
                }

                menu.Show(tb, new Point(0, tb.Height + 2));
            };
        }

        public static void RefreshComboTextPickerSource(Guna2TextBox tb, IList<string> items)
        {
            if (tb == null) return;
            var autoSrc = new AutoCompleteStringCollection();
            if (items != null)
            {
                foreach (var it in items)
                    if (!string.IsNullOrWhiteSpace(it)) autoSrc.Add(it.Trim());
            }
            tb.AutoCompleteMode = AutoCompleteMode.SuggestAppend;
            tb.AutoCompleteSource = AutoCompleteSource.CustomSource;
            tb.AutoCompleteCustomSource = autoSrc;
        }

        public static void AttachEmptyState(DataGridView dgv, Func<string> messageProvider)
        {
            if (dgv == null || messageProvider == null) return;
            dgv.Paint += (s, e) =>
            {
                if (dgv.Rows.Count > 0) return;
                string msg = messageProvider();
                if (string.IsNullOrEmpty(msg)) return;
                var rect = new Rectangle(
                    16,
                    dgv.ColumnHeadersHeight + 12,
                    Math.Max(10, dgv.ClientSize.Width - 32),
                    Math.Max(28, dgv.ClientSize.Height - dgv.ColumnHeadersHeight - 24));
                TextRenderer.DrawText(
                    e.Graphics,
                    msg,
                    FontBody,
                    rect,
                    TextMuted,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak);
            };
        }

        public static void PolishInputControls(Control root)
        {
            if (root == null) return;
            foreach (Control ctrl in root.Controls)
            {
                if (ctrl is Guna2TextBox tb)
                {
                    tb.ForeColor = TextPrimary;
                    tb.PlaceholderForeColor = PlaceholderColor;
                    tb.BorderColor = InputBorder;
                    tb.FocusedState.BorderColor = NavyDark;
                    if (tb.ReadOnly) tb.FillColor = InputReadOnlyBg;
                }
                else if (ctrl is Guna2ComboBox cb)
                {
                    cb.ForeColor = TextPrimary;
                    cb.BorderColor = InputBorder;
                    cb.FocusedColor = NavyDark;
                    cb.ItemHeight = 28;
                    cb.ItemsAppearance.BackColor = Color.White;
                    cb.ItemsAppearance.ForeColor = TextPrimary;
                    cb.ItemsAppearance.SelectedBackColor = RowSelect;
                    cb.ItemsAppearance.SelectedForeColor = NavyDark;
                    AttachAutoDropDownWidth(cb);
                }
                if (ctrl.HasChildren)
                    PolishInputControls(ctrl);
            }
        }
    }
}
