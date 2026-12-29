using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using Guna.UI2.WinForms;
using PurchasingUP.Adapters;
using PurchasingUP.Core;
using PurchasingUP.Models;
using PurchasingUP.Repositories;
using PurchasingUP.Services;

namespace PurchasingUP.Modules
{
    public class UcKeluarBarang : UserControl
    {
        private readonly BkbRepository _repo = new BkbRepository();
        private readonly PurchasingReportService _reportSvc = new PurchasingReportService();
        private readonly AccurateXmlExportService _xmlSvc = new AccurateXmlExportService();

        private Guna2DateTimePicker _dtpDari;
        private Guna2DateTimePicker _dtpSampai;
        private Guna2ComboBox _cmbGudang;
        private Guna2TextBox _txtCari;

        private DataGridView _dgvBkb;
        private DataGridView _dgvDetail;
        private Label _lblDetailTitle;
        private Label _lblFooter;

        private DataTable _dtBkb;
        private string _selectedNoBkb;
        private string _selectedGudang;
        private string _selectedSumber;

        public UcKeluarBarang()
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

            // TOP CARD: Daftar BKB Terpadu Semua Gudang
            var cardTop = UiTheme.CreateCardPanel();
            cardTop.Dock = DockStyle.Fill;
            cardTop.Margin = new Padding(0, 0, 0, 12);

            // Toolbar 2 baris yang lega, simetris, dan anti-terpotong di semua ukuran layar
            var pnlTool = new Panel { Dock = DockStyle.Top, Height = 88, Padding = new Padding(0, 0, 0, 10) };

            // Baris 1: Pencarian (kiri, lebar fleksibel) + Tombol Aksi (kanan)
            var pnlRow1 = new Panel { Dock = DockStyle.Top, Height = 40 };

            var pnlSearchWrap = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 2, 16, 0), BackColor = Color.Transparent };
            _txtCari = UiTheme.CreateSearchBox(0, 0, 320, "Cari No. BKB, Bagian, Penerima, Barang...", _ => LoadList());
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

            var btnCetak = UiTheme.CreateSecondaryButton("Cetak BKB", 104, 34, UiIcon.Print);
            btnCetak.Margin = new Padding(6, 0, 0, 0);
            btnCetak.Click += BtnCetakBkb_Click;

            var btnExcel = UiTheme.CreateGhostButton("Rekap Excel", 112, 34, UiIcon.Excel);
            btnExcel.Margin = new Padding(6, 0, 0, 0);
            btnExcel.Click += BtnExportExcel_Click;

            var btnXml = UiTheme.CreateGhostButton("Export XML", 108, 34, UiIcon.Xml);
            btnXml.Margin = new Padding(6, 0, 0, 0);
            btnXml.Click += BtnExportXmlSingle_Click;

            var btnRefresh = UiTheme.CreateGhostButton("Muat Ulang", 108, 34, UiIcon.Refresh);
            btnRefresh.Margin = new Padding(6, 0, 0, 0);
            btnRefresh.Click += (s, e) => LoadList();

            flwActions.Controls.Add(btnCetak);
            flwActions.Controls.Add(btnExcel);
            flwActions.Controls.Add(btnXml);
            flwActions.Controls.Add(btnRefresh);

            pnlRow1.Controls.Add(pnlSearchWrap);
            pnlRow1.Controls.Add(flwActions);
            pnlSearchWrap.BringToFront();

            // Baris 2: Filter Periode & Gudang dengan ukuran lega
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

            _cmbGudang = UiTheme.CreateComboBox(408, 4, 108, editable: false, smallFont: true);
            _cmbGudang.SelectedIndexChanged += (s, e) => LoadList();
            pnlRow2.Controls.Add(_cmbGudang);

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

            _dgvBkb = new DataGridView { Dock = DockStyle.Fill };
            UiTheme.StyleDataGridView(_dgvBkb);
            _dgvBkb.CellClick += DgvBkb_CellClick;
            _dgvBkb.CellFormatting += DgvBkb_CellFormatting;

            cardTop.Controls.Add(_dgvBkb);
            cardTop.Controls.Add(pnlTool);
            cardTop.Controls.Add(_lblFooter);
            _dgvBkb.BringToFront();
            tlp.Controls.Add(cardTop, 0, 0);

            // BOTTOM CARD: Rincian Barang Keluar
            var cardBottom = UiTheme.CreateCardPanel();
            cardBottom.Dock = DockStyle.Fill;

            var pnlDetHeader = new Panel { Dock = DockStyle.Top, Height = 34 };
            _lblDetailTitle = new Label
            {
                Text = "Rincian Barang Keluar",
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
            if (_cmbGudang.SelectedItem == null) return;

            Cursor = Cursors.WaitCursor;
            try
            {
                _dtBkb = _repo.GetDaftarBkbTerpadu(
                    _dtpDari.Value.Date,
                    _dtpSampai.Value.Date,
                    _cmbGudang.SelectedItem.ToString(),
                    _txtCari.Text.Trim());

                _dgvBkb.DataSource = _dtBkb;
                FormatBkbGrid();

                int obatCnt = 0, engCnt = 0, whCnt = 0;
                foreach (DataRow r in _dtBkb.Rows)
                {
                    string g = r["asal_gudang"]?.ToString() ?? "";
                    if (g == "OBAT") obatCnt++;
                    else if (g == "ENG") engCnt++;
                    else if (g == "WH") whCnt++;
                }

                _lblFooter.Text = $"{_dtBkb.Rows.Count:N0} dokumen BKB  (OBAT: {obatCnt}  ·  ENG: {engCnt}" +
                                  (whCnt > 0 ? $"  ·  WH: {whCnt}" : "") + ")";

                if (_dgvBkb.Rows.Count > 0)
                {
                    SelectRow(0);
                }
                else
                {
                    _selectedNoBkb = null;
                    _selectedGudang = null;
                    _selectedSumber = null;
                    _lblDetailTitle.Text = "Rincian Barang Keluar";
                    _dgvDetail.DataSource = null;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Gagal memuat BKB:\n" + ex.Message, "Kesalahan", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                Cursor = Cursors.Default;
            }
        }

        private void FormatBkbGrid()
        {
            if (_dgvBkb.Columns.Count == 0) return;

            string[] visible = { "no_bkb", "asal_gudang", "tgl_bkb_str", "bagian_tujuan", "penerima", "referensi", "jml_item", "keperluan", "exported_str" };
            foreach (DataGridViewColumn c in _dgvBkb.Columns)
            {
                c.Visible = Array.IndexOf(visible, c.Name) >= 0;
                c.SortMode = DataGridViewColumnSortMode.NotSortable;
            }

            SetCol(_dgvBkb, "no_bkb", "No. BKB", 132);
            SetFixedBkbCol("asal_gudang", "Gdg", 60, DataGridViewContentAlignment.MiddleCenter);
            SetFixedBkbCol("tgl_bkb_str", "Tanggal", 92);
            SetCol(_dgvBkb, "bagian_tujuan", "Bagian / Dept", 132);
            SetCol(_dgvBkb, "penerima", "Penerima", 120);
            SetFixedBkbCol("referensi", "Referensi", 88);
            SetFixedBkbCol("jml_item", "Item", 58, DataGridViewContentAlignment.MiddleCenter);
            SetCol(_dgvBkb, "keperluan", "Keperluan", 150);
            SetFixedBkbCol("exported_str", "Export", 74, DataGridViewContentAlignment.MiddleCenter);
        }

        private void SetFixedBkbCol(string name, string header, int width,
            DataGridViewContentAlignment align = DataGridViewContentAlignment.MiddleLeft)
        {
            if (!_dgvBkb.Columns.Contains(name)) return;
            var c = _dgvBkb.Columns[name];
            c.HeaderText = header;
            c.AutoSizeMode = DataGridViewAutoSizeColumnMode.None;
            c.Width = width;
            c.DefaultCellStyle.Alignment = align;
        }

        private void DgvBkb_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0) SelectRow(e.RowIndex);
        }

        private void SelectRow(int rowIndex)
        {
            var r = _dgvBkb.Rows[rowIndex];
            _selectedNoBkb = r.Cells["no_bkb"].Value?.ToString();
            _selectedGudang = r.Cells["asal_gudang"].Value?.ToString();
            _selectedSumber = r.Cells["sumber"].Value?.ToString();

            if (string.IsNullOrWhiteSpace(_selectedNoBkb)) return;

            _lblDetailTitle.Text = $"Rincian BKB — {_selectedNoBkb} ({_selectedSumber})";

            try
            {
                var dtDet = _repo.GetDetailBkbTerpadu(_selectedNoBkb, _selectedGudang);
                _dgvDetail.DataSource = dtDet;

                string[] visible = { "kode_barang", "nama_barang", "qty_keluar", "satuan", "kode_rak", "keterangan" };
                foreach (DataGridViewColumn c in _dgvDetail.Columns)
                    c.Visible = Array.IndexOf(visible, c.Name) >= 0;

                SetCol(_dgvDetail, "kode_barang", "Kode", 108);
                SetCol(_dgvDetail, "nama_barang", "Nama Barang", 250);
                SetCol(_dgvDetail, "qty_keluar", "Qty Keluar", 82, DataGridViewContentAlignment.MiddleRight, "#,##0.##");
                SetCol(_dgvDetail, "satuan", "Satuan", 74);
                SetCol(_dgvDetail, "kode_rak", "Rak", 70);
                SetCol(_dgvDetail, "keterangan", "Keterangan", 150);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Gagal memuat detail BKB:\n" + ex.Message, "Kesalahan", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void DgvBkb_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0) return;
            var col = _dgvBkb.Columns[e.ColumnIndex].Name;
            var val = e.Value?.ToString() ?? string.Empty;

            if (col == "asal_gudang")
            {
                e.CellStyle.ForeColor = UiTheme.GetGudangColor(val);
                e.CellStyle.Font = UiTheme.FontBodyBold;
            }
            else if (col == "exported_str")
            {
                e.CellStyle.Font = UiTheme.FontSmallBold;
                e.CellStyle.ForeColor = val == "SUDAH" ? UiTheme.Emerald : UiTheme.Warning;
            }
        }

        private DataRow GetSelectedDataRow()
        {
            if (_dgvBkb.CurrentRow?.DataBoundItem is DataRowView drv)
                return drv.Row;
            return null;
        }

        private void BtnCetakBkb_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(_selectedNoBkb)) return;
            try
            {
                var model = _repo.GetHeaderDanDetailUntukCetak(_selectedNoBkb, _selectedGudang, GetSelectedDataRow());
                if (model != null) DocumentPrintService.CetakBuktiKeluarBarang(model);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Gagal mencetak BKB:\n" + ex.Message, "Kesalahan", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnExportExcel_Click(object sender, EventArgs e)
        {
            if (_cmbGudang.SelectedItem == null) return;
            string gdg = _cmbGudang.SelectedItem.ToString();

            Cursor = Cursors.WaitCursor;
            try
            {
                var data = _reportSvc.AmbilDataRekapBkb(_dtpDari.Value.Date, _dtpSampai.Value.Date, gdg, _txtCari.Text.Trim());
                Cursor = Cursors.Default;

                if (data.Count == 0)
                {
                    MessageBox.Show("Tidak ada data BKB untuk di-export.", "Info", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                using (var sfd = new SaveFileDialog
                {
                    Filter = "Excel Workbook (*.xlsx)|*.xlsx",
                    FileName = $"Rekap_BKB_{gdg}_{DateTime.Now:yyyyMMdd}.xlsx"
                })
                {
                    if (sfd.ShowDialog(this) != DialogResult.OK) return;
                    _reportSvc.ExportRekapBkbExcel(data, _dtpDari.Value.Date, _dtpSampai.Value.Date, gdg, sfd.FileName);
                    AuditService.Log("EXPORT_EXCEL_BKB", gdg == "SEMUA" ? null : gdg, System.IO.Path.GetFileName(sfd.FileName), $"Export Rekap BKB Excel ({data.Count} BKB)");
                }
            }
            catch (Exception ex)
            {
                Cursor = Cursors.Default;
                MessageBox.Show("Gagal export Excel BKB:\n" + ex.Message, "Kesalahan", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnExportXmlSingle_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(_selectedNoBkb) || string.IsNullOrWhiteSpace(_selectedGudang)) return;

            var model = _repo.GetHeaderDanDetailUntukCetak(_selectedNoBkb, _selectedGudang, GetSelectedDataRow());
            if (model == null || model.Details.Count == 0)
            {
                MessageBox.Show("BKB terpilih tidak memiliki rincian item.", "Info", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            using (var sfd = new SaveFileDialog
            {
                Filter = "ACCURATE XML (*.xml)|*.xml",
                FileName = $"ACCURATE_BKB_{_selectedGudang}_{_selectedNoBkb}.xml",
                Title = $"Export XML ACCURATE BKB ({_selectedGudang})"
            })
            {
                if (sfd.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    var res = _xmlSvc.ExportBkbListToXml(_selectedGudang, new List<BkbHeaderModel> { model }, sfd.FileName);
                    LoadList();
                    MessageBox.Show(
                        $"Export XML BKB berhasil!\n\nNo. BKB : {_selectedNoBkb}\nGudang  : {_selectedGudang}\nItem    : {res.TotalItemLines} baris\nFile    : {res.FilePath}",
                        "Export XML Sukses",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Gagal export XML BKB:\n" + ex.Message, "Gagal Export", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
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
