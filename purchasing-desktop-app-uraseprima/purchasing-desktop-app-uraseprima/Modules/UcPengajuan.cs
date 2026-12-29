using System;
using System.Drawing;
using System.Windows.Forms;
using Guna.UI2.WinForms;
using PurchasingUP.Adapters;
using PurchasingUP.Core;
using PurchasingUP.Forms;
using PurchasingUP.Repositories;
using PurchasingUP.Services;

namespace PurchasingUP.Modules
{
    public class UcPengajuan : UserControl
    {
        private readonly PengajuanRepository _repo = new PengajuanRepository();

        private Guna2ComboBox _cmbGudang;
        private Guna2ComboBox _cmbStatus;
        private Guna2TextBox _txtCari;
        private DataGridView _dgvPp;
        private DataGridView _dgvDetail;
        private Label _lblDetailTitle;
        private Label _lblFooter;

        private string _selectedNoPp;

        public UcPengajuan()
        {
            InitializeUi();
            LoadGudangFilter();
            LoadList();
        }

        private void InitializeUi()
        {
            BackColor = UiTheme.Canvas;
            Font = UiTheme.FontBody;

            var tlp = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2
            };
            tlp.RowStyles.Add(new RowStyle(SizeType.Percent, 58));
            tlp.RowStyles.Add(new RowStyle(SizeType.Percent, 42));
            Controls.Add(tlp);

            // TOP CARD: Antrean PP
            var cardTop = UiTheme.CreateCardPanel();
            cardTop.Dock = DockStyle.Fill;
            cardTop.Margin = new Padding(0, 0, 0, 12);

            var pnlTool = new Panel { Dock = DockStyle.Top, Height = 50, Padding = new Padding(0, 2, 0, 12) };

            var pnlLeftFilters = new Panel { Dock = DockStyle.Left, Width = 236, BackColor = Color.Transparent };
            _cmbGudang = UiTheme.CreateComboBox(0, 2, 92, editable: false, smallFont: true);
            _cmbGudang.SelectedIndexChanged += (s, e) => LoadList();
            pnlLeftFilters.Controls.Add(_cmbGudang);

            _cmbStatus = UiTheme.CreateComboBox(98, 2, 134, editable: false, smallFont: true);
            _cmbStatus.Items.AddRange(new object[] { "AKTIF", "SEMUA", "DIAJUKAN", "DIREVIEW", "DIPESAN", "PARSIAL", "SELESAI", "DIBATALKAN" });
            _cmbStatus.SelectedIndex = 0;
            _cmbStatus.SelectedIndexChanged += (s, e) => LoadList();
            pnlLeftFilters.Controls.Add(_cmbStatus);

            var pnlSearchWrap = new Panel { Dock = DockStyle.Fill, Padding = new Padding(4, 2, 14, 0), BackColor = Color.Transparent };
            _txtCari = UiTheme.CreateSearchBox(0, 0, 200, "Cari PP, barang...", _ => LoadList());
            _txtCari.Dock = DockStyle.Fill;
            pnlSearchWrap.Controls.Add(_txtCari);

            // Tombol aksi kanan — ringkas, elegan, tanpa ikon berlebih di tombol utama
            var flwActions = new FlowLayoutPanel
            {
                Dock = DockStyle.Right,
                AutoSize = true,
                FlowDirection = FlowDirection.RightToLeft,
                WrapContents = false,
                BackColor = Color.Transparent,
                Padding = new Padding(0, 2, 0, 0)
            };

            var btnBuatPp = UiTheme.CreatePrimaryButton("Buat PP", 80, 34);
            btnBuatPp.Margin = new Padding(6, 0, 0, 0);
            btnBuatPp.Click += BtnBuatPp_Click;

            var btnBuatOp = UiTheme.CreateSecondaryButton("Proses ke OP", 100, 34);
            btnBuatOp.Margin = new Padding(6, 0, 0, 0);
            btnBuatOp.Visible = UserSession.CanCreateOp;
            btnBuatOp.Click += BtnProsesOp_Click;

            var btnTarikObat = UiTheme.CreateGhostButton("Tarik PP Gudang", 128, 34, UiIcon.Sync);
            btnTarikObat.Margin = new Padding(6, 0, 0, 0);
            btnTarikObat.Click += BtnSinkronPp_Click;

            var btnCetak = UiTheme.CreateGhostButton("Cetak PP", 92, 34, UiIcon.Print);
            btnCetak.Margin = new Padding(6, 0, 0, 0);
            btnCetak.Click += BtnCetak_Click;

            var btnBatal = UiTheme.CreateDangerSoftButton("Batalkan", 92, 34, UiIcon.Cancel);
            btnBatal.Margin = new Padding(6, 0, 0, 0);
            btnBatal.Visible = UserSession.CanCreateOp;
            btnBatal.Click += BtnBatal_Click;

            // RightToLeft: urutan tampil dari kiri ke kanan adalah sebaliknya
            flwActions.Controls.Add(btnBuatPp);
            flwActions.Controls.Add(btnBuatOp);
            flwActions.Controls.Add(btnTarikObat);
            flwActions.Controls.Add(btnCetak);
            flwActions.Controls.Add(btnBatal);

            pnlTool.Controls.Add(pnlSearchWrap);
            pnlTool.Controls.Add(pnlLeftFilters);
            pnlTool.Controls.Add(flwActions);
            pnlSearchWrap.BringToFront();

            _lblFooter = new Label
            {
                Dock = DockStyle.Bottom,
                Height = 22,
                Font = UiTheme.FontSmall,
                ForeColor = UiTheme.TextMuted
            };

            _dgvPp = new DataGridView { Dock = DockStyle.Fill };
            UiTheme.StyleDataGridView(_dgvPp);
            _dgvPp.CellClick += DgvPp_CellClick;
            _dgvPp.CellFormatting += DgvPp_CellFormatting;

            cardTop.Controls.Add(_dgvPp);
            cardTop.Controls.Add(pnlTool);
            cardTop.Controls.Add(_lblFooter);
            _dgvPp.BringToFront();
            tlp.Controls.Add(cardTop, 0, 0);

            // BOTTOM CARD: Detail Item PP
            var cardBottom = UiTheme.CreateCardPanel();
            cardBottom.Dock = DockStyle.Fill;

            var pnlDetHeader = new Panel { Dock = DockStyle.Top, Height = 34 };
            _lblDetailTitle = new Label
            {
                Text = "Rincian Barang",
                Font = UiTheme.FontCardTitle,
                ForeColor = UiTheme.NavyDark,
                AutoSize = true,
                Location = new Point(0, 4)
            };
            pnlDetHeader.Controls.Add(_lblDetailTitle);

            _dgvDetail = new DataGridView { Dock = DockStyle.Fill };
            UiTheme.StyleDataGridView(_dgvDetail);

            cardBottom.Controls.Add(_dgvDetail);
            cardBottom.Controls.Add(pnlDetHeader);
            _dgvDetail.BringToFront();
            tlp.Controls.Add(cardBottom, 0, 1);
        }

        private static Guna2Button MakeBtn(string text, Color fill, int width)
        {
            return new Guna2Button
            {
                Text = text,
                Size = new Size(width, 34),
                BorderRadius = 6,
                FillColor = fill,
                ForeColor = Color.White,
                Font = UiTheme.FontSmallBold,
                Margin = new Padding(6, 0, 0, 0),
                Cursor = Cursors.Hand
            };
        }

        private void LoadGudangFilter()
        {
            _cmbGudang.Items.Clear();
            _cmbGudang.Items.Add("SEMUA");
            try
            {
                foreach (var a in GudangAdapterFactory.GetActiveAdapters(respectUserAccess: true))
                    _cmbGudang.Items.Add(a.KodeGudang);
            }
            catch { }
            _cmbGudang.SelectedIndex = 0;
        }

        public void LoadList()
        {
            if (_cmbGudang.SelectedItem == null || _cmbStatus.SelectedItem == null) return;

            try
            {
                var dt = _repo.GetList(_cmbGudang.SelectedItem.ToString(), _cmbStatus.SelectedItem.ToString(), _txtCari.Text.Trim());
                _dgvPp.DataSource = dt;
                FormatPpGrid();
                _lblFooter.Text = $"{dt.Rows.Count:N0} pengajuan";

                if (_dgvPp.Rows.Count > 0)
                {
                    SelectRow(0);
                }
                else
                {
                    _selectedNoPp = null;
                    _lblDetailTitle.Text = "Rincian Barang";
                    _dgvDetail.DataSource = null;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Gagal memuat pengajuan:\n" + ex.Message, "Kesalahan", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void FormatPpGrid()
        {
            if (_dgvPp.Columns.Count == 0) return;

            string[] visible = { "no_pengajuan", "asal_gudang", "tgl_pp", "tgl_butuh", "diajukan_oleh", "prioritas", "jml_item", "status", "daftar_op" };
            foreach (DataGridViewColumn c in _dgvPp.Columns)
                c.Visible = Array.IndexOf(visible, c.Name) >= 0;

            SetCol(_dgvPp, "no_pengajuan", "No. PP", 130);
            SetCol(_dgvPp, "asal_gudang", "Gudang", 68);
            SetCol(_dgvPp, "tgl_pp", "Tanggal", 82);
            SetCol(_dgvPp, "tgl_butuh", "Dibutuhkan", 82);
            SetCol(_dgvPp, "diajukan_oleh", "Pemohon", 105);
            SetCol(_dgvPp, "prioritas", "Prioritas", 72);
            SetCol(_dgvPp, "jml_item", "Item", 48, DataGridViewContentAlignment.MiddleCenter);
            SetCol(_dgvPp, "status", "Status", 82);
            SetCol(_dgvPp, "daftar_op", "No. OP", 125);
        }

        private void DgvPp_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0) SelectRow(e.RowIndex);
        }

        private void SelectRow(int rowIndex)
        {
            var noPp = _dgvPp.Rows[rowIndex].Cells["no_pengajuan"].Value?.ToString();
            if (string.IsNullOrWhiteSpace(noPp)) return;

            _selectedNoPp = noPp;
            _lblDetailTitle.Text = $"Rincian Barang — {noPp}";

            var dtDet = _repo.GetDetailsDataTable(noPp);
            _dgvDetail.DataSource = dtDet;

            string[] visible = { "kode_barang", "nama_barang", "spesifikasi_teknis", "qty_diminta", "satuan_dasar", "qty_dipesan", "qty_diterima", "sisa_order", "keterangan" };
            foreach (DataGridViewColumn c in _dgvDetail.Columns)
            {
                c.Visible = Array.IndexOf(visible, c.Name) >= 0;
                c.SortMode = DataGridViewColumnSortMode.NotSortable;
            }

            SetFixedCol(_dgvDetail, "kode_barang", "Kode", 118);
            SetCol(_dgvDetail, "nama_barang", "Nama Barang", 200);
            SetCol(_dgvDetail, "spesifikasi_teknis", "Spesifikasi", 120);
            SetFixedCol(_dgvDetail, "qty_diminta", "Diminta", 84, DataGridViewContentAlignment.MiddleRight, "#,##0.##");
            SetFixedCol(_dgvDetail, "satuan_dasar", "Satuan", 76);
            SetFixedCol(_dgvDetail, "qty_dipesan", "Sudah OP", 92, DataGridViewContentAlignment.MiddleRight, "#,##0.##");
            SetFixedCol(_dgvDetail, "qty_diterima", "Diterima", 88, DataGridViewContentAlignment.MiddleRight, "#,##0.##");
            SetFixedCol(_dgvDetail, "sisa_order", "Sisa OP", 84, DataGridViewContentAlignment.MiddleRight, "#,##0.##");
            SetCol(_dgvDetail, "keterangan", "Catatan", 100);
        }

        private void DgvPp_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0) return;
            var col = _dgvPp.Columns[e.ColumnIndex].Name;
            var val = e.Value?.ToString() ?? string.Empty;

            if (col == "asal_gudang")
            {
                e.CellStyle.ForeColor = UiTheme.GetGudangColor(val);
                e.CellStyle.Font = UiTheme.FontBodyBold;
            }
            else if (col == "prioritas" && val == "URGENT")
            {
                e.CellStyle.ForeColor = UiTheme.Danger;
                e.CellStyle.Font = UiTheme.FontSmallBold;
            }
            else if (col == "status")
            {
                e.CellStyle.Font = UiTheme.FontSmallBold;
                if (val == "SELESAI") e.CellStyle.ForeColor = UiTheme.Emerald;
                else if (val == "DIBATALKAN") e.CellStyle.ForeColor = UiTheme.Danger;
                else if (val == "DIAJUKAN") e.CellStyle.ForeColor = UiTheme.Warning;
                else e.CellStyle.ForeColor = UiTheme.Info;
            }
        }

        private void BtnBuatPp_Click(object sender, EventArgs e)
        {
            using (var dlg = new FrmBuatPp())
            {
                if (dlg.ShowDialog(this) == DialogResult.OK)
                    LoadList();
            }
        }

        private void BtnProsesOp_Click(object sender, EventArgs e)
        {
            using (var dlg = new FrmBuatOp(_selectedNoPp))
            {
                if (dlg.ShowDialog(this) == DialogResult.OK)
                    LoadList();
            }
        }

        private void BtnSinkronPp_Click(object sender, EventArgs e)
        {
            Cursor = Cursors.WaitCursor;
            try
            {
                int totalBaru = _repo.SinkronSemuaPpLokal(out int obatBaru, out int engBaru, out int sudahAda);
                LoadList();
                MessageBox.Show(
                    totalBaru > 0
                        ? $"Sinkron PP selesai: +{obatBaru} Gudang Obat, +{engBaru} Engineering." + (sudahAda > 0 ? $" ({sudahAda} sudah ada)" : "")
                        : $"Semua PP dari Gudang Obat & Engineering sudah tersinkron ({sudahAda} data).",
                    "Sinkron PP",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Gagal menyinkronkan PP:\n" + ex.Message, "Kesalahan", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                Cursor = Cursors.Default;
            }
        }

        private void BtnCetak_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(_selectedNoPp)) return;
            try
            {
                var pp = _repo.GetByNo(_selectedNoPp);
                if (pp != null) DocumentPrintService.CetakFormPp(pp);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Gagal mencetak PP:\n" + ex.Message, "Kesalahan", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnBatal_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(_selectedNoPp)) return;
            var confirm = MessageBox.Show($"Batalkan pengajuan {_selectedNoPp}?", "Konfirmasi",
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
            if (confirm != DialogResult.Yes) return;

            try
            {
                _repo.Batalkan(_selectedNoPp);
                LoadList();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Tidak Dapat Dibatalkan", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private static void SetFixedCol(DataGridView dgv, string name, string header, int width,
            DataGridViewContentAlignment align = DataGridViewContentAlignment.MiddleLeft, string format = null)
        {
            if (!dgv.Columns.Contains(name)) return;
            var c = dgv.Columns[name];
            c.HeaderText = header;
            c.AutoSizeMode = DataGridViewAutoSizeColumnMode.None;
            c.Width = width;
            c.DefaultCellStyle.Alignment = align;
            if (!string.IsNullOrEmpty(format)) c.DefaultCellStyle.Format = format;
        }

        private static void SetCol(DataGridView dgv, string name, string header, int weight,
            DataGridViewContentAlignment align = DataGridViewContentAlignment.MiddleLeft, string format = null)
        {
            if (!dgv.Columns.Contains(name)) return;
            var c = dgv.Columns[name];
            c.HeaderText = header;
            c.FillWeight = weight;
            c.DefaultCellStyle.Alignment = align;
            if (!string.IsNullOrEmpty(format)) c.DefaultCellStyle.Format = format;
        }
    }
}
