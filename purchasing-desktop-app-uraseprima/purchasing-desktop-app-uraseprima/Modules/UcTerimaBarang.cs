using System;
using System.Data;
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
    public class UcTerimaBarang : UserControl
    {
        private readonly BtbRepository _repo = new BtbRepository();

        private Guna2DateTimePicker _dtpDari;
        private Guna2DateTimePicker _dtpSampai;
        private Guna2ComboBox _cmbGudang;
        private Guna2ComboBox _cmbSumber;
        private Guna2TextBox _txtCari;
        private Guna2Button _btnHapus;

        private DataGridView _dgvBtb;
        private DataGridView _dgvDetail;
        private Label _lblDetailTitle;
        private Label _lblFooter;

        private DataTable _dtBtb;
        private string _selectedNoBtb;
        private string _selectedGudang;
        private string _selectedSumber;

        public UcTerimaBarang()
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

            // TOP CARD: Daftar BTB Terpadu (Purchasing + Aplikasi Gudang)
            var cardTop = UiTheme.CreateCardPanel();
            cardTop.Dock = DockStyle.Fill;
            cardTop.Margin = new Padding(0, 0, 0, 12);

            // Toolbar 2 baris yang lega, simetris, dan anti-terpotong di semua ukuran layar
            var pnlTool = new Panel { Dock = DockStyle.Top, Height = 88, Padding = new Padding(0, 0, 0, 10) };

            // Baris 1: Pencarian (kiri, lebar fleksibel) + Tombol Aksi (kanan)
            var pnlRow1 = new Panel { Dock = DockStyle.Top, Height = 40 };

            var pnlSearchWrap = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 2, 16, 0), BackColor = Color.Transparent };
            _txtCari = UiTheme.CreateSearchBox(0, 0, 320, "Cari No. BTB, No. OP, Supplier, Surat Jalan...", _ => LoadList());
            _txtCari.Dock = DockStyle.Fill;
            pnlSearchWrap.Controls.Add(_txtCari);

            var flwActions = new FlowLayoutPanel
            {
                Dock = DockStyle.Right,
                AutoSize = true,
                FlowDirection = FlowDirection.RightToLeft,
                WrapContents = false,
                BackColor = Color.Transparent,
                Padding = new Padding(0, 2, 0, 0)
            };

            var btnTerima = UiTheme.CreatePrimaryButton("Terima Barang", 114, 34);
            btnTerima.Margin = new Padding(6, 0, 0, 0);
            btnTerima.Visible = UserSession.CanInputBtb;
            btnTerima.Click += BtnTerima_Click;

            var btnCetak = UiTheme.CreateGhostButton("Cetak BTB", 98, 34, UiIcon.Print);
            btnCetak.Margin = new Padding(6, 0, 0, 0);
            btnCetak.Click += BtnCetakBtb_Click;

            var btnBarcode = UiTheme.CreateGhostButton("Stiker", 80, 34, UiIcon.Barcode);
            btnBarcode.Margin = new Padding(6, 0, 0, 0);
            btnBarcode.Click += BtnCetakStiker_Click;

            _btnHapus = UiTheme.CreateDangerSoftButton("Hapus", 80, 34, UiIcon.Trash);
            _btnHapus.Margin = new Padding(6, 0, 0, 0);
            _btnHapus.Visible = UserSession.CanInputBtb;
            _btnHapus.Click += BtnHapus_Click;

            flwActions.Controls.Add(btnTerima);
            flwActions.Controls.Add(btnCetak);
            flwActions.Controls.Add(btnBarcode);
            flwActions.Controls.Add(_btnHapus);

            pnlRow1.Controls.Add(pnlSearchWrap);
            pnlRow1.Controls.Add(flwActions);
            pnlSearchWrap.BringToFront();

            // Baris 2: Filter Periode, Gudang, dan Sumber dengan ukuran lega
            var pnlRow2 = new Panel { Dock = DockStyle.Top, Height = 38, Padding = new Padding(0, 4, 0, 0) };

            pnlRow2.Controls.Add(new Label
            {
                Text = "Periode",
                Font = UiTheme.FontSmallBold,
                ForeColor = UiTheme.TextSecondary,
                AutoSize = true,
                Location = new Point(0, 12)
            });

            _dtpDari = UiTheme.CreateDatePicker(54, 4, 126, DateTime.Today.AddMonths(-6), smallFont: true);
            _dtpDari.ValueChanged += (s, e) => LoadList();
            pnlRow2.Controls.Add(_dtpDari);

            pnlRow2.Controls.Add(new Label
            {
                Text = "s/d",
                Font = UiTheme.FontSmall,
                ForeColor = UiTheme.TextMuted,
                AutoSize = true,
                Location = new Point(186, 12)
            });

            _dtpSampai = UiTheme.CreateDatePicker(212, 4, 126, DateTime.Today, smallFont: true);
            _dtpSampai.ValueChanged += (s, e) => LoadList();
            pnlRow2.Controls.Add(_dtpSampai);

            pnlRow2.Controls.Add(new Label
            {
                Text = "Gudang",
                Font = UiTheme.FontSmallBold,
                ForeColor = UiTheme.TextSecondary,
                AutoSize = true,
                Location = new Point(354, 12)
            });

            _cmbGudang = UiTheme.CreateComboBox(408, 4, 100, editable: false, smallFont: true);
            _cmbGudang.SelectedIndexChanged += (s, e) => LoadList();
            pnlRow2.Controls.Add(_cmbGudang);

            pnlRow2.Controls.Add(new Label
            {
                Text = "Sumber",
                Font = UiTheme.FontSmallBold,
                ForeColor = UiTheme.TextSecondary,
                AutoSize = true,
                Location = new Point(524, 12)
            });

            _cmbSumber = UiTheme.CreateComboBox(578, 4, 152, editable: false, smallFont: true);
            _cmbSumber.Items.AddRange(new object[] { "SEMUA", "PURCHASING", "APLIKASI GUDANG" });
            _cmbSumber.SelectedIndex = 0;
            _cmbSumber.SelectedIndexChanged += (s, e) => LoadList();
            pnlRow2.Controls.Add(_cmbSumber);

            pnlTool.Controls.Add(pnlRow2);
            pnlTool.Controls.Add(pnlRow1);

            _lblFooter = new Label
            {
                Dock = DockStyle.Bottom,
                Height = 22,
                Font = UiTheme.FontSmall,
                ForeColor = UiTheme.TextMuted,
                UseMnemonic = false
            };

            _dgvBtb = new DataGridView { Dock = DockStyle.Fill };
            UiTheme.StyleDataGridView(_dgvBtb);
            _dgvBtb.CellClick += DgvBtb_CellClick;
            _dgvBtb.CellFormatting += DgvBtb_CellFormatting;

            cardTop.Controls.Add(_dgvBtb);
            cardTop.Controls.Add(pnlTool);
            cardTop.Controls.Add(_lblFooter);
            _dgvBtb.BringToFront();
            tlp.Controls.Add(cardTop, 0, 0);

            // BOTTOM CARD: Rincian Barang BTB
            var cardBottom = UiTheme.CreateCardPanel();
            cardBottom.Dock = DockStyle.Fill;

            var pnlDetHeader = new Panel { Dock = DockStyle.Top, Height = 34 };
            _lblDetailTitle = new Label
            {
                Text = "Rincian Barang Diterima",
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
            if (_cmbGudang.SelectedItem == null || _cmbSumber.SelectedItem == null) return;

            Cursor = Cursors.WaitCursor;
            try
            {
                _dtBtb = _repo.GetDaftarBtbTerpadu(
                    _dtpDari.Value.Date,
                    _dtpSampai.Value.Date,
                    _cmbGudang.SelectedItem.ToString(),
                    _cmbSumber.SelectedItem.ToString(),
                    _txtCari.Text.Trim());

                _dgvBtb.DataSource = _dtBtb;
                FormatBtbGrid();
                _lblFooter.Text = $"{_dtBtb.Rows.Count:N0} BTB (gabungan Purchasing & aplikasi gudang)";

                if (_dgvBtb.Rows.Count > 0)
                {
                    SelectRow(0);
                }
                else
                {
                    _selectedNoBtb = null;
                    _selectedGudang = null;
                    _selectedSumber = null;
                    _lblDetailTitle.Text = "Rincian Barang Diterima";
                    _dgvDetail.DataSource = null;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Gagal memuat BTB:\n" + ex.Message, "Kesalahan", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                Cursor = Cursors.Default;
            }
        }

        private void FormatBtbGrid()
        {
            if (_dgvBtb.Columns.Count == 0) return;

            string[] visible = { "no_btb", "asal_gudang", "tgl_btb_str", "no_op", "nama_supplier", "no_surat_jalan", "jml_item", "sumber", "exported_str" };
            foreach (DataGridViewColumn c in _dgvBtb.Columns)
                c.Visible = Array.IndexOf(visible, c.Name) >= 0;

            SetCol(_dgvBtb, "no_btb", "No. BTB", 130);
            SetCol(_dgvBtb, "asal_gudang", "Gdg", 58);
            SetCol(_dgvBtb, "tgl_btb_str", "Tanggal", 84);
            SetCol(_dgvBtb, "no_op", "No. OP", 115);
            SetCol(_dgvBtb, "nama_supplier", "Supplier", 155);
            SetCol(_dgvBtb, "no_surat_jalan", "Surat Jalan", 95);
            SetCol(_dgvBtb, "jml_item", "Item", 54, DataGridViewContentAlignment.MiddleCenter);
            SetCol(_dgvBtb, "sumber", "Sumber", 88);
            SetCol(_dgvBtb, "exported_str", "Export", 74);
        }

        private void DgvBtb_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0) SelectRow(e.RowIndex);
        }

        private void SelectRow(int rowIndex)
        {
            var r = _dgvBtb.Rows[rowIndex];
            _selectedNoBtb = r.Cells["no_btb"].Value?.ToString();
            _selectedGudang = r.Cells["asal_gudang"].Value?.ToString();
            _selectedSumber = r.Cells["sumber"].Value?.ToString();

            if (string.IsNullOrWhiteSpace(_selectedNoBtb)) return;

            _lblDetailTitle.Text = $"Rincian BTB — {_selectedNoBtb} ({_selectedSumber})";
            _btnHapus.Enabled = string.Equals(_selectedSumber, "PURCHASING", StringComparison.OrdinalIgnoreCase);

            try
            {
                var dtDet = _repo.GetDetailBtbTerpadu(_selectedNoBtb, _selectedGudang, _selectedSumber);
                _dgvDetail.DataSource = dtDet;

                string[] visible = { "kode_barang", "nama_barang", "qty_input", "satuan_input", "qty_masuk_dasar", "satuan_dasar", "kode_rak_tujuan", "no_batch_atau_sn", "keterangan" };
                foreach (DataGridViewColumn c in _dgvDetail.Columns)
                    c.Visible = Array.IndexOf(visible, c.Name) >= 0;

                SetCol(_dgvDetail, "kode_barang", "Kode", 95);
                SetCol(_dgvDetail, "nama_barang", "Nama Barang", 205);
                SetCol(_dgvDetail, "qty_input", "Qty", 66, DataGridViewContentAlignment.MiddleRight, "#,##0.##");
                SetCol(_dgvDetail, "satuan_input", "Kemasan", 80);
                SetCol(_dgvDetail, "qty_masuk_dasar", "Masuk", 72, DataGridViewContentAlignment.MiddleRight, "#,##0.##");
                SetCol(_dgvDetail, "satuan_dasar", "Satuan", 68);
                SetCol(_dgvDetail, "kode_rak_tujuan", "Rak", 62);
                SetCol(_dgvDetail, "no_batch_atau_sn", "Batch / SN", 88);
                SetCol(_dgvDetail, "keterangan", "Catatan", 110);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Gagal memuat detail BTB:\n" + ex.Message, "Kesalahan", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void DgvBtb_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0) return;
            var col = _dgvBtb.Columns[e.ColumnIndex].Name;
            var val = e.Value?.ToString() ?? string.Empty;

            if (col == "asal_gudang")
            {
                e.CellStyle.ForeColor = UiTheme.GetGudangColor(val);
                e.CellStyle.Font = UiTheme.FontBodyBold;
            }
            else if (col == "sumber")
            {
                e.CellStyle.Font = UiTheme.FontSmallBold;
                if (val == "PURCHASING") e.CellStyle.ForeColor = UiTheme.Emerald;
                else if (val == "APP OBAT") e.CellStyle.ForeColor = UiTheme.Info;
                else e.CellStyle.ForeColor = UiTheme.Warning;
            }
            else if (col == "exported_str")
            {
                e.CellStyle.Font = UiTheme.FontSmallBold;
                e.CellStyle.ForeColor = val == "BELUM" ? UiTheme.Warning : UiTheme.TextMuted;
            }
        }

        private DataRow GetSelectedDataRow()
        {
            if (_dgvBtb.CurrentRow?.DataBoundItem is DataRowView drv)
                return drv.Row;
            return null;
        }

        private void BtnTerima_Click(object sender, EventArgs e)
        {
            using (var dlg = new FrmTerimaBarang())
            {
                if (dlg.ShowDialog(this) == DialogResult.OK)
                    LoadList();
            }
        }

        private void BtnCetakBtb_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(_selectedNoBtb)) return;
            try
            {
                var model = _repo.GetHeaderDanDetailUntukCetak(_selectedNoBtb, _selectedGudang, _selectedSumber, GetSelectedDataRow());
                if (model != null) DocumentPrintService.CetakBuktiTerimaBarang(model);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Gagal mencetak BTB:\n" + ex.Message, "Kesalahan", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnCetakStiker_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(_selectedNoBtb)) return;
            try
            {
                var model = _repo.GetHeaderDanDetailUntukCetak(_selectedNoBtb, _selectedGudang, _selectedSumber, GetSelectedDataRow());
                if (model != null) DocumentPrintService.CetakStikerBarcodeBtb(model);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Gagal mencetak stiker barcode:\n" + ex.Message, "Kesalahan", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnHapus_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(_selectedNoBtb)) return;
            if (!string.Equals(_selectedSumber, "PURCHASING", StringComparison.OrdinalIgnoreCase))
            {
                MessageBox.Show("BTB ini berasal dari aplikasi gudang eksternal. Hapus atau ubah langsung dari aplikasi gudang asalnya.",
                    "Info", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            var confirm = MessageBox.Show(
                $"Hapus BTB {_selectedNoBtb}?\n\nStok di gudang {_selectedGudang} akan otomatis dikurangi kembali dan sisa OP/PP dibuka lagi.",
                "Konfirmasi Hapus BTB",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning);
            if (confirm != DialogResult.Yes) return;

            try
            {
                _repo.HapusBtbAtomik(_selectedNoBtb);
                LoadList();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Gagal menghapus BTB:\n" + ex.Message, "Kesalahan", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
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
