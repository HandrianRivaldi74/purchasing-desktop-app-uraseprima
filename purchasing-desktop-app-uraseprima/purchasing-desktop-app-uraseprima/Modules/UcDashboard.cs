using System;
using System.Drawing;
using System.Windows.Forms;
using Guna.UI2.WinForms;
using PurchasingUP.Core;
using PurchasingUP.Repositories;

namespace PurchasingUP.Modules
{
    public class UcDashboard : UserControl
    {
        private readonly Action<string> _navigate;
        private readonly AuditLogRepository _auditRepo = new AuditLogRepository();
        private readonly GudangConfigRepository _gudangRepo = new GudangConfigRepository();

        private Label _lblKpiSupplier;
        private Label _lblKpiSupplierSub;
        private Label _lblKpiGudang;
        private Label _lblKpiGudangSub;
        private Label _lblKpiUser;
        private Label _lblKpiAudit;

        private DataGridView _dgvGudang;
        private DataGridView _dgvRecentAudit;

        public UcDashboard(Action<string> navigate)
        {
            _navigate = navigate;
            InitializeUi();
            LoadData();
        }

        private void InitializeUi()
        {
            BackColor = UiTheme.Canvas;
            Font = UiTheme.FontBody;

            var tlpRoot = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2,
                BackColor = Color.Transparent
            };
            tlpRoot.RowStyles.Add(new RowStyle(SizeType.Absolute, 114));
            tlpRoot.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            Controls.Add(tlpRoot);

            // 4 KPI ringkas
            var tlpKpi = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 4,
                RowCount = 1,
                Margin = new Padding(0, 0, 0, 14)
            };
            for (int i = 0; i < 4; i++)
                tlpKpi.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));

            tlpKpi.Controls.Add(CreateKpiCard("PP MENUNGGU OP", UiTheme.Warning, out _lblKpiSupplier, out _lblKpiSupplierSub, new Padding(0, 0, 10, 0)), 0, 0);
            tlpKpi.Controls.Add(CreateKpiCard("OP BERJALAN", UiTheme.Info, out _lblKpiGudang, out _lblKpiGudangSub, new Padding(4, 0, 10, 0)), 1, 0);
            tlpKpi.Controls.Add(CreateKpiCard("BTB BULAN INI", UiTheme.Emerald, out _lblKpiUser, out _, new Padding(4, 0, 10, 0), "Penerimaan tercatat"), 2, 0);
            tlpKpi.Controls.Add(CreateKpiCard("BELUM EXPORT", UiTheme.NavyDark, out _lblKpiAudit, out _, new Padding(4, 0, 0, 0), "Siap ke ACCURATE"), 3, 0);

            tlpRoot.Controls.Add(tlpKpi, 0, 0);

            // Split bawah: Kiri Daftar Gudang, Kanan Aktivitas Terbaru
            var tlpBody = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                Margin = new Padding(0)
            };
            tlpBody.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            tlpBody.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            tlpRoot.Controls.Add(tlpBody, 0, 1);

            // Kartu Kiri: Gudang
            var pnlLeftCard = UiTheme.CreateCardPanel();
            pnlLeftCard.Dock = DockStyle.Fill;
            pnlLeftCard.Margin = new Padding(0, 0, 10, 0);

            var pnlLeftHeader = new Panel { Dock = DockStyle.Top, Height = 44, Padding = new Padding(0, 0, 0, 10) };
            var lblLeftTitle = new Label
            {
                Text = "Gudang",
                Font = UiTheme.FontCardTitle,
                ForeColor = UiTheme.NavyDark,
                AutoSize = true,
                Location = new Point(0, 8)
            };

            var btnRefresh = new Guna2Button
            {
                Text = "Muat Ulang",
                Size = new Size(94, 30),
                BorderRadius = 6,
                FillColor = UiTheme.Slate,
                ForeColor = Color.White,
                Font = UiTheme.FontSmallBold,
                Dock = DockStyle.Right,
                Cursor = Cursors.Hand
            };
            btnRefresh.Click += (s, e) => LoadData();

            pnlLeftHeader.Controls.Add(lblLeftTitle);
            pnlLeftHeader.Controls.Add(btnRefresh);

            var pnlQuickActions = new Panel { Dock = DockStyle.Bottom, Height = 44 };
            var btnGoPp = new Guna2Button
            {
                Text = "Antrean PP",
                Size = new Size(116, 34),
                Location = new Point(0, 10),
                BorderRadius = 6,
                FillColor = UiTheme.Emerald,
                ForeColor = Color.White,
                Font = UiTheme.FontSmallBold,
                Cursor = Cursors.Hand
            };
            btnGoPp.Click += (s, e) => _navigate?.Invoke("PP");
            pnlQuickActions.Controls.Add(btnGoPp);

            var btnGoOp = new Guna2Button
            {
                Text = "Order Pembelian",
                Size = new Size(134, 34),
                Location = new Point(124, 10),
                BorderRadius = 6,
                FillColor = UiTheme.NavyDark,
                ForeColor = Color.White,
                Font = UiTheme.FontSmallBold,
                Cursor = Cursors.Hand
            };
            btnGoOp.Click += (s, e) => _navigate?.Invoke("OP");
            pnlQuickActions.Controls.Add(btnGoOp);

            var btnGoBtb = new Guna2Button
            {
                Text = "Terima Barang",
                Size = new Size(124, 34),
                Location = new Point(266, 10),
                BorderRadius = 6,
                FillColor = UiTheme.Info,
                ForeColor = Color.White,
                Font = UiTheme.FontSmallBold,
                Cursor = Cursors.Hand
            };
            btnGoBtb.Click += (s, e) => _navigate?.Invoke("BTB");
            pnlQuickActions.Controls.Add(btnGoBtb);

            _dgvGudang = new DataGridView { Dock = DockStyle.Fill };
            UiTheme.StyleDataGridView(_dgvGudang);
            _dgvGudang.CellFormatting += DgvGudang_CellFormatting;

            pnlLeftCard.Controls.Add(_dgvGudang);
            pnlLeftCard.Controls.Add(pnlLeftHeader);
            pnlLeftCard.Controls.Add(pnlQuickActions);
            _dgvGudang.BringToFront();

            tlpBody.Controls.Add(pnlLeftCard, 0, 0);

            // Kartu Kanan: Aktivitas Terbaru
            var pnlRightCard = UiTheme.CreateCardPanel();
            pnlRightCard.Dock = DockStyle.Fill;
            pnlRightCard.Margin = new Padding(4, 0, 0, 0);

            var pnlRightHeader = new Panel { Dock = DockStyle.Top, Height = 44, Padding = new Padding(0, 0, 0, 10) };
            var lblRightTitle = new Label
            {
                Text = "Aktivitas Terbaru",
                Font = UiTheme.FontCardTitle,
                ForeColor = UiTheme.NavyDark,
                AutoSize = true,
                Location = new Point(0, 8)
            };
            pnlRightHeader.Controls.Add(lblRightTitle);

            if (UserSession.CanViewAuditLog)
            {
                var btnSeeAll = new Guna2Button
                {
                    Text = "Lihat Semua",
                    Size = new Size(98, 30),
                    BorderRadius = 6,
                    FillColor = UiTheme.NavyDark,
                    ForeColor = Color.White,
                    Font = UiTheme.FontSmallBold,
                    Dock = DockStyle.Right,
                    Cursor = Cursors.Hand
                };
                btnSeeAll.Click += (s, e) => _navigate?.Invoke("AUDIT");
                pnlRightHeader.Controls.Add(btnSeeAll);
            }

            _dgvRecentAudit = new DataGridView { Dock = DockStyle.Fill };
            UiTheme.StyleDataGridView(_dgvRecentAudit);

            pnlRightCard.Controls.Add(_dgvRecentAudit);
            pnlRightCard.Controls.Add(pnlRightHeader);
            _dgvRecentAudit.BringToFront();

            tlpBody.Controls.Add(pnlRightCard, 1, 0);
        }

        private Panel CreateKpiCard(string title, Color accent, out Label lblVal, out Label lblSub, Padding margin, string defaultSub = "")
        {
            var card = UiTheme.CreateCardPanel();
            card.Dock = DockStyle.Fill;
            card.Margin = margin;
            card.Padding = new Padding(16, 12, 14, 10);

            var pnlStripe = new Panel
            {
                Dock = DockStyle.Left,
                Width = 4,
                BackColor = accent
            };

            var pnlInner = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(10, 0, 0, 0),
                BackColor = Color.Transparent
            };

            var lblTitle = new Label
            {
                Text = title,
                Font = new Font("Segoe UI", 8f, FontStyle.Bold),
                ForeColor = UiTheme.TextMuted,
                AutoSize = true,
                Location = new Point(10, 0)
            };

            lblVal = new Label
            {
                Text = "0",
                Font = new Font("Century Gothic", 20f, FontStyle.Bold),
                ForeColor = UiTheme.NavyDark,
                AutoSize = true,
                Location = new Point(8, 20)
            };

            lblSub = new Label
            {
                Text = defaultSub,
                Font = UiTheme.FontSmall,
                ForeColor = UiTheme.TextMuted,
                AutoSize = true,
                Location = new Point(10, 56)
            };

            pnlInner.Controls.Add(lblTitle);
            pnlInner.Controls.Add(lblVal);
            pnlInner.Controls.Add(lblSub);

            card.Controls.Add(pnlInner);
            card.Controls.Add(pnlStripe);
            return card;
        }

        public void LoadData()
        {
            try
            {
                var stats = _auditRepo.GetDashboardStats();
                _lblKpiSupplier.Text = stats.TotalPpMenunggu.ToString("N0");
                _lblKpiSupplierSub.Text = "Pengajuan siap diproses";
                _lblKpiGudang.Text = stats.TotalOpAktif.ToString("N0");
                _lblKpiGudangSub.Text = "Menunggu kedatangan";
                _lblKpiUser.Text = stats.TotalBtbBulanIni.ToString("N0");
                _lblKpiAudit.Text = stats.TotalBtbBelumExport.ToString("N0");

                _dgvGudang.DataSource = _gudangRepo.GetAllDataTable();
                FormatGudangGrid();

                _dgvRecentAudit.DataSource = _auditRepo.GetRecentLogs(12);
                FormatAuditGrid();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Gagal memuat dashboard:\n" + ex.Message,
                    "Kesalahan", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void FormatGudangGrid()
        {
            if (_dgvGudang.Columns.Count == 0) return;

            string[] visibleCols = { "kode_gudang", "nama_gudang", "accurate_branch_code", "status_label" };
            foreach (DataGridViewColumn col in _dgvGudang.Columns)
                col.Visible = Array.IndexOf(visibleCols, col.Name) >= 0;

            SetHeader(_dgvGudang, "kode_gudang", "Kode", 65);
            SetHeader(_dgvGudang, "nama_gudang", "Nama Gudang", 150);
            SetHeader(_dgvGudang, "accurate_branch_code", "ACCURATE", 105);
            SetHeader(_dgvGudang, "status_label", "Status", 75);
        }

        private void FormatAuditGrid()
        {
            if (_dgvRecentAudit.Columns.Count == 0) return;

            string[] visibleCols = { "waktu_str", "username", "aksi", "ringkasan" };
            foreach (DataGridViewColumn col in _dgvRecentAudit.Columns)
                col.Visible = Array.IndexOf(visibleCols, col.Name) >= 0;

            SetHeader(_dgvRecentAudit, "waktu_str", "Waktu", 115);
            SetHeader(_dgvRecentAudit, "username", "User", 70);
            SetHeader(_dgvRecentAudit, "aksi", "Aksi", 95);
            SetHeader(_dgvRecentAudit, "ringkasan", "Keterangan", 200);
        }

        private static void SetHeader(DataGridView dgv, string colName, string header, int fillWeight)
        {
            if (!dgv.Columns.Contains(colName)) return;
            dgv.Columns[colName].HeaderText = header;
            dgv.Columns[colName].FillWeight = fillWeight;
        }

        private void DgvGudang_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0) return;
            var colName = _dgvGudang.Columns[e.ColumnIndex].Name;
            var val = e.Value?.ToString() ?? string.Empty;

            if (colName == "kode_gudang")
            {
                e.CellStyle.ForeColor = UiTheme.GetGudangColor(val);
                e.CellStyle.Font = UiTheme.FontBodyBold;
            }
            else if (colName == "status_label")
            {
                e.CellStyle.ForeColor = val == "AKTIF" ? UiTheme.Emerald : UiTheme.TextMuted;
                e.CellStyle.Font = UiTheme.FontSmallBold;
            }
            else if (colName == "accurate_branch_code" && string.IsNullOrWhiteSpace(val))
            {
                e.Value = "-";
                e.CellStyle.ForeColor = UiTheme.TextMuted;
            }
        }
    }
}
