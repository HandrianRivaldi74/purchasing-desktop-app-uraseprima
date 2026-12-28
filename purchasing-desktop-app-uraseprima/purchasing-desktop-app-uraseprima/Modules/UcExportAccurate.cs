using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using Guna.UI2.WinForms;
using PurchasingUP.Adapters;
using PurchasingUP.Core;
using PurchasingUP.Forms;
using PurchasingUP.Models;
using PurchasingUP.Repositories;
using PurchasingUP.Services;

namespace PurchasingUP.Modules
{
    public class UcExportAccurate : UserControl
    {
        private readonly AccurateXmlExportService _xmlService = new AccurateXmlExportService();
        private readonly PurchasingReportService _reportService = new PurchasingReportService();
        private readonly GudangConfigRepository _gudangRepo = new GudangConfigRepository();
        private readonly BtbRepository _btbRepo = new BtbRepository();
        private readonly BkbRepository _bkbRepo = new BkbRepository();
        private readonly ReturPembelianRepository _returRepo = new ReturPembelianRepository();

        private Guna2Button _btnTabXml;
        private Guna2Button _btnTabLaporan;
        private Guna2Button _btnTabRetur;
        private Panel _pnlTabHost;

        // Tab 1: XML ACCURATE
        private Panel _pnlXml;
        private Guna2ComboBox _cmbXmlJenis;
        private Guna2ComboBox _cmbXmlGudang;
        private DateTimePicker _dtpXmlDari;
        private DateTimePicker _dtpXmlSampai;
        private Guna2CheckBox _chkBelumExport;
        private Label _lblAccConfigInfo;
        private DataGridView _dgvXmlBtb;
        private DataTable _dtXml;

        // Tab 2: Laporan Excel/PDF
        private Panel _pnlLap;
        private Guna2ComboBox _cmbLapJenis;
        private Guna2ComboBox _cmbLapGudang;
        private DateTimePicker _dtpLapDari;
        private DateTimePicker _dtpLapSampai;
        private Guna2TextBox _txtLapCari;
        private DataGridView _dgvLap;
        private Label _lblLapFooter;
        private List<BtbHeaderModel> _lapData = new List<BtbHeaderModel>();
        private List<BkbHeaderModel> _lapBkbData = new List<BkbHeaderModel>();

        // Tab 3: Retur Pembelian
        private Panel _pnlRetur;
        private Guna2ComboBox _cmbReturGudang;
        private Guna2TextBox _txtReturCari;
        private DataGridView _dgvRetur;
        private DataGridView _dgvReturDetail;
        private string _selectedNoRetur;

        public UcExportAccurate()
        {
            InitializeUi();
            SwitchTab("XML");
        }

        private void InitializeUi()
        {
            BackColor = UiTheme.Canvas;
            Font = UiTheme.FontBody;

            // Header Tab Strip bersih
            var pnlTabs = new Panel { Dock = DockStyle.Top, Height = 46, Padding = new Padding(0, 0, 0, 10) };

            _btnTabXml = MakeTabBtn("Export XML ACCURATE", 0, 176);
            _btnTabXml.Click += (s, e) => SwitchTab("XML");

            _btnTabLaporan = MakeTabBtn("Laporan Excel & PDF", 184, 166);
            _btnTabLaporan.Click += (s, e) => SwitchTab("LAPORAN");

            _btnTabRetur = MakeTabBtn("Retur Pembelian", 358, 146);
            _btnTabRetur.Click += (s, e) => SwitchTab("RETUR");

            pnlTabs.Controls.Add(_btnTabXml);
            pnlTabs.Controls.Add(_btnTabLaporan);
            pnlTabs.Controls.Add(_btnTabRetur);

            _pnlTabHost = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent };

            BuildTabXml();
            BuildTabLaporan();
            BuildTabRetur();

            Controls.Add(_pnlTabHost);
            Controls.Add(pnlTabs);
            _pnlTabHost.BringToFront();
        }

        private Guna2Button MakeTabBtn(string text, int x, int width)
        {
            return new Guna2Button
            {
                Text = text.Replace("&", "&&"),
                Location = new Point(x, 0),
                Size = new Size(width, 36),
                BorderRadius = 6,
                FillColor = UiTheme.CardBg,
                ForeColor = UiTheme.TextSecondary,
                BorderColor = UiTheme.Border,
                BorderThickness = 1,
                Font = UiTheme.FontSmallBold,
                Cursor = Cursors.Hand
            };
        }

        private void SwitchTab(string key)
        {
            StyleTab(_btnTabXml, key == "XML");
            StyleTab(_btnTabLaporan, key == "LAPORAN");
            StyleTab(_btnTabRetur, key == "RETUR");

            _pnlXml.Visible = key == "XML";
            _pnlLap.Visible = key == "LAPORAN";
            _pnlRetur.Visible = key == "RETUR";

            if (key == "XML") LoadXmlList();
            else if (key == "LAPORAN") LoadLaporanPreview();
            else if (key == "RETUR") LoadReturList();
        }

        private static void StyleTab(Guna2Button btn, bool active)
        {
            btn.FillColor = active ? UiTheme.NavyDark : UiTheme.CardBg;
            btn.ForeColor = active ? Color.White : UiTheme.TextSecondary;
            btn.BorderThickness = active ? 0 : 1;
        }

        // ==================== TAB 1: EXPORT XML ACCURATE 4.2 ====================
        private void BuildTabXml()
        {
            _pnlXml = UiTheme.CreateCardPanel();
            _pnlXml.Dock = DockStyle.Fill;

            var pnlTop = new Panel { Dock = DockStyle.Top, Height = 82 };

            _cmbXmlJenis = new Guna2ComboBox
            {
                Location = new Point(0, 4),
                Size = new Size(124, 34),
                BorderRadius = 6,
                BorderColor = UiTheme.Border,
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = UiTheme.FontSmallBold
            };
            _cmbXmlJenis.Items.AddRange(new object[] { "BTB (Masuk)", "BKB (Keluar)" });
            _cmbXmlJenis.SelectedIndex = 0;
            _cmbXmlJenis.SelectedIndexChanged += (s, e) => LoadXmlList();
            pnlTop.Controls.Add(_cmbXmlJenis);

            _cmbXmlGudang = new Guna2ComboBox
            {
                Location = new Point(130, 4),
                Size = new Size(92, 34),
                BorderRadius = 6,
                BorderColor = UiTheme.Border,
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = UiTheme.FontSmallBold
            };
            foreach (var a in GudangAdapterFactory.GetActiveAdapters(respectUserAccess: true))
                _cmbXmlGudang.Items.Add(a.KodeGudang);
            if (_cmbXmlGudang.Items.Count > 0) _cmbXmlGudang.SelectedIndex = 0;
            _cmbXmlGudang.SelectedIndexChanged += (s, e) => LoadXmlList();
            pnlTop.Controls.Add(_cmbXmlGudang);

            _dtpXmlDari = new DateTimePicker
            {
                Location = new Point(228, 7),
                Size = new Size(104, 32),
                Format = DateTimePickerFormat.Short,
                Value = DateTime.Today.AddMonths(-6)
            };
            _dtpXmlDari.ValueChanged += (s, e) => LoadXmlList();
            pnlTop.Controls.Add(_dtpXmlDari);

            _dtpXmlSampai = new DateTimePicker
            {
                Location = new Point(338, 7),
                Size = new Size(104, 32),
                Format = DateTimePickerFormat.Short,
                Value = DateTime.Today
            };
            _dtpXmlSampai.ValueChanged += (s, e) => LoadXmlList();
            pnlTop.Controls.Add(_dtpXmlSampai);

            _chkBelumExport = new Guna2CheckBox
            {
                Text = "Belum Export",
                Location = new Point(452, 12),
                AutoSize = true,
                Checked = true,
                Font = UiTheme.FontSmallBold,
                ForeColor = UiTheme.TextPrimary,
                CheckedState = { FillColor = UiTheme.Emerald, BorderColor = UiTheme.Emerald }
            };
            _chkBelumExport.CheckedChanged += (s, e) => LoadXmlList();
            pnlTop.Controls.Add(_chkBelumExport);

            var flwBtn = new FlowLayoutPanel
            {
                Dock = DockStyle.Right,
                AutoSize = true,
                FlowDirection = FlowDirection.RightToLeft,
                WrapContents = false,
                BackColor = Color.Transparent
            };

            var btnExport = new Guna2Button
            {
                Text = "Export XML ACCURATE",
                Size = new Size(162, 34),
                BorderRadius = 6,
                FillColor = UiTheme.Emerald,
                HoverState = { FillColor = UiTheme.EmeraldHover },
                ForeColor = Color.White,
                Font = UiTheme.FontSmallBold,
                Margin = new Padding(6, 4, 0, 0),
                Cursor = Cursors.Hand
            };
            btnExport.Click += BtnExportXml_Click;

            var btnToggleAll = new Guna2Button
            {
                Text = "Pilih Semua",
                Size = new Size(96, 34),
                BorderRadius = 6,
                FillColor = UiTheme.Slate,
                ForeColor = Color.White,
                Font = UiTheme.FontSmallBold,
                Margin = new Padding(6, 4, 0, 0),
                Cursor = Cursors.Hand
            };
            btnToggleAll.Click += (s, e) => ToggleSelectAllXml();

            flwBtn.Controls.Add(btnExport);
            flwBtn.Controls.Add(btnToggleAll);
            pnlTop.Controls.Add(flwBtn);

            _lblAccConfigInfo = new Label
            {
                Location = new Point(0, 48),
                AutoSize = true,
                Font = UiTheme.FontSmall,
                ForeColor = UiTheme.TextMuted,
                UseMnemonic = false
            };
            pnlTop.Controls.Add(_lblAccConfigInfo);

            _dgvXmlBtb = new DataGridView { Dock = DockStyle.Fill };
            UiTheme.StyleDataGridView(_dgvXmlBtb);
            _dgvXmlBtb.ReadOnly = false;
            _dgvXmlBtb.CellFormatting += DgvXml_CellFormatting;

            _pnlXml.Controls.Add(_dgvXmlBtb);
            _pnlXml.Controls.Add(pnlTop);
            _dgvXmlBtb.BringToFront();
            _pnlTabHost.Controls.Add(_pnlXml);
        }

        private bool IsXmlBkbMode => _cmbXmlJenis != null && _cmbXmlJenis.SelectedIndex == 1;

        private void LoadXmlList()
        {
            if (_cmbXmlGudang.SelectedItem == null) return;
            string gdg = _cmbXmlGudang.SelectedItem.ToString();
            bool isBkb = IsXmlBkbMode;

            var cfg = _gudangRepo.GetByKode(gdg);
            if (cfg != null)
            {
                bool ready = !string.IsNullOrWhiteSpace(cfg.AccurateBranchCode);
                _lblAccConfigInfo.ForeColor = ready ? UiTheme.Emerald : UiTheme.Warning;
                _lblAccConfigInfo.Text = ready
                    ? (isBkb
                        ? $"Target ACCURATE BKB ({gdg}): BranchCode {cfg.AccurateBranchCode} · Warehouse {cfg.AccurateWarehouseId ?? gdg} · Tipe DELIVERYORDER"
                        : $"Target ACCURATE BTB ({gdg}): BranchCode {cfg.AccurateBranchCode} · Warehouse {cfg.AccurateWarehouseId ?? gdg} · AP {cfg.AccurateApAccount ?? "-"} · Vendor {cfg.AccurateDefaultVend ?? "-"}")
                    : $"Perhatian: BranchCode ACCURATE untuk gudang {gdg} belum diisi — lengkapi dulu di menu Gudang.";
            }

            try
            {
                if (isBkb)
                {
                    _dtXml = _xmlService.GetBkbSiapExport(gdg, _dtpXmlDari.Value.Date, _dtpXmlSampai.Value.Date, _chkBelumExport.Checked);
                    _dgvXmlBtb.DataSource = _dtXml;

                    string[] vis = { "pilih", "no_bkb", "tgl_bkb_str", "bagian_tujuan", "penerima", "jml_item", "keperluan", "exported_str" };
                    foreach (DataGridViewColumn c in _dgvXmlBtb.Columns)
                    {
                        c.Visible = Array.IndexOf(vis, c.Name) >= 0;
                        c.ReadOnly = c.Name != "pilih";
                    }

                    SetCol(_dgvXmlBtb, "pilih", "Pilih", 54, DataGridViewContentAlignment.MiddleCenter);
                    if (_dgvXmlBtb.Columns.Contains("pilih")) _dgvXmlBtb.Columns["pilih"].DisplayIndex = 0;
                    SetCol(_dgvXmlBtb, "no_bkb", "No. BKB", 132);
                    SetCol(_dgvXmlBtb, "tgl_bkb_str", "Tanggal", 84);
                    SetCol(_dgvXmlBtb, "bagian_tujuan", "Bagian / Dept", 130);
                    SetCol(_dgvXmlBtb, "penerima", "Penerima", 130);
                    SetCol(_dgvXmlBtb, "jml_item", "Item", 50, DataGridViewContentAlignment.MiddleCenter);
                    SetCol(_dgvXmlBtb, "keperluan", "Keperluan", 170);
                    SetCol(_dgvXmlBtb, "exported_str", "Export", 72);
                }
                else
                {
                    _dtXml = _xmlService.GetBtbSiapExport(gdg, _dtpXmlDari.Value.Date, _dtpXmlSampai.Value.Date, _chkBelumExport.Checked);
                    _dgvXmlBtb.DataSource = _dtXml;

                    string[] vis = { "pilih", "no_btb", "tgl_btb_str", "no_op", "nama_supplier", "no_surat_jalan", "jml_item", "sumber", "exported_str" };
                    foreach (DataGridViewColumn c in _dgvXmlBtb.Columns)
                    {
                        c.Visible = Array.IndexOf(vis, c.Name) >= 0;
                        c.ReadOnly = c.Name != "pilih";
                    }

                    SetCol(_dgvXmlBtb, "pilih", "Pilih", 58, DataGridViewContentAlignment.MiddleCenter);
                    if (_dgvXmlBtb.Columns.Contains("pilih")) _dgvXmlBtb.Columns["pilih"].DisplayIndex = 0;
                    SetCol(_dgvXmlBtb, "no_btb", "No. BTB", 130);
                    SetCol(_dgvXmlBtb, "tgl_btb_str", "Tanggal", 84);
                    SetCol(_dgvXmlBtb, "no_op", "No. OP", 115);
                    SetCol(_dgvXmlBtb, "nama_supplier", "Supplier", 160);
                    SetCol(_dgvXmlBtb, "no_surat_jalan", "Surat Jalan", 95);
                    SetCol(_dgvXmlBtb, "jml_item", "Item", 54, DataGridViewContentAlignment.MiddleCenter);
                    SetCol(_dgvXmlBtb, "sumber", "Sumber", 84);
                    SetCol(_dgvXmlBtb, "exported_str", "Export", 74);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Gagal memuat daftar dokumen:\n" + ex.Message, "Kesalahan", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ToggleSelectAllXml()
        {
            if (_dtXml == null || !_dtXml.Columns.Contains("pilih")) return;
            bool anyUnchecked = false;
            foreach (DataRow r in _dtXml.Rows)
                if (!Convert.ToBoolean(r["pilih"])) { anyUnchecked = true; break; }

            foreach (DataRow r in _dtXml.Rows)
                r["pilih"] = anyUnchecked;
        }

        private void DgvXml_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0) return;
            var col = _dgvXmlBtb.Columns[e.ColumnIndex].Name;
            var val = e.Value?.ToString() ?? "";
            if (col == "exported_str")
            {
                e.CellStyle.Font = UiTheme.FontSmallBold;
                e.CellStyle.ForeColor = (val == "BELUM" || val == "-") ? UiTheme.Warning : UiTheme.Emerald;
            }
        }

        private void BtnExportXml_Click(object sender, EventArgs e)
        {
            if (_cmbXmlGudang.SelectedItem == null || _dtXml == null) return;
            _dgvXmlBtb.EndEdit();

            string gdg = _cmbXmlGudang.SelectedItem.ToString();

            if (IsXmlBkbMode)
            {
                var selectedBkbs = new List<BkbHeaderModel>();
                foreach (DataRow r in _dtXml.Rows)
                {
                    if (!Convert.ToBoolean(r["pilih"])) continue;
                    var full = _bkbRepo.GetHeaderDanDetailUntukCetak(r["no_bkb"].ToString(), gdg, r);
                    if (full != null) selectedBkbs.Add(full);
                }

                if (selectedBkbs.Count == 0)
                {
                    MessageBox.Show("Centang minimal 1 BKB untuk di-export.", "Validasi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                using (var sfd = new SaveFileDialog
                {
                    Filter = "ACCURATE XML (*.xml)|*.xml",
                    FileName = $"ACCURATE_BKB_{gdg}_{DateTime.Now:yyyyMMdd_HHmm}.xml",
                    Title = $"Simpan File XML ACCURATE BKB ({gdg})"
                })
                {
                    if (sfd.ShowDialog(this) != DialogResult.OK) return;

                    Cursor = Cursors.WaitCursor;
                    try
                    {
                        var res = _xmlService.ExportBkbListToXml(gdg, selectedBkbs, sfd.FileName);
                        LoadXmlList();
                        MessageBox.Show(
                            $"Export XML BKB ACCURATE berhasil!\n\nGudang : {gdg}\nBKB    : {res.TotalBtb} dokumen ({res.TotalItemLines} baris item)\nFile   : {res.FilePath}\n\nImpor melalui ACCURATE 4.2 → File → Export Import Transaction.",
                            "Export XML Sukses",
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Information);
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show("Gagal export XML BKB ACCURATE:\n" + ex.Message, "Gagal Export", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                    finally
                    {
                        Cursor = Cursors.Default;
                    }
                }
                return;
            }

            var selectedModels = new List<BtbHeaderModel>();

            foreach (DataRow r in _dtXml.Rows)
            {
                if (!Convert.ToBoolean(r["pilih"])) continue;
                var full = _btbRepo.GetHeaderDanDetailUntukCetak(r["no_btb"].ToString(), gdg, r["sumber"].ToString(), r);
                if (full != null) selectedModels.Add(full);
            }

            if (selectedModels.Count == 0)
            {
                MessageBox.Show("Centang minimal 1 BTB untuk di-export.", "Validasi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            using (var sfd = new SaveFileDialog
            {
                Filter = "ACCURATE XML (*.xml)|*.xml",
                FileName = $"ACCURATE_BTB_{gdg}_{DateTime.Now:yyyyMMdd_HHmm}.xml",
                Title = $"Simpan File XML ACCURATE ({gdg})"
            })
            {
                if (sfd.ShowDialog(this) != DialogResult.OK) return;

                Cursor = Cursors.WaitCursor;
                try
                {
                    var res = _xmlService.ExportBtbListToXml(gdg, selectedModels, sfd.FileName);
                    LoadXmlList();
                    MessageBox.Show(
                        $"Export XML ACCURATE berhasil!\n\nGudang : {gdg}\nBTB    : {res.TotalBtb} dokumen ({res.TotalItemLines} baris item)\nFile   : {res.FilePath}\n\nImpor melalui ACCURATE 4.2 → File → Export Import Transaction.",
                        "Export XML Sukses",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Gagal export XML ACCURATE:\n" + ex.Message, "Gagal Export", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                finally
                {
                    Cursor = Cursors.Default;
                }
            }
        }

        // ==================== TAB 2: LAPORAN EXCEL & PDF ====================
        private void BuildTabLaporan()
        {
            _pnlLap = UiTheme.CreateCardPanel();
            _pnlLap.Dock = DockStyle.Fill;
            _pnlLap.Visible = false;

            var pnlTop = new Panel { Dock = DockStyle.Top, Height = 50, Padding = new Padding(0, 2, 0, 12) };

            _cmbLapJenis = new Guna2ComboBox
            {
                Location = new Point(0, 2),
                Size = new Size(124, 34),
                BorderRadius = 6,
                BorderColor = UiTheme.Border,
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = UiTheme.FontSmallBold
            };
            _cmbLapJenis.Items.AddRange(new object[] { "Rekap BTB", "Rekap BKB" });
            _cmbLapJenis.SelectedIndex = 0;
            _cmbLapJenis.SelectedIndexChanged += (s, e) => LoadLaporanPreview();
            pnlTop.Controls.Add(_cmbLapJenis);

            _cmbLapGudang = new Guna2ComboBox
            {
                Location = new Point(130, 2),
                Size = new Size(96, 34),
                BorderRadius = 6,
                BorderColor = UiTheme.Border,
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = UiTheme.FontSmall
            };
            _cmbLapGudang.Items.Add("SEMUA");
            foreach (var a in GudangAdapterFactory.GetActiveAdapters(respectUserAccess: true))
                _cmbLapGudang.Items.Add(a.KodeGudang);
            _cmbLapGudang.SelectedIndex = 0;
            _cmbLapGudang.SelectedIndexChanged += (s, e) => LoadLaporanPreview();
            pnlTop.Controls.Add(_cmbLapGudang);

            _dtpLapDari = new DateTimePicker { Location = new Point(232, 5), Size = new Size(104, 32), Format = DateTimePickerFormat.Short, Value = DateTime.Today.AddMonths(-6) };
            _dtpLapDari.ValueChanged += (s, e) => LoadLaporanPreview();
            pnlTop.Controls.Add(_dtpLapDari);

            _dtpLapSampai = new DateTimePicker { Location = new Point(342, 5), Size = new Size(104, 32), Format = DateTimePickerFormat.Short, Value = DateTime.Today };
            _dtpLapSampai.ValueChanged += (s, e) => LoadLaporanPreview();
            pnlTop.Controls.Add(_dtpLapSampai);

            _txtLapCari = new Guna2TextBox
            {
                AutoScaleMode = AutoScaleMode.None,
                Font = UiTheme.FontSmall,
                Location = new Point(452, 2),
                Size = new Size(170, 34),
                BorderRadius = 6,
                BorderColor = UiTheme.Border,
                PlaceholderText = "Filter supplier / bagian / barang..."
            };
            _txtLapCari.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; LoadLaporanPreview(); } };
            pnlTop.Controls.Add(_txtLapCari);

            var flwLap = new FlowLayoutPanel
            {
                Dock = DockStyle.Right,
                AutoSize = true,
                FlowDirection = FlowDirection.RightToLeft,
                WrapContents = false,
                BackColor = Color.Transparent
            };

            var btnExcel = new Guna2Button
            {
                Text = "Export Excel",
                Size = new Size(108, 34),
                BorderRadius = 6,
                FillColor = UiTheme.Emerald,
                ForeColor = Color.White,
                Font = UiTheme.FontSmallBold,
                Margin = new Padding(6, 0, 0, 0),
                Cursor = Cursors.Hand
            };
            btnExcel.Click += BtnExportExcel_Click;

            var btnPdf = new Guna2Button
            {
                Text = "Export PDF",
                Size = new Size(98, 34),
                BorderRadius = 6,
                FillColor = UiTheme.NavyDark,
                ForeColor = Color.White,
                Font = UiTheme.FontSmallBold,
                Margin = new Padding(6, 0, 0, 0),
                Cursor = Cursors.Hand
            };
            btnPdf.Click += BtnExportPdf_Click;

            flwLap.Controls.Add(btnExcel);
            flwLap.Controls.Add(btnPdf);
            pnlTop.Controls.Add(flwLap);

            _lblLapFooter = new Label { Dock = DockStyle.Bottom, Height = 24, Font = UiTheme.FontSmall, ForeColor = UiTheme.TextMuted };
            _dgvLap = new DataGridView { Dock = DockStyle.Fill };
            UiTheme.StyleDataGridView(_dgvLap);

            _pnlLap.Controls.Add(_dgvLap);
            _pnlLap.Controls.Add(pnlTop);
            _pnlLap.Controls.Add(_lblLapFooter);
            _dgvLap.BringToFront();
            _pnlTabHost.Controls.Add(_pnlLap);
        }

        private bool IsLapBkbMode => _cmbLapJenis != null && _cmbLapJenis.SelectedIndex == 1;

        private void LoadLaporanPreview()
        {
            if (_cmbLapGudang.SelectedItem == null) return;
            Cursor = Cursors.WaitCursor;
            try
            {
                if (IsLapBkbMode)
                {
                    _lapBkbData = _reportService.AmbilDataRekapBkb(
                        _dtpLapDari.Value.Date, _dtpLapSampai.Value.Date,
                        _cmbLapGudang.SelectedItem.ToString(), _txtLapCari.Text.Trim());

                    var dt = new DataTable();
                    dt.Columns.Add("Tanggal", typeof(string));
                    dt.Columns.Add("No. BKB", typeof(string));
                    dt.Columns.Add("Gudang", typeof(string));
                    dt.Columns.Add("Bagian / Dept", typeof(string));
                    dt.Columns.Add("Penerima", typeof(string));
                    dt.Columns.Add("Kode", typeof(string));
                    dt.Columns.Add("Nama Barang", typeof(string));
                    dt.Columns.Add("Qty Keluar", typeof(string));

                    int totalLines = 0;
                    foreach (var b in _lapBkbData)
                    {
                        foreach (var it in b.Details)
                        {
                            dt.Rows.Add(b.TanggalBkb.ToString("dd/MM/yyyy"), b.NoBkb, b.AsalGudang,
                                b.BagianTujuan ?? "-", b.Penerima ?? "-", it.KodeBarang, it.NamaBarang, $"{it.QtyKeluar:#,##0.##} {it.Satuan}");
                            totalLines++;
                        }
                    }

                    _dgvLap.DataSource = dt;
                    _lblLapFooter.Text = $"{_lapBkbData.Count:N0} dokumen BKB  ·  {totalLines:N0} baris barang";
                }
                else
                {
                    _lapData = _reportService.AmbilDataRekapBtb(
                        _dtpLapDari.Value.Date, _dtpLapSampai.Value.Date,
                        _cmbLapGudang.SelectedItem.ToString(), _txtLapCari.Text.Trim());

                    var dt = new DataTable();
                    dt.Columns.Add("Tanggal", typeof(string));
                    dt.Columns.Add("No. BTB", typeof(string));
                    dt.Columns.Add("Gudang", typeof(string));
                    dt.Columns.Add("Sumber", typeof(string));
                    dt.Columns.Add("Supplier", typeof(string));
                    dt.Columns.Add("Kode", typeof(string));
                    dt.Columns.Add("Nama Barang", typeof(string));
                    dt.Columns.Add("Qty Masuk", typeof(string));

                    int totalLines = 0;
                    foreach (var b in _lapData)
                    {
                        foreach (var it in b.Details)
                        {
                            dt.Rows.Add(b.TanggalBtb.ToString("dd/MM/yyyy"), b.NoBtb, b.AsalGudang, b.Sumber,
                                b.NamaSupplier ?? "-", it.KodeBarang, it.NamaBarang, $"{it.QtyMasukDasar:#,##0.##} {it.SatuanDasar}");
                            totalLines++;
                        }
                    }

                    _dgvLap.DataSource = dt;
                    _lblLapFooter.Text = $"{_lapData.Count:N0} dokumen BTB  ·  {totalLines:N0} baris barang";
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Gagal memuat rekap:\n" + ex.Message, "Kesalahan", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                Cursor = Cursors.Default;
            }
        }

        private void BtnExportExcel_Click(object sender, EventArgs e)
        {
            string gdg = _cmbLapGudang.SelectedItem.ToString();
            if (IsLapBkbMode)
            {
                if (_lapBkbData.Count == 0) { MessageBox.Show("Tidak ada data BKB untuk di-export.", "Info", MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
                using (var sfd = new SaveFileDialog { Filter = "Excel Workbook (*.xlsx)|*.xlsx", FileName = $"Rekap_BKB_{gdg}_{DateTime.Now:yyyyMMdd}.xlsx" })
                {
                    if (sfd.ShowDialog(this) != DialogResult.OK) return;
                    try
                    {
                        _reportService.ExportRekapBkbExcel(_lapBkbData, _dtpLapDari.Value.Date, _dtpLapSampai.Value.Date, gdg, sfd.FileName);
                        AuditService.Log("EXPORT_EXCEL_BKB", gdg == "SEMUA" ? null : gdg, System.IO.Path.GetFileName(sfd.FileName), $"Export Rekap BKB Excel ({_lapBkbData.Count} BKB)");
                    }
                    catch (Exception ex) { MessageBox.Show("Gagal export Excel BKB:\n" + ex.Message, "Kesalahan", MessageBoxButtons.OK, MessageBoxIcon.Error); }
                }
                return;
            }

            if (_lapData.Count == 0) { MessageBox.Show("Tidak ada data untuk di-export.", "Info", MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
            using (var sfd = new SaveFileDialog { Filter = "Excel Workbook (*.xlsx)|*.xlsx", FileName = $"Rekap_BTB_{gdg}_{DateTime.Now:yyyyMMdd}.xlsx" })
            {
                if (sfd.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    _reportService.ExportRekapExcel(_lapData, _dtpLapDari.Value.Date, _dtpLapSampai.Value.Date, gdg, sfd.FileName);
                    AuditService.Log("EXPORT_EXCEL", gdg == "SEMUA" ? null : gdg, System.IO.Path.GetFileName(sfd.FileName), $"Export Rekap Excel ({_lapData.Count} BTB)");
                }
                catch (Exception ex) { MessageBox.Show("Gagal export Excel:\n" + ex.Message, "Kesalahan", MessageBoxButtons.OK, MessageBoxIcon.Error); }
            }
        }

        private void BtnExportPdf_Click(object sender, EventArgs e)
        {
            string gdg = _cmbLapGudang.SelectedItem.ToString();
            if (IsLapBkbMode)
            {
                if (_lapBkbData.Count == 0) { MessageBox.Show("Tidak ada data BKB untuk di-export.", "Info", MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
                using (var sfd = new SaveFileDialog { Filter = "PDF Document (*.pdf)|*.pdf", FileName = $"Rekap_BKB_{gdg}_{DateTime.Now:yyyyMMdd}.pdf" })
                {
                    if (sfd.ShowDialog(this) != DialogResult.OK) return;
                    try
                    {
                        _reportService.ExportRekapBkbPdf(_lapBkbData, _dtpLapDari.Value.Date, _dtpLapSampai.Value.Date, gdg, sfd.FileName);
                        AuditService.Log("EXPORT_PDF_BKB", gdg == "SEMUA" ? null : gdg, System.IO.Path.GetFileName(sfd.FileName), $"Export Rekap BKB PDF ({_lapBkbData.Count} BKB)");
                    }
                    catch (Exception ex) { MessageBox.Show("Gagal export PDF BKB:\n" + ex.Message, "Kesalahan", MessageBoxButtons.OK, MessageBoxIcon.Error); }
                }
                return;
            }

            if (_lapData.Count == 0) { MessageBox.Show("Tidak ada data untuk di-export.", "Info", MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
            using (var sfd = new SaveFileDialog { Filter = "PDF Document (*.pdf)|*.pdf", FileName = $"Rekap_BTB_{gdg}_{DateTime.Now:yyyyMMdd}.pdf" })
            {
                if (sfd.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    _reportService.ExportRekapPdf(_lapData, _dtpLapDari.Value.Date, _dtpLapSampai.Value.Date, gdg, sfd.FileName);
                    AuditService.Log("EXPORT_PDF", gdg == "SEMUA" ? null : gdg, System.IO.Path.GetFileName(sfd.FileName), $"Export Rekap PDF ({_lapData.Count} BTB)");
                }
                catch (Exception ex) { MessageBox.Show("Gagal export PDF:\n" + ex.Message, "Kesalahan", MessageBoxButtons.OK, MessageBoxIcon.Error); }
            }
        }

        // ==================== TAB 3: RETUR PEMBELIAN ====================
        private void BuildTabRetur()
        {
            _pnlRetur = new Panel { Dock = DockStyle.Fill, Visible = false };

            var tlp = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2 };
            tlp.RowStyles.Add(new RowStyle(SizeType.Percent, 58));
            tlp.RowStyles.Add(new RowStyle(SizeType.Percent, 42));
            _pnlRetur.Controls.Add(tlp);

            var cardTop = UiTheme.CreateCardPanel();
            cardTop.Dock = DockStyle.Fill;
            cardTop.Margin = new Padding(0, 0, 0, 12);

            var pnlTop = new Panel { Dock = DockStyle.Top, Height = 50, Padding = new Padding(0, 2, 0, 12) };
            _cmbReturGudang = new Guna2ComboBox
            {
                Location = new Point(0, 2),
                Size = new Size(110, 34),
                BorderRadius = 6,
                BorderColor = UiTheme.Border,
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = UiTheme.FontSmall
            };
            _cmbReturGudang.Items.Add("SEMUA");
            foreach (var a in GudangAdapterFactory.GetActiveAdapters(respectUserAccess: true))
                _cmbReturGudang.Items.Add(a.KodeGudang);
            _cmbReturGudang.SelectedIndex = 0;
            _cmbReturGudang.SelectedIndexChanged += (s, e) => LoadReturList();
            pnlTop.Controls.Add(_cmbReturGudang);

            _txtReturCari = new Guna2TextBox
            {
                AutoScaleMode = AutoScaleMode.None,
                Font = UiTheme.FontSmall,
                Location = new Point(118, 2),
                Size = new Size(220, 34),
                BorderRadius = 6,
                BorderColor = UiTheme.Border,
                PlaceholderText = "Cari No. Retur, BTB, Supplier..."
            };
            _txtReturCari.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; LoadReturList(); } };
            pnlTop.Controls.Add(_txtReturCari);

            var flw = new FlowLayoutPanel { Dock = DockStyle.Right, AutoSize = true, FlowDirection = FlowDirection.RightToLeft, WrapContents = false };
            var btnBaru = new Guna2Button
            {
                Text = "+ Buat Retur",
                Size = new Size(106, 34),
                BorderRadius = 6,
                FillColor = UiTheme.Danger,
                ForeColor = Color.White,
                Font = UiTheme.FontSmallBold,
                Margin = new Padding(6, 0, 0, 0),
                Cursor = Cursors.Hand
            };
            btnBaru.Visible = UserSession.CanInputBtb;
            btnBaru.Click += (s, e) =>
            {
                using (var dlg = new FrmBuatRetur())
                    if (dlg.ShowDialog(this) == DialogResult.OK) LoadReturList();
            };

            var btnCetak = new Guna2Button
            {
                Text = "Cetak Retur",
                Size = new Size(98, 34),
                BorderRadius = 6,
                FillColor = UiTheme.NavyDark,
                ForeColor = Color.White,
                Font = UiTheme.FontSmallBold,
                Margin = new Padding(6, 0, 0, 0),
                Cursor = Cursors.Hand
            };
            btnCetak.Click += (s, e) =>
            {
                if (string.IsNullOrWhiteSpace(_selectedNoRetur)) return;
                var m = _returRepo.GetByNo(_selectedNoRetur);
                if (m != null) DocumentPrintService.CetakBuktiRetur(m);
            };

            flw.Controls.Add(btnBaru);
            flw.Controls.Add(btnCetak);
            pnlTop.Controls.Add(flw);

            _dgvRetur = new DataGridView { Dock = DockStyle.Fill };
            UiTheme.StyleDataGridView(_dgvRetur);
            _dgvRetur.CellClick += (s, e) => { if (e.RowIndex >= 0) SelectReturRow(e.RowIndex); };

            cardTop.Controls.Add(_dgvRetur);
            cardTop.Controls.Add(pnlTop);
            _dgvRetur.BringToFront();
            tlp.Controls.Add(cardTop, 0, 0);

            var cardBot = UiTheme.CreateCardPanel();
            cardBot.Dock = DockStyle.Fill;
            _dgvReturDetail = new DataGridView { Dock = DockStyle.Fill };
            UiTheme.StyleDataGridView(_dgvReturDetail);
            cardBot.Controls.Add(_dgvReturDetail);
            tlp.Controls.Add(cardBot, 0, 1);

            _pnlTabHost.Controls.Add(_pnlRetur);
        }

        private void LoadReturList()
        {
            if (_cmbReturGudang.SelectedItem == null) return;
            try
            {
                var dt = _returRepo.GetList(_cmbReturGudang.SelectedItem.ToString(), _txtReturCari.Text.Trim());
                _dgvRetur.DataSource = dt;

                SetCol(_dgvRetur, "no_retur", "No. Retur", 125);
                SetCol(_dgvRetur, "no_btb", "No. BTB", 125);
                SetCol(_dgvRetur, "asal_gudang", "Gdg", 56);
                SetCol(_dgvRetur, "tgl_retur", "Tanggal", 82);
                SetCol(_dgvRetur, "nama_supplier", "Supplier", 150);
                SetCol(_dgvRetur, "alasan_retur", "Alasan", 160);
                SetCol(_dgvRetur, "buka_op_label", "Buka OP", 68);
                SetCol(_dgvRetur, "jml_item", "Item", 48, DataGridViewContentAlignment.MiddleCenter);
                SetCol(_dgvRetur, "dibuat_oleh", "Petugas", 95);

                if (_dgvRetur.Rows.Count > 0) SelectReturRow(0);
                else { _selectedNoRetur = null; _dgvReturDetail.DataSource = null; }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Gagal memuat retur:\n" + ex.Message, "Kesalahan", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void SelectReturRow(int rowIndex)
        {
            _selectedNoRetur = _dgvRetur.Rows[rowIndex].Cells["no_retur"].Value?.ToString();
            if (string.IsNullOrWhiteSpace(_selectedNoRetur)) return;

            var dt = _returRepo.GetDetails(_selectedNoRetur);
            _dgvReturDetail.DataSource = dt;
            SetCol(_dgvReturDetail, "kode_barang", "Kode", 95);
            SetCol(_dgvReturDetail, "nama_barang", "Nama Barang", 220);
            SetCol(_dgvReturDetail, "qty_retur_dasar", "Qty Retur", 80, DataGridViewContentAlignment.MiddleRight, "#,##0.##");
            SetCol(_dgvReturDetail, "satuan_dasar", "Satuan", 65);
            SetCol(_dgvReturDetail, "kondisi_barang", "Kondisi", 110);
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
