using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using Guna.UI2.WinForms;
using PurchasingUP.Adapters;
using PurchasingUP.Core;
using PurchasingUP.Repositories;
using PurchasingUP.Services;

namespace PurchasingUP.Modules
{
    public class UcDashboard : UserControl
    {
        private readonly Action<string> _navigate;
        private readonly AuditLogRepository _auditRepo = new AuditLogRepository();
        private readonly BtbRepository _btbRepo = new BtbRepository();
        private readonly BkbRepository _bkbRepo = new BkbRepository();
        private readonly AccurateXmlExportService _xmlSvc = new AccurateXmlExportService();

        private Label _lblKpiPpVal;
        private Label _lblKpiPpSub;
        private Label _lblKpiOpVal;
        private Label _lblKpiOpSub;
        private Label _lblKpiBtbVal;
        private Label _lblKpiBtbSub;
        private Label _lblKpiExpVal;
        private Label _lblKpiExpSub;

        private DataGridView _dgvGudang;
        private DataGridView _dgvRight;
        private string _emptyRightText = string.Empty;
        private Guna2Button _btnRightTabOp;
        private Guna2Button _btnRightTabAudit;
        private string _activeRightTab = "OP";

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
            tlpRoot.RowStyles.Add(new RowStyle(SizeType.Absolute, 118));
            tlpRoot.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            Controls.Add(tlpRoot);

            // 4 KPI Executive (klik langsung menuju modul terkait)
            var tlpKpi = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 4,
                RowCount = 1,
                Margin = new Padding(0, 0, 0, 14)
            };
            for (int i = 0; i < 4; i++)
                tlpKpi.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));

            tlpKpi.Controls.Add(CreateKpiCard("PP MENUNGGU OP", UiTheme.Warning, "PP", out _lblKpiPpVal, out _lblKpiPpSub, new Padding(0, 0, 10, 0)), 0, 0);
            tlpKpi.Controls.Add(CreateKpiCard("OP BERJALAN", UiTheme.Info, "OP", out _lblKpiOpVal, out _lblKpiOpSub, new Padding(4, 0, 10, 0)), 1, 0);
            tlpKpi.Controls.Add(CreateKpiCard("BTB BULAN INI", UiTheme.Emerald, "BTB", out _lblKpiBtbVal, out _lblKpiBtbSub, new Padding(4, 0, 10, 0)), 2, 0);
            tlpKpi.Controls.Add(CreateKpiCard("BELUM EXPORT", UiTheme.NavyDark, "EXPORT", out _lblKpiExpVal, out _lblKpiExpSub, new Padding(4, 0, 0, 0)), 3, 0);

            tlpRoot.Controls.Add(tlpKpi, 0, 0);

            // Split bawah: Kiri Ringkasan 3 Gudang (52%), Kanan Monitoring OP / Aktivitas (48%)
            var tlpBody = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                Margin = new Padding(0)
            };
            tlpBody.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55));
            tlpBody.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45));
            tlpRoot.Controls.Add(tlpBody, 0, 1);

            // Kartu Kiri: Ringkasan 3 Gudang
            var pnlLeftCard = UiTheme.CreateCardPanel();
            pnlLeftCard.Dock = DockStyle.Fill;
            pnlLeftCard.Margin = new Padding(0, 0, 10, 0);

            var pnlLeftHeader = new Panel { Dock = DockStyle.Top, Height = 44, Padding = new Padding(0, 0, 0, 10) };
            pnlLeftHeader.Controls.Add(new Label
            {
                Text = "Ringkasan 3 Gudang",
                Font = UiTheme.FontCardTitle,
                ForeColor = UiTheme.NavyDark,
                AutoSize = true,
                Location = new Point(0, 6)
            });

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
            pnlLeftHeader.Controls.Add(btnRefresh);

            var pnlQuickActions = new Panel { Dock = DockStyle.Bottom, Height = 44 };
            var flwQuick = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                Padding = new Padding(0, 10, 0, 0),
                BackColor = Color.Transparent
            };
            flwQuick.Controls.Add(MakeQuickBtn("Pengajuan (PP)", UiTheme.Emerald, "PP", 112));
            flwQuick.Controls.Add(MakeQuickBtn("Order (OP)", UiTheme.NavyDark, "OP", 98));
            flwQuick.Controls.Add(MakeQuickBtn("Terima Barang", UiTheme.Info, "BTB", 110));
            flwQuick.Controls.Add(MakeQuickBtn("Export XML", UiTheme.Slate, "EXPORT", 94));
            pnlQuickActions.Controls.Add(flwQuick);

            _dgvGudang = new DataGridView { Dock = DockStyle.Fill };
            UiTheme.StyleDataGridView(_dgvGudang);
            _dgvGudang.CellFormatting += DgvGudang_CellFormatting;

            pnlLeftCard.Controls.Add(_dgvGudang);
            pnlLeftCard.Controls.Add(pnlLeftHeader);
            pnlLeftCard.Controls.Add(pnlQuickActions);
            _dgvGudang.BringToFront();

            tlpBody.Controls.Add(pnlLeftCard, 0, 0);

            // Kartu Kanan: Monitoring OP & Aktivitas (2 tab mini ringkas)
            var pnlRightCard = UiTheme.CreateCardPanel();
            pnlRightCard.Dock = DockStyle.Fill;
            pnlRightCard.Margin = new Padding(4, 0, 0, 0);

            var pnlRightHeader = new Panel { Dock = DockStyle.Top, Height = 44, Padding = new Padding(0, 0, 0, 10) };

            _btnRightTabOp = MakeMiniTab("OP Berjalan", 0, 104);
            _btnRightTabOp.Click += (s, e) => SwitchRightTab("OP");

            _btnRightTabAudit = MakeMiniTab("Aktivitas", 110, 92);
            _btnRightTabAudit.Click += (s, e) => SwitchRightTab("AUDIT");

            pnlRightHeader.Controls.Add(_btnRightTabOp);
            pnlRightHeader.Controls.Add(_btnRightTabAudit);

            if (UserSession.CanViewAuditLog)
            {
                var btnSeeAll = new Guna2Button
                {
                    Text = "Riwayat",
                    Size = new Size(78, 30),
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

            _dgvRight = new DataGridView { Dock = DockStyle.Fill };
            UiTheme.StyleDataGridView(_dgvRight);
            _dgvRight.CellFormatting += DgvRight_CellFormatting;
            _dgvRight.Paint += DgvRight_Paint;

            pnlRightCard.Controls.Add(_dgvRight);
            pnlRightCard.Controls.Add(pnlRightHeader);
            _dgvRight.BringToFront();

            tlpBody.Controls.Add(pnlRightCard, 1, 0);
        }

        private Guna2Button MakeQuickBtn(string text, Color fill, string moduleKey, int width)
        {
            var btn = new Guna2Button
            {
                Text = text,
                Size = new Size(width, 32),
                BorderRadius = 6,
                FillColor = fill,
                ForeColor = Color.White,
                Font = UiTheme.FontSmallBold,
                Margin = new Padding(0, 0, 8, 0),
                Cursor = Cursors.Hand
            };
            btn.Click += (s, e) => _navigate?.Invoke(moduleKey);
            return btn;
        }

        private Guna2Button MakeMiniTab(string text, int x, int width)
        {
            return new Guna2Button
            {
                Text = text,
                Location = new Point(x, 0),
                Size = new Size(width, 30),
                BorderRadius = 6,
                FillColor = UiTheme.CardBg,
                ForeColor = UiTheme.TextSecondary,
                BorderColor = UiTheme.Border,
                BorderThickness = 1,
                Font = UiTheme.FontSmallBold,
                Cursor = Cursors.Hand
            };
        }

        private Panel CreateKpiCard(string title, Color accent, string targetModule, out Label lblVal, out Label lblSub, Padding margin)
        {
            var card = UiTheme.CreateCardPanel();
            card.Dock = DockStyle.Fill;
            card.Margin = margin;
            card.Padding = new Padding(16, 12, 14, 10);
            card.Cursor = Cursors.Hand;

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
                BackColor = Color.Transparent,
                Cursor = Cursors.Hand
            };

            var lblTitle = new Label
            {
                Text = title,
                Font = UiTheme.FontMicroBold,
                ForeColor = UiTheme.TextMuted,
                AutoSize = true,
                Location = new Point(10, 0),
                Cursor = Cursors.Hand
            };

            lblVal = new Label
            {
                Text = "0",
                Font = UiTheme.FontKpiValue,
                ForeColor = UiTheme.NavyDark,
                AutoSize = true,
                Location = new Point(8, 20),
                Cursor = Cursors.Hand
            };

            lblSub = new Label
            {
                Text = "",
                Font = UiTheme.FontSmall,
                ForeColor = UiTheme.TextMuted,
                AutoSize = true,
                Location = new Point(10, 62),
                Cursor = Cursors.Hand
            };

            void OnCardClick(object s, EventArgs e) => _navigate?.Invoke(targetModule);
            card.Click += OnCardClick;
            pnlInner.Click += OnCardClick;
            lblTitle.Click += OnCardClick;
            lblVal.Click += OnCardClick;
            lblSub.Click += OnCardClick;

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

                // Hitung juga BTB & BKB bulan ini lintas aplikasi (Purchasing + APP OBAT + APP ENG + APP WH)
                DateTime awalBulan = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
                var dtBtbBulan = _btbRepo.GetDaftarBtbTerpadu(awalBulan, DateTime.Today, "SEMUA", "SEMUA", "");
                int btbBulanTotal = dtBtbBulan.Rows.Count;
                var dtBkbBulan = _bkbRepo.GetDaftarBkbTerpadu(awalBulan, DateTime.Today, "SEMUA", "");
                int bkbBulanTotal = dtBkbBulan.Rows.Count;

                int belumExportTotal = 0;
                foreach (var adp in GudangAdapterFactory.GetActiveAdapters(respectUserAccess: true))
                {
                    try
                    {
                        var dtExp = _xmlSvc.GetBtbSiapExport(adp.KodeGudang, DateTime.Today.AddMonths(-6), DateTime.Today, hanyaBelumExport: true);
                        belumExportTotal += dtExp.Rows.Count;
                    }
                    catch { }
                }

                // KPI 1: PP Menunggu OP
                _lblKpiPpVal.Text = stats.TotalPpMenunggu.ToString("N0");
                _lblKpiPpSub.Text = stats.TotalPpUrgent > 0 ? $"{stats.TotalPpUrgent} prioritas URGENT" : "Siap diproses OP";
                _lblKpiPpSub.ForeColor = stats.TotalPpUrgent > 0 ? UiTheme.Danger : UiTheme.TextMuted;

                // KPI 2: OP Berjalan
                _lblKpiOpVal.Text = stats.TotalOpAktif.ToString("N0");
                _lblKpiOpSub.Text = stats.TotalOpTelat > 0 ? $"{stats.TotalOpTelat} lewat estimasi datang" : "Semua sesuai jadwal";
                _lblKpiOpSub.ForeColor = stats.TotalOpTelat > 0 ? UiTheme.Danger : UiTheme.Emerald;

                // KPI 3: BTB & BKB Bulan Ini (terpadu lintas aplikasi)
                _lblKpiBtbVal.Text = btbBulanTotal.ToString("N0");
                _lblKpiBtbSub.Text = $"{stats.TotalBtbHariIni} hari ini · {bkbBulanTotal} BKB bln ini";

                // KPI 4: Belum Export ACCURATE
                _lblKpiExpVal.Text = belumExportTotal.ToString("N0");
                _lblKpiExpSub.Text = belumExportTotal > 0 ? "Siap export ke ACCURATE" : "Semua sudah ter-export";

                // Ringkasan 3 Gudang (tambahkan hitungan BTB & BKB bulan ini termasuk aplikasi gudang)
                var dtGudang = _auditRepo.GetRingkasanPerGudang();
                if (!dtGudang.Columns.Contains("bkb_bulan"))
                    dtGudang.Columns.Add("bkb_bulan", typeof(int));

                foreach (DataRow gr in dtGudang.Rows)
                {
                    string kd = gr["kode_gudang"]?.ToString();
                    int cntBtb = 0;
                    foreach (DataRow br in dtBtbBulan.Rows)
                        if (string.Equals(br["asal_gudang"]?.ToString(), kd, StringComparison.OrdinalIgnoreCase)) cntBtb++;
                    gr["btb_bulan"] = cntBtb;

                    int cntBkb = 0;
                    foreach (DataRow kr in dtBkbBulan.Rows)
                        if (string.Equals(kr["asal_gudang"]?.ToString(), kd, StringComparison.OrdinalIgnoreCase)) cntBkb++;
                    gr["bkb_bulan"] = cntBkb;
                }

                _dgvGudang.DataSource = dtGudang;
                FormatGudangGrid();

                SwitchRightTab(_activeRightTab);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Gagal memuat dashboard:\n" + ex.Message,
                    "Kesalahan", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void SwitchRightTab(string tab)
        {
            _activeRightTab = tab;
            bool isOp = tab == "OP";

            _btnRightTabOp.FillColor = isOp ? UiTheme.NavyDark : UiTheme.CardBg;
            _btnRightTabOp.ForeColor = isOp ? Color.White : UiTheme.TextSecondary;
            _btnRightTabOp.BorderThickness = isOp ? 0 : 1;

            _btnRightTabAudit.FillColor = !isOp ? UiTheme.NavyDark : UiTheme.CardBg;
            _btnRightTabAudit.ForeColor = !isOp ? Color.White : UiTheme.TextSecondary;
            _btnRightTabAudit.BorderThickness = !isOp ? 0 : 1;

            if (isOp)
            {
                var dtOp = _auditRepo.GetOpMonitoringAktif(15);
                _dgvRight.DataSource = dtOp;
                string[] vis = { "no_op", "asal_gudang", "nama_supplier", "est_datang", "status_monitor" };
                foreach (DataGridViewColumn c in _dgvRight.Columns)
                {
                    c.Visible = Array.IndexOf(vis, c.Name) >= 0;
                    c.SortMode = DataGridViewColumnSortMode.NotSortable;
                }
                SetHeader(_dgvRight, "no_op", "No. OP", 104, minWidth: 80);
                SetHeader(_dgvRight, "asal_gudang", "Gdg", 64, DataGridViewContentAlignment.MiddleCenter, minWidth: 58);
                if (_dgvRight.Columns.Contains("asal_gudang"))
                {
                    _dgvRight.Columns["asal_gudang"].AutoSizeMode = DataGridViewAutoSizeColumnMode.None;
                    _dgvRight.Columns["asal_gudang"].Width = 58;
                }
                SetHeader(_dgvRight, "nama_supplier", "Supplier", 122, minWidth: 88);
                SetHeader(_dgvRight, "est_datang", "Estimasi", 96, minWidth: 84);
                SetHeader(_dgvRight, "status_monitor", "Status", 86, minWidth: 72);

                _emptyRightText = dtOp.Rows.Count == 0 ? "Tidak ada Order Pembelian yang sedang berjalan." : string.Empty;
                _dgvRight.Invalidate();
            }
            else
            {
                var dtLog = _auditRepo.GetRecentLogs(15);
                _dgvRight.DataSource = dtLog;
                string[] vis = { "waktu_str", "username", "aksi", "ringkasan" };
                foreach (DataGridViewColumn c in _dgvRight.Columns)
                {
                    c.Visible = Array.IndexOf(vis, c.Name) >= 0;
                    c.SortMode = DataGridViewColumnSortMode.NotSortable;
                }
                SetHeader(_dgvRight, "waktu_str", "Waktu", 112, minWidth: 96);
                SetHeader(_dgvRight, "username", "User", 70, minWidth: 60);
                SetHeader(_dgvRight, "aksi", "Aksi", 98, minWidth: 82);
                SetHeader(_dgvRight, "ringkasan", "Keterangan", 190, minWidth: 120);

                _emptyRightText = dtLog.Rows.Count == 0 ? "Belum ada riwayat aktivitas tercatat." : string.Empty;
                _dgvRight.Invalidate();
            }
        }

        private void DgvRight_Paint(object sender, PaintEventArgs e)
        {
            if (_dgvRight.Rows.Count > 0 || string.IsNullOrEmpty(_emptyRightText)) return;
            var rect = new Rectangle(
                12,
                _dgvRight.ColumnHeadersHeight + 16,
                Math.Max(10, _dgvRight.ClientSize.Width - 24),
                Math.Max(30, _dgvRight.ClientSize.Height - _dgvRight.ColumnHeadersHeight - 32));
            TextRenderer.DrawText(
                e.Graphics,
                _emptyRightText,
                UiTheme.FontBody,
                rect,
                UiTheme.TextMuted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak);
        }

        private void FormatGudangGrid()
        {
            if (_dgvGudang.Columns.Count == 0) return;

            string[] visibleCols = { "kode_gudang", "nama_gudang", "pp_aktif", "op_aktif", "btb_bulan", "bkb_bulan", "status_label" };
            foreach (DataGridViewColumn col in _dgvGudang.Columns)
            {
                col.Visible = Array.IndexOf(visibleCols, col.Name) >= 0;
                col.SortMode = DataGridViewColumnSortMode.NotSortable;
            }

            SetFixedCol(_dgvGudang, "kode_gudang", "Gdg", 56);
            SetHeader(_dgvGudang, "nama_gudang", "Nama Gudang", 100, minWidth: 140);
            SetFixedCol(_dgvGudang, "status_label", "Status", 76);
            SetFixedCol(_dgvGudang, "pp_aktif", "PP", 48, DataGridViewContentAlignment.MiddleCenter);
            SetFixedCol(_dgvGudang, "op_aktif", "OP", 48, DataGridViewContentAlignment.MiddleCenter);
            SetFixedCol(_dgvGudang, "btb_bulan", "BTB", 50, DataGridViewContentAlignment.MiddleCenter);
            SetFixedCol(_dgvGudang, "bkb_bulan", "BKB", 50, DataGridViewContentAlignment.MiddleCenter);
        }

        private static void SetFixedCol(DataGridView dgv, string colName, string header, int width,
            DataGridViewContentAlignment align = DataGridViewContentAlignment.MiddleLeft)
        {
            if (!dgv.Columns.Contains(colName)) return;
            var col = dgv.Columns[colName];
            col.HeaderText = header;
            col.AutoSizeMode = DataGridViewAutoSizeColumnMode.None;
            col.Width = width;
            col.DefaultCellStyle.Alignment = align;
        }

        private static void SetHeader(DataGridView dgv, string colName, string header, int fillWeight,
            DataGridViewContentAlignment align = DataGridViewContentAlignment.MiddleLeft, int minWidth = 0)
        {
            if (!dgv.Columns.Contains(colName)) return;
            dgv.Columns[colName].HeaderText = header;
            dgv.Columns[colName].FillWeight = fillWeight;
            if (minWidth > 0) dgv.Columns[colName].MinimumWidth = minWidth;
            dgv.Columns[colName].DefaultCellStyle.Alignment = align;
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
        }

        private void DgvRight_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0) return;
            var colName = _dgvRight.Columns[e.ColumnIndex].Name;
            var val = e.Value?.ToString() ?? string.Empty;

            if (colName == "asal_gudang")
            {
                e.CellStyle.ForeColor = UiTheme.GetGudangColor(val);
                e.CellStyle.Font = UiTheme.FontBodyBold;
            }
            else if (colName == "status_monitor")
            {
                e.CellStyle.Font = UiTheme.FontSmallBold;
                e.CellStyle.ForeColor = val.StartsWith("TELAT", StringComparison.OrdinalIgnoreCase) ? UiTheme.Danger : UiTheme.Info;
            }
        }
    }
}
