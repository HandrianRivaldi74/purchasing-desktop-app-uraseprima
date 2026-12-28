using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Guna.UI2.WinForms;
using PurchasingUP.Core;
using PurchasingUP.Modules;

namespace PurchasingUP.Forms
{
    public class FrmMain : Form
    {
        public bool ReloginRequested { get; private set; }

        private Panel _pnlSidebar;
        private Panel _pnlContentHost;
        private Label _lblPageTitle;
        private Label _lblUserName;
        private Label _lblUserRole;

        private readonly List<Guna2Button> _navButtons = new List<Guna2Button>();
        private Guna2Button _btnNavDashboard;
        private Guna2Button _btnNavSupplier;
        private Guna2Button _btnNavGudang;
        private Guna2Button _btnNavUser;
        private Guna2Button _btnNavAudit;

        public FrmMain()
        {
            InitializeUi();
            ApplyRolePermissions();
            LoadModule("DASHBOARD");
        }

        private void InitializeUi()
        {
            AutoScaleMode = AutoScaleMode.None;
            Text = "Purchasing — PT. Urase Prima";
            StartPosition = FormStartPosition.CenterScreen;
            Size = new Size(1280, 760);
            MinimumSize = new Size(1060, 640);
            BackColor = UiTheme.Canvas;
            Font = UiTheme.FontBody;
            UiTheme.ApplyFormIcon(this);

            // 1. Sidebar ramping & bersih (218px)
            _pnlSidebar = new Panel
            {
                Dock = DockStyle.Left,
                Width = 218,
                BackColor = UiTheme.NavyDark
            };
            Controls.Add(_pnlSidebar);

            // Brand header
            var pnlBrand = new Panel
            {
                Dock = DockStyle.Top,
                Height = 76,
                BackColor = ColorTranslator.FromHtml("#14223D")
            };

            var logoImg = UiTheme.LoadBrandLogo(whiteVariant: true);
            if (logoImg != null)
            {
                var picBrand = new PictureBox
                {
                    Image = logoImg,
                    SizeMode = PictureBoxSizeMode.Zoom,
                    Location = new Point(18, 16),
                    Size = new Size(140, 42),
                    BackColor = Color.Transparent
                };
                pnlBrand.Controls.Add(picBrand);
            }
            else
            {
                var lblBrand = new Label
                {
                    Text = "PURCHASING",
                    Font = UiTheme.FontBrand,
                    ForeColor = Color.White,
                    AutoSize = true,
                    Location = new Point(18, 24),
                    UseMnemonic = false
                };
                pnlBrand.Controls.Add(lblBrand);
            }
            _pnlSidebar.Controls.Add(pnlBrand);

            // Footer sidebar (Koneksi & Keluar)
            var pnlSidebarBottom = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 90,
                BackColor = ColorTranslator.FromHtml("#14223D")
            };

            var btnDb = new Guna2Button
            {
                Text = "Koneksi DB",
                Location = new Point(14, 10),
                Size = new Size(190, 32),
                BorderRadius = 6,
                FillColor = UiTheme.Slate,
                HoverState = { FillColor = UiTheme.NavyHover },
                ForeColor = Color.White,
                Font = UiTheme.FontSmallBold,
                Image = UiIcons.Get(UiIcon.Database, Color.White, 15),
                ImageSize = new Size(15, 15),
                ImageOffset = new Point(-2, 0),
                TextOffset = new Point(2, 0),
                Cursor = Cursors.Hand
            };
            btnDb.Click += (s, e) => OpenDbConfig();

            var btnLogout = new Guna2Button
            {
                Text = "Keluar",
                Location = new Point(14, 48),
                Size = new Size(190, 32),
                BorderRadius = 6,
                FillColor = ColorTranslator.FromHtml("#991B1B"),
                HoverState = { FillColor = UiTheme.Danger },
                ForeColor = Color.White,
                Font = UiTheme.FontSmallBold,
                Image = UiIcons.Get(UiIcon.Logout, Color.White, 15),
                ImageSize = new Size(15, 15),
                ImageOffset = new Point(-2, 0),
                TextOffset = new Point(2, 0),
                Cursor = Cursors.Hand
            };
            btnLogout.Click += BtnLogout_Click;

            pnlSidebarBottom.Controls.Add(btnDb);
            pnlSidebarBottom.Controls.Add(btnLogout);
            _pnlSidebar.Controls.Add(pnlSidebarBottom);

            // Daftar menu ringkas & user-friendly
            var pnlNavList = new Panel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true
            };
            _pnlSidebar.Controls.Add(pnlNavList);
            pnlNavList.BringToFront();

            int y = 14;
            _btnNavDashboard = AddNavButton(pnlNavList, "Dashboard", "DASHBOARD", UiIcon.Dashboard, ref y);

            y += 10;
            y = AddSectionLabel(pnlNavList, "TRANSAKSI", y);
            AddNavButton(pnlNavList, "Pengajuan (PP)", "PP", UiIcon.Pengajuan, ref y);
            AddNavButton(pnlNavList, "Order Pembelian", "OP", UiIcon.Order, ref y);
            AddNavButton(pnlNavList, "Terima Barang", "BTB", UiIcon.TerimaBarang, ref y);
            AddNavButton(pnlNavList, "Keluar Barang", "BKB", UiIcon.KeluarBarang, ref y);
            AddNavButton(pnlNavList, "Export & Laporan", "EXPORT", UiIcon.ExportLaporan, ref y);

            y += 10;
            y = AddSectionLabel(pnlNavList, "DATA & SISTEM", y);
            AddNavButton(pnlNavList, "Barang", "BARANG", UiIcon.Barang, ref y);
            _btnNavSupplier = AddNavButton(pnlNavList, "Supplier", "SUPPLIER", UiIcon.Supplier, ref y);
            _btnNavGudang = AddNavButton(pnlNavList, "Gudang", "GUDANG", UiIcon.Gudang, ref y);
            _btnNavUser = AddNavButton(pnlNavList, "Pengguna", "USER", UiIcon.Pengguna, ref y);
            _btnNavAudit = AddNavButton(pnlNavList, "Riwayat", "AUDIT", UiIcon.Riwayat, ref y);

            // 2. Area Konten Kanan
            var pnlMainRight = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = UiTheme.Canvas
            };
            Controls.Add(pnlMainRight);
            pnlMainRight.BringToFront();

            // Top Header ramping (54px) — judul singkat + info user ringkas
            var pnlTopBar = new Panel
            {
                Dock = DockStyle.Top,
                Height = 54,
                BackColor = UiTheme.CardBg,
                Padding = new Padding(22, 0, 22, 0)
            };
            pnlTopBar.Paint += (s, e) =>
            {
                using (var pen = new Pen(UiTheme.Border, 1))
                    e.Graphics.DrawLine(pen, 0, pnlTopBar.Height - 1, pnlTopBar.Width, pnlTopBar.Height - 1);
            };

            _lblPageTitle = new Label
            {
                Text = "Dashboard",
                Font = UiTheme.FontPageTitle,
                ForeColor = UiTheme.NavyDark,
                AutoSize = true,
                Location = new Point(22, 13),
                UseMnemonic = false
            };

            var flwUser = new FlowLayoutPanel
            {
                Dock = DockStyle.Right,
                AutoSize = true,
                FlowDirection = FlowDirection.RightToLeft,
                WrapContents = false,
                BackColor = Color.Transparent,
                Padding = new Padding(0, 14, 0, 0)
            };

            _lblUserRole = new Label
            {
                Text = UserSession.Role,
                Font = UiTheme.FontMicroBold,
                ForeColor = UiTheme.Emerald,
                BackColor = UiTheme.EmeraldSoft,
                AutoSize = true,
                Padding = new Padding(8, 3, 8, 3),
                Margin = new Padding(8, 1, 0, 0),
                UseMnemonic = false
            };

            _lblUserName = new Label
            {
                Text = UserSession.NamaLengkap,
                Font = UiTheme.FontBodyBold,
                ForeColor = UiTheme.TextPrimary,
                AutoSize = true,
                Padding = new Padding(0, 3, 0, 0),
                UseMnemonic = false
            };

            flwUser.Controls.Add(_lblUserRole);
            flwUser.Controls.Add(_lblUserName);

            pnlTopBar.Controls.Add(_lblPageTitle);
            pnlTopBar.Controls.Add(flwUser);
            pnlMainRight.Controls.Add(pnlTopBar);

            // Content Host
            _pnlContentHost = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = UiTheme.Canvas,
                Padding = new Padding(18)
            };
            pnlMainRight.Controls.Add(_pnlContentHost);
            _pnlContentHost.BringToFront();
        }

        private int AddSectionLabel(Control parent, string text, int y)
        {
            var lbl = new Label
            {
                Text = text,
                Font = UiTheme.FontMicroBold,
                ForeColor = ColorTranslator.FromHtml("#64748B"),
                AutoSize = true,
                Location = new Point(16, y),
                UseMnemonic = false
            };
            parent.Controls.Add(lbl);
            return y + 22;
        }

        private Guna2Button AddNavButton(Control parent, string text, string moduleKey, UiIcon icon, ref int y)
        {
            var btn = new Guna2Button
            {
                Text = text.Replace("&", "&&"),
                Tag = Tuple.Create(moduleKey, icon),
                Location = new Point(10, y),
                Size = new Size(198, 36),
                BorderRadius = 6,
                FillColor = Color.Transparent,
                HoverState = { FillColor = UiTheme.NavyHover },
                ForeColor = ColorTranslator.FromHtml("#E2E8F0"),
                Font = UiTheme.FontBody,
                TextAlign = HorizontalAlignment.Left,
                ImageAlign = HorizontalAlignment.Left,
                Image = UiIcons.Get(icon, ColorTranslator.FromHtml("#94A3B8"), 16),
                ImageSize = new Size(16, 16),
                ImageOffset = new Point(4, 0),
                TextOffset = new Point(8, 0),
                Cursor = Cursors.Hand
            };
            btn.Click += (s, e) => LoadModule(moduleKey);
            parent.Controls.Add(btn);
            _navButtons.Add(btn);
            y += 40;
            return btn;
        }

        private void ApplyRolePermissions()
        {
            _btnNavGudang.Visible = UserSession.CanManageGudangConfig;
            _btnNavUser.Visible = UserSession.CanManageUsers;
            _btnNavAudit.Visible = UserSession.CanViewAuditLog;
        }

        public void LoadModule(string moduleKey)
        {
            foreach (var btn in _navButtons)
            {
                var meta = btn.Tag as Tuple<string, UiIcon>;
                string btnKey = meta != null ? meta.Item1 : btn.Tag?.ToString();
                bool active = string.Equals(btnKey, moduleKey, StringComparison.OrdinalIgnoreCase);
                btn.FillColor = active ? UiTheme.Emerald : Color.Transparent;
                btn.ForeColor = active ? Color.White : ColorTranslator.FromHtml("#E2E8F0");
                btn.Font = active ? UiTheme.FontBodyBold : UiTheme.FontBody;
                if (meta != null)
                {
                    btn.Image = UiIcons.Get(meta.Item2, active ? Color.White : ColorTranslator.FromHtml("#94A3B8"), 16);
                }
            }

            while (_pnlContentHost.Controls.Count > 0)
            {
                var ctrl = _pnlContentHost.Controls[0];
                _pnlContentHost.Controls.RemoveAt(0);
                ctrl.Dispose();
            }

            UserControl view;
            switch (moduleKey)
            {
                case "PP":
                    _lblPageTitle.Text = "Pengajuan (PP)";
                    view = new UcPengajuan();
                    break;

                case "OP":
                    _lblPageTitle.Text = "Order Pembelian";
                    view = new UcOrderPembelian();
                    break;

                case "BTB":
                    _lblPageTitle.Text = "Terima Barang (BTB)";
                    view = new UcTerimaBarang();
                    break;

                case "BKB":
                    _lblPageTitle.Text = "Keluar Barang (BKB)";
                    view = new UcKeluarBarang();
                    break;

                case "EXPORT":
                    _lblPageTitle.Text = "Export ACCURATE & Laporan";
                    view = new UcExportAccurate();
                    break;

                case "BARANG":
                    _lblPageTitle.Text = "Barang";
                    view = new UcKatalogBarang();
                    break;

                case "SUPPLIER":
                    _lblPageTitle.Text = "Supplier";
                    view = new UcMasterSupplier();
                    break;

                case "GUDANG":
                    _lblPageTitle.Text = "Gudang";
                    view = new UcKonfigurasiGudang();
                    break;

                case "USER":
                    _lblPageTitle.Text = "Pengguna";
                    view = new UcManajemenUser();
                    break;

                case "AUDIT":
                    _lblPageTitle.Text = "Riwayat Aktivitas";
                    view = new UcAuditLog();
                    break;

                default:
                    _lblPageTitle.Text = "Dashboard";
                    view = new UcDashboard(LoadModule);
                    break;
            }

            view.Dock = DockStyle.Fill;
            UiTheme.PolishInputControls(view);
            _pnlContentHost.Controls.Add(view);
        }

        private void OpenDbConfig()
        {
            using (var dlg = new FrmDbConfig())
            {
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    LoadModule("DASHBOARD");
                }
            }
        }

        private void BtnLogout_Click(object sender, EventArgs e)
        {
            var confirm = MessageBox.Show(
                "Keluar dari akun ini?",
                "Konfirmasi",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (confirm != DialogResult.Yes) return;

            AuditService.Log("LOGOUT", null, UserSession.Username, "Logout");
            UserSession.Logout();
            ReloginRequested = true;
            Close();
        }
    }
}
