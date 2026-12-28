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

        private DateTimePicker _dtpDari;
        private DateTimePicker _dtpSampai;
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

            var pnlTool = new Panel { Dock = DockStyle.Top, Height = 50, Padding = new Padding(0, 2, 0, 12) };

            _dtpDari = new DateTimePicker
            {
                Location = new Point(0, 5),
                Size = new Size(106, 32),
                Format = DateTimePickerFormat.Short,
                Value = DateTime.Today.AddMonths(-6)
            };
            _dtpDari.ValueChanged += (s, e) => LoadList();
            pnlTool.Controls.Add(_dtpDari);

            _dtpSampai = new DateTimePicker
            {
                Location = new Point(112, 5),
                Size = new Size(106, 32),
                Format = DateTimePickerFormat.Short,
                Value = DateTime.Today
            };
            _dtpSampai.ValueChanged += (s, e) => LoadList();
            pnlTool.Controls.Add(_dtpSampai);

            _cmbGudang = new Guna2ComboBox
            {
                Location = new Point(224, 2),
                Size = new Size(104, 34),
                BorderRadius = 6,
                BorderColor = UiTheme.Border,
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = UiTheme.FontSmall
            };
            _cmbGudang.SelectedIndexChanged += (s, e) => LoadList();
            pnlTool.Controls.Add(_cmbGudang);

            _txtCari = new Guna2TextBox
            {
                AutoScaleMode = AutoScaleMode.None,
                Font = UiTheme.FontSmall,
                Location = new Point(334, 2),
                Size = new Size(210, 34),
                BorderRadius = 6,
                BorderColor = UiTheme.Border,
                PlaceholderText = "Cari BKB, Bagian, Penerima, Barang..."
            };
            _txtCari.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; LoadList(); } };
            pnlTool.Controls.Add(_txtCari);

            // Tombol aksi kanan
            var flwActions = new FlowLayoutPanel
            {
                Dock = DockStyle.Right,
                AutoSize = true,
                FlowDirection = FlowDirection.RightToLeft,
                WrapContents = false,
                BackColor = Color.Transparent
            };

            var btnCetak = MakeBtn("Cetak BKB", UiTheme.NavyDark, 92);
            btnCetak.Click += BtnCetakBkb_Click;

            var btnExcel = MakeBtn("Rekap Excel", UiTheme.Emerald, 102);
            btnExcel.Click += BtnExportExcel_Click;

            var btnXml = MakeBtn("Export XML", UiTheme.Info, 96);
            btnXml.Click += BtnExportXmlSingle_Click;

            var btnRefresh = MakeBtn("Muat Ulang", UiTheme.Slate, 92);
            btnRefresh.Click += (s, e) => LoadList();

            flwActions.Controls.Add(btnCetak);
            flwActions.Controls.Add(btnExcel);
            flwActions.Controls.Add(btnXml);
            flwActions.Controls.Add(btnRefresh);
            pnlTool.Controls.Add(flwActions);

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
                c.Visible = Array.IndexOf(visible, c.Name) >= 0;

            SetCol(_dgvBkb, "no_bkb", "No. BKB", 132);
            SetCol(_dgvBkb, "asal_gudang", "Gdg", 62, DataGridViewContentAlignment.MiddleCenter);
            SetCol(_dgvBkb, "tgl_bkb_str", "Tanggal", 84);
            SetCol(_dgvBkb, "bagian_tujuan", "Bagian / Dept", 136);
            SetCol(_dgvBkb, "penerima", "Penerima", 126);
            SetCol(_dgvBkb, "referensi", "Referensi", 80);
            SetCol(_dgvBkb, "jml_item", "Item", 58, DataGridViewContentAlignment.MiddleCenter);
            if (_dgvBkb.Columns.Contains("jml_item"))
            {
                _dgvBkb.Columns["jml_item"].AutoSizeMode = DataGridViewAutoSizeColumnMode.None;
                _dgvBkb.Columns["jml_item"].Width = 56;
                _dgvBkb.Columns["jml_item"].SortMode = DataGridViewColumnSortMode.NotSortable;
            }
            SetCol(_dgvBkb, "keperluan", "Keperluan", 160);
            SetCol(_dgvBkb, "exported_str", "Export", 70, DataGridViewContentAlignment.MiddleCenter);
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
