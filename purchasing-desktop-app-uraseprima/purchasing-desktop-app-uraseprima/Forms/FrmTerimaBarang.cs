using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;
using Guna.UI2.WinForms;
using PurchasingUP.Adapters;
using PurchasingUP.Core;
using PurchasingUP.Models;
using PurchasingUP.Repositories;
using PurchasingUP.Services;

namespace PurchasingUP.Forms
{
    public class FrmTerimaBarang : Form
    {
        private readonly BtbRepository _btbRepo = new BtbRepository();
        private readonly SupplierRepository _suppRepo = new SupplierRepository();

        private readonly List<BtbDetailModel> _btbItems = new List<BtbDetailModel>();
        private DataTable _dtOpAktif;
        private DataTable _dtSourceGrid;

        public string CreatedNoBtb { get; private set; }

        private Guna2ComboBox _cmbGudang;
        private Guna2TextBox _txtNoBtb;
        private DateTimePicker _dtpTanggal;
        private Guna2ComboBox _cmbOpAktif;
        private Guna2ComboBox _cmbSupplier;
        private Guna2TextBox _txtSuratJalan;
        private Guna2TextBox _txtPenerima;
        private Guna2TextBox _txtCatatan;

        // Area pilih / scan barang
        private Guna2TextBox _txtScanAtauCari;
        private Label _lblSourceTitle;
        private DataGridView _dgvSource;

        // Input baris masuk
        private int? _selIdOpDet;
        private int? _selIdPpDet;
        private int? _selIdBarang;
        private int? _selKodeSatuanId;
        private string _selKodeBarang;
        private string _selNamaBarang;
        private string _selSatuanDasar = "PCS";
        private string _selSatuanKemasan = "";
        private decimal _selKonversiDefault = 1m;
        private decimal _selHargaDefault = 0m;
        private string _selNoPp;

        private Label _lblSelectedItem;
        private Guna2TextBox _txtQtyIn;
        private Guna2ComboBox _cmbSatuanIn;
        private Guna2TextBox _txtRak;
        private Guna2TextBox _txtBatch;
        private Label _lblMasukDasar;

        private DataGridView _dgvBtbItems;
        private Label _lblFooterInfo;

        public FrmTerimaBarang()
        {
            InitializeUi();
            LoadSuppliers();
            LoadGudangOptions();
        }

        private void InitializeUi()
        {
            AutoScaleMode = AutoScaleMode.None;
            Text = "Terima Barang (BTB)";
            StartPosition = FormStartPosition.CenterParent;
            Size = new Size(1080, 740);
            MinimumSize = new Size(980, 660);
            BackColor = UiTheme.Canvas;
            Font = UiTheme.FontBody;

            // Header
            var pnlHeader = new Panel
            {
                Dock = DockStyle.Top,
                Height = 56,
                BackColor = UiTheme.NavyDark
            };
            pnlHeader.Controls.Add(new Label
            {
                Text = "Terima Barang (BTB) — Update Stok Otomatis",
                Font = UiTheme.FontPageTitle,
                ForeColor = Color.White,
                AutoSize = true,
                Location = new Point(20, 14)
            });

            // Footer
            var pnlFooter = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 56,
                BackColor = UiTheme.CardBg,
                Padding = new Padding(20, 10, 20, 10)
            };
            pnlFooter.Paint += (s, e) =>
            {
                using (var pen = new Pen(UiTheme.Border, 1))
                    e.Graphics.DrawLine(pen, 0, 0, pnlFooter.Width, 0);
            };

            _lblFooterInfo = new Label
            {
                Dock = DockStyle.Left,
                AutoSize = true,
                Font = UiTheme.FontCardTitle,
                ForeColor = UiTheme.NavyDark,
                Padding = new Padding(0, 8, 0, 0),
                Text = "0 item diterima"
            };

            var btnBatal = MakeFooterBtn("Batal", UiTheme.TextMuted, 86);
            btnBatal.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };

            var btnSimpanStiker = MakeFooterBtn("Simpan && Stiker", UiTheme.Info, 134);
            btnSimpanStiker.Click += (s, e) => SimpanBtb(cetakBtb: false, cetakStiker: true);

            var btnSimpanCetak = MakeFooterBtn("Simpan && Cetak", UiTheme.NavyDark, 134);
            btnSimpanCetak.Click += (s, e) => SimpanBtb(cetakBtb: true, cetakStiker: false);

            var btnSimpan = MakeFooterBtn("Simpan BTB", UiTheme.Emerald, 118);
            btnSimpan.Click += (s, e) => SimpanBtb(cetakBtb: false, cetakStiker: false);

            pnlFooter.Controls.Add(_lblFooterInfo);
            pnlFooter.Controls.Add(btnSimpan);
            pnlFooter.Controls.Add(new Panel { Dock = DockStyle.Right, Width = 8 });
            pnlFooter.Controls.Add(btnSimpanCetak);
            pnlFooter.Controls.Add(new Panel { Dock = DockStyle.Right, Width = 8 });
            pnlFooter.Controls.Add(btnSimpanStiker);
            pnlFooter.Controls.Add(new Panel { Dock = DockStyle.Right, Width = 8 });
            pnlFooter.Controls.Add(btnBatal);

            // Body
            var pnlMain = new Panel { Dock = DockStyle.Fill, Padding = new Padding(16) };
            var tlp = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 3
            };
            tlp.RowStyles.Add(new RowStyle(SizeType.Absolute, 134)); // Header BTB
            tlp.RowStyles.Add(new RowStyle(SizeType.Absolute, 250)); // Sumber OP / Scan Barcode
            tlp.RowStyles.Add(new RowStyle(SizeType.Percent, 100));  // Keranjang BTB
            pnlMain.Controls.Add(tlp);

            // --- ROW 0: Header BTB ---
            var cardInfo = UiTheme.CreateCardPanel();
            cardInfo.Size = new Size(1030, 124);
            cardInfo.Dock = DockStyle.Fill;
            cardInfo.Padding = new Padding(14, 8, 14, 8);
            cardInfo.Margin = new Padding(0, 0, 0, 10);

            cardInfo.Controls.Add(MakeLabel("Gudang *", 14, 8));
            _cmbGudang = new Guna2ComboBox
            {
                Location = new Point(14, 26),
                Size = new Size(115, 34),
                BorderRadius = 6,
                BorderColor = UiTheme.Border,
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = UiTheme.FontBody
            };
            _cmbGudang.SelectedIndexChanged += (s, e) => OnGudangChanged();
            cardInfo.Controls.Add(_cmbGudang);

            cardInfo.Controls.Add(MakeLabel("No. BTB", 140, 8));
            _txtNoBtb = MakeTextBox(140, 26, 165, "Otomatis");
            cardInfo.Controls.Add(_txtNoBtb);

            cardInfo.Controls.Add(MakeLabel("Tanggal", 316, 8));
            _dtpTanggal = new DateTimePicker
            {
                Location = new Point(316, 28),
                Size = new Size(118, 32),
                Format = DateTimePickerFormat.Short,
                Value = DateTime.Today
            };
            _dtpTanggal.ValueChanged += (s, e) => RefreshNomorBtb();
            cardInfo.Controls.Add(_dtpTanggal);

            cardInfo.Controls.Add(MakeLabel("Referensi OP (Opsional)", 446, 8));
            _cmbOpAktif = new Guna2ComboBox
            {
                Location = new Point(446, 26),
                Size = new Size(275, 34),
                BorderRadius = 6,
                BorderColor = UiTheme.Border,
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = UiTheme.FontSmall
            };
            _cmbOpAktif.SelectedIndexChanged += (s, e) => OnOpChanged();
            cardInfo.Controls.Add(_cmbOpAktif);

            cardInfo.Controls.Add(MakeLabel("No. Surat Jalan", 732, 8));
            _txtSuratJalan = MakeTextBox(732, 26, 282, "No. SJ dari supplier");
            _txtSuratJalan.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            cardInfo.Controls.Add(_txtSuratJalan);

            // Baris 2 Header
            cardInfo.Controls.Add(MakeLabel("Supplier *", 14, 68));
            _cmbSupplier = new Guna2ComboBox
            {
                Location = new Point(14, 86),
                Size = new Size(292, 34),
                BorderRadius = 6,
                BorderColor = UiTheme.Border,
                DropDownStyle = ComboBoxStyle.DropDown,
                AutoCompleteSource = AutoCompleteSource.ListItems,
                AutoCompleteMode = AutoCompleteMode.SuggestAppend,
                Font = UiTheme.FontBody
            };
            cardInfo.Controls.Add(_cmbSupplier);

            cardInfo.Controls.Add(MakeLabel("Penerima", 316, 68));
            _txtPenerima = MakeTextBox(316, 86, 175, "Nama penerima");
            _txtPenerima.Text = UserSession.NamaLengkap;
            cardInfo.Controls.Add(_txtPenerima);

            cardInfo.Controls.Add(MakeLabel("Catatan", 502, 68));
            _txtCatatan = MakeTextBox(502, 86, 512, "Catatan penerimaan (opsional)");
            _txtCatatan.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            cardInfo.Controls.Add(_txtCatatan);

            tlp.Controls.Add(cardInfo, 0, 0);

            // --- ROW 1: Pilih Barang dari OP / Scan Barcode ---
            var cardSrc = UiTheme.CreateCardPanel();
            cardSrc.Size = new Size(1030, 240);
            cardSrc.Dock = DockStyle.Fill;
            cardSrc.Padding = new Padding(12);
            cardSrc.Margin = new Padding(0, 0, 0, 10);

            var pnlSrcTop = new Panel { Size = new Size(1006, 40), Dock = DockStyle.Top, Height = 40, Padding = new Padding(0, 0, 0, 6) };
            _lblSourceTitle = new Label
            {
                Text = "Scan Barcode / Pilih Barang dari Katalog",
                Font = UiTheme.FontCardTitle,
                ForeColor = UiTheme.NavyDark,
                AutoSize = true,
                Location = new Point(0, 6)
            };
            pnlSrcTop.Controls.Add(_lblSourceTitle);

            var btnScanCari = new Guna2Button
            {
                Text = "Cari / Scan",
                Size = new Size(92, 32),
                BorderRadius = 6,
                FillColor = UiTheme.Slate,
                ForeColor = Color.White,
                Font = UiTheme.FontSmallBold,
                Dock = DockStyle.Right,
                Cursor = Cursors.Hand
            };
            btnScanCari.Click += (s, e) => ExecuteScanOrSearch();

            _txtScanAtauCari = MakeTextBox(0, 0, 260, "Scan barcode / ketik kode-nama + Enter");
            _txtScanAtauCari.Dock = DockStyle.Right;
            _txtScanAtauCari.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.SuppressKeyPress = true;
                    ExecuteScanOrSearch();
                }
            };
            pnlSrcTop.Controls.Add(_txtScanAtauCari);
            pnlSrcTop.Controls.Add(new Panel { Dock = DockStyle.Right, Width = 6 });
            pnlSrcTop.Controls.Add(btnScanCari);

            // Panel input qty masuk di bagian bawah cardSrc
            var pnlInputBar = new Panel { Size = new Size(1006, 68), Dock = DockStyle.Bottom, Height = 68, Padding = new Padding(0, 6, 0, 0) };
            _lblSelectedItem = new Label
            {
                Location = new Point(0, 4),
                Size = new Size(650, 20),
                Font = UiTheme.FontSmallBold,
                ForeColor = UiTheme.NavyDark,
                Text = "Pilih baris barang di atas atau scan barcode"
            };
            pnlInputBar.Controls.Add(_lblSelectedItem);

            _lblMasukDasar = new Label
            {
                Location = new Point(660, 4),
                Size = new Size(340, 20),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                TextAlign = ContentAlignment.MiddleRight,
                Font = UiTheme.FontSmallBold,
                ForeColor = UiTheme.Emerald,
                Text = ""
            };
            pnlInputBar.Controls.Add(_lblMasukDasar);

            pnlInputBar.Controls.Add(MakeLabel("Qty Datang:", 0, 36));
            _txtQtyIn = MakeTextBox(78, 28, 90, "0");
            _txtQtyIn.TextChanged += (s, e) => UpdateMasukDasarPreview();
            pnlInputBar.Controls.Add(_txtQtyIn);

            pnlInputBar.Controls.Add(MakeLabel("Satuan:", 178, 36));
            _cmbSatuanIn = new Guna2ComboBox
            {
                Location = new Point(230, 28),
                Size = new Size(155, 34),
                BorderRadius = 6,
                BorderColor = UiTheme.Border,
                DropDownStyle = ComboBoxStyle.DropDown,
                Font = UiTheme.FontSmall
            };
            _cmbSatuanIn.SelectedIndexChanged += (s, e) => UpdateMasukDasarPreview();
            _cmbSatuanIn.TextChanged += (s, e) => UpdateMasukDasarPreview();
            pnlInputBar.Controls.Add(_cmbSatuanIn);

            pnlInputBar.Controls.Add(MakeLabel("Rak:", 398, 36));
            _txtRak = MakeTextBox(430, 28, 105, "Kode rak");
            pnlInputBar.Controls.Add(_txtRak);

            pnlInputBar.Controls.Add(MakeLabel("Batch/SN:", 548, 36));
            _txtBatch = MakeTextBox(616, 28, 165, "Opsional");
            pnlInputBar.Controls.Add(_txtBatch);

            var btnMasukkan = new Guna2Button
            {
                Text = "+ Terima Item",
                Location = new Point(866, 28),
                Size = new Size(140, 34),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                BorderRadius = 6,
                FillColor = UiTheme.Emerald,
                HoverState = { FillColor = UiTheme.EmeraldHover },
                ForeColor = Color.White,
                Font = UiTheme.FontSmallBold,
                Cursor = Cursors.Hand
            };
            btnMasukkan.Click += BtnMasukkan_Click;
            pnlInputBar.Controls.Add(btnMasukkan);

            _dgvSource = new DataGridView { Dock = DockStyle.Fill };
            UiTheme.StyleDataGridView(_dgvSource);
            _dgvSource.ColumnHeadersHeight = 30;
            _dgvSource.RowTemplate.Height = 28;
            _dgvSource.CellClick += DgvSource_CellClick;

            cardSrc.Controls.Add(_dgvSource);
            cardSrc.Controls.Add(pnlSrcTop);
            cardSrc.Controls.Add(pnlInputBar);
            _dgvSource.BringToFront();
            tlp.Controls.Add(cardSrc, 0, 1);

            // --- ROW 2: Keranjang BTB ---
            var cardList = UiTheme.CreateCardPanel();
            cardList.Dock = DockStyle.Fill;
            cardList.Padding = new Padding(12);

            var pnlListTop = new Panel { Dock = DockStyle.Top, Height = 36, Padding = new Padding(0, 0, 0, 6) };
            pnlListTop.Controls.Add(new Label
            {
                Text = "Barang Masuk dalam BTB Ini",
                Font = UiTheme.FontCardTitle,
                ForeColor = UiTheme.NavyDark,
                AutoSize = true,
                Location = new Point(0, 4)
            });

            var btnHapus = new Guna2Button
            {
                Text = "Hapus Baris",
                Size = new Size(96, 28),
                BorderRadius = 5,
                FillColor = UiTheme.Danger,
                ForeColor = Color.White,
                Font = UiTheme.FontSmallBold,
                Dock = DockStyle.Right,
                Cursor = Cursors.Hand
            };
            btnHapus.Click += BtnHapusBaris_Click;
            pnlListTop.Controls.Add(btnHapus);

            _dgvBtbItems = new DataGridView { Dock = DockStyle.Fill };
            UiTheme.StyleDataGridView(_dgvBtbItems);
            _dgvBtbItems.ColumnHeadersHeight = 30;
            _dgvBtbItems.RowTemplate.Height = 28;

            cardList.Controls.Add(_dgvBtbItems);
            cardList.Controls.Add(pnlListTop);
            _dgvBtbItems.BringToFront();
            tlp.Controls.Add(cardList, 0, 2);

            Controls.Add(pnlMain);
            Controls.Add(pnlHeader);
            Controls.Add(pnlFooter);
            pnlMain.BringToFront();
        }

        private static Guna2Button MakeFooterBtn(string text, Color fill, int width)
        {
            return new Guna2Button
            {
                Text = text,
                Size = new Size(width, 36),
                BorderRadius = 6,
                FillColor = fill,
                ForeColor = Color.White,
                Font = UiTheme.FontSmallBold,
                Dock = DockStyle.Right,
                Cursor = Cursors.Hand
            };
        }

        private Label MakeLabel(string text, int x, int y)
        {
            return new Label
            {
                Text = text,
                Font = UiTheme.FontSmallBold,
                ForeColor = UiTheme.TextSecondary,
                AutoSize = true,
                Location = new Point(x, y)
            };
        }

        private Guna2TextBox MakeTextBox(int x, int y, int width, string placeholder)
        {
            return new Guna2TextBox
            {
                AutoScaleMode = AutoScaleMode.None,
                Font = UiTheme.FontBody,
                Location = new Point(x, y),
                Size = new Size(width, 34),
                BorderRadius = 6,
                BorderColor = UiTheme.Border,
                FocusedState = { BorderColor = UiTheme.NavyDark },
                PlaceholderText = placeholder
            };
        }

        private void LoadSuppliers()
        {
            try
            {
                var dt = _suppRepo.GetAllDataTable();
                var view = new DataView(dt) { RowFilter = "aktif = 1" };
                _cmbSupplier.DataSource = view;
                _cmbSupplier.DisplayMember = "nama_supplier";
                _cmbSupplier.ValueMember = "id_supplier";
                _cmbSupplier.SelectedIndex = -1;
            }
            catch { }
        }

        private void LoadGudangOptions()
        {
            _cmbGudang.Items.Clear();
            foreach (var a in GudangAdapterFactory.GetActiveAdapters(respectUserAccess: true))
                _cmbGudang.Items.Add(a.KodeGudang);

            if (_cmbGudang.Items.Count > 0)
                _cmbGudang.SelectedIndex = 0;
        }

        private void OnGudangChanged()
        {
            _btbItems.Clear();
            RefreshBtbItemsGrid();
            ClearSelectedInput();
            RefreshNomorBtb();
            LoadOpDropdown();
        }

        private void RefreshNomorBtb()
        {
            if (_cmbGudang.SelectedItem == null) return;
            try
            {
                _txtNoBtb.Text = _btbRepo.GenerateNextNoBtb(_cmbGudang.SelectedItem.ToString(), _dtpTanggal.Value.Date);
            }
            catch
            {
                _txtNoBtb.Text = string.Empty;
            }
        }

        private void LoadOpDropdown()
        {
            if (_cmbGudang.SelectedItem == null) return;
            _cmbOpAktif.Items.Clear();
            _cmbOpAktif.Items.Add("(Tanpa OP / Terima Langsung)");

            try
            {
                _dtOpAktif = _btbRepo.GetOpAktifUntukGudang(_cmbGudang.SelectedItem.ToString());
                foreach (DataRow r in _dtOpAktif.Rows)
                {
                    string noOp = r["no_op"]?.ToString();
                    string supp = r["nama_supplier"]?.ToString();
                    _cmbOpAktif.Items.Add($"{noOp} — {supp}");
                }
            }
            catch { }

            _cmbOpAktif.SelectedIndex = _cmbOpAktif.Items.Count > 1 ? 1 : 0;
        }

        private string GetSelectedNoOp()
        {
            if (_cmbOpAktif.SelectedIndex <= 0 || _dtOpAktif == null) return null;
            int idx = _cmbOpAktif.SelectedIndex - 1;
            if (idx >= 0 && idx < _dtOpAktif.Rows.Count)
                return _dtOpAktif.Rows[idx]["no_op"]?.ToString();
            return null;
        }

        private void OnOpChanged()
        {
            ClearSelectedInput();
            string noOp = GetSelectedNoOp();
            string gdg = _cmbGudang.SelectedItem?.ToString();
            if (string.IsNullOrEmpty(gdg)) return;

            if (!string.IsNullOrEmpty(noOp))
            {
                // Auto isi supplier dari OP
                int idx = _cmbOpAktif.SelectedIndex - 1;
                if (idx >= 0 && idx < _dtOpAktif.Rows.Count)
                {
                    var rOp = _dtOpAktif.Rows[idx];
                    if (rOp["id_supplier"] != DBNull.Value)
                        _cmbSupplier.SelectedValue = Convert.ToInt32(rOp["id_supplier"]);
                    else
                        _cmbSupplier.Text = rOp["nama_supplier"]?.ToString() ?? "";
                }

                _lblSourceTitle.Text = $"Item OP {noOp} yang Belum Diterima (klik baris untuk terima parsial/penuh)";
                _dtSourceGrid = _btbRepo.GetItemOpSiapTerima(noOp, gdg);
                _dgvSource.DataSource = _dtSourceGrid;

                string[] vis = { "no_pengajuan", "kode_barang", "nama_barang", "qty_order_dasar", "qty_diterima_dasar", "sisa_dasar", "satuan_dasar" };
                foreach (DataGridViewColumn c in _dgvSource.Columns) c.Visible = Array.IndexOf(vis, c.Name) >= 0;

                SetCol(_dgvSource, "no_pengajuan", "No. PP", 115);
                SetCol(_dgvSource, "kode_barang", "Kode", 95);
                SetCol(_dgvSource, "nama_barang", "Nama Barang", 220);
                SetCol(_dgvSource, "qty_order_dasar", "Order", 70, DataGridViewContentAlignment.MiddleRight, "#,##0.##");
                SetCol(_dgvSource, "qty_diterima_dasar", "Sudah Masuk", 82, DataGridViewContentAlignment.MiddleRight, "#,##0.##");
                SetCol(_dgvSource, "sisa_dasar", "Sisa", 70, DataGridViewContentAlignment.MiddleRight, "#,##0.##");
                SetCol(_dgvSource, "satuan_dasar", "Satuan", 55);
            }
            else
            {
                _lblSourceTitle.Text = $"Katalog Barang {gdg} (atau scan barcode di kanan)";
                LoadKatalogSource("");
            }
        }

        private void LoadKatalogSource(string keyword)
        {
            string gdg = _cmbGudang.SelectedItem?.ToString();
            if (string.IsNullOrEmpty(gdg)) return;

            var adp = GudangAdapterFactory.GetAdapter(gdg);
            _dtSourceGrid = adp.CariMasterBarang(keyword, hanyaStokKritis: false, limit: 150);
            _dgvSource.DataSource = _dtSourceGrid;

            string[] vis = { "kode_barang", "nama_barang", "stok_saat_ini", "satuan_dasar", "kode_rak", "barcode" };
            foreach (DataGridViewColumn c in _dgvSource.Columns) c.Visible = Array.IndexOf(vis, c.Name) >= 0;

            SetCol(_dgvSource, "kode_barang", "Kode", 95);
            SetCol(_dgvSource, "nama_barang", "Nama Barang", 220);
            SetCol(_dgvSource, "stok_saat_ini", "Stok", 70, DataGridViewContentAlignment.MiddleRight, "#,##0.##");
            SetCol(_dgvSource, "satuan_dasar", "Satuan", 58);
            SetCol(_dgvSource, "kode_rak", "Rak", 68);
            SetCol(_dgvSource, "barcode", "Barcode", 110);
        }

        private void ExecuteScanOrSearch()
        {
            string kw = _txtScanAtauCari.Text.Trim();
            string gdg = _cmbGudang.SelectedItem?.ToString();
            if (string.IsNullOrEmpty(gdg)) return;

            // Cek apakah cocok persis barcode / kode barang (scan barcode Kassen KS-601)
            if (!string.IsNullOrEmpty(kw))
            {
                var adp = GudangAdapterFactory.GetAdapter(gdg);
                var exact = adp.CariByKodeAtauBarcode(kw);
                if (exact != null)
                {
                    SelectFromCatalogDto(exact);
                    _txtScanAtauCari.SelectAll();
                    return;
                }
            }

            // Jika bukan exact barcode, cari di katalog / filter OP
            if (string.IsNullOrEmpty(GetSelectedNoOp()))
            {
                LoadKatalogSource(kw);
            }
            else if (_dtSourceGrid != null)
            {
                string esc = DbHelper.EscapeRowFilterLike(kw);
                _dtSourceGrid.DefaultView.RowFilter = string.IsNullOrEmpty(esc)
                    ? ""
                    : $"kode_barang LIKE '%{esc}%' OR nama_barang LIKE '%{esc}%'";
            }
        }

        private void DgvSource_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;
            var r = _dgvSource.Rows[e.RowIndex];

            if (!string.IsNullOrEmpty(GetSelectedNoOp()))
            {
                // Dari item OP
                _selIdOpDet = Convert.ToInt32(r.Cells["id_op_detail"].Value);
                _selIdPpDet = r.Cells["id_pp_detail"].Value == DBNull.Value ? (int?)null : Convert.ToInt32(r.Cells["id_pp_detail"].Value);
                _selNoPp = r.Cells["no_pengajuan"].Value?.ToString();
                _selIdBarang = r.Cells["id_barang_gudang"].Value == DBNull.Value ? (int?)null : Convert.ToInt32(r.Cells["id_barang_gudang"].Value);
                _selKodeBarang = r.Cells["kode_barang"].Value?.ToString();
                _selNamaBarang = r.Cells["nama_barang"].Value?.ToString();
                _selSatuanDasar = r.Cells["satuan_dasar"].Value?.ToString() ?? "PCS";
                _selHargaDefault = Convert.ToDecimal(r.Cells["harga_satuan"].Value);

                decimal konv = Convert.ToDecimal(r.Cells["konversi_ke_dasar"].Value);
                if (konv <= 0m) konv = 1m;
                _selKonversiDefault = konv;
                _selSatuanKemasan = konv > 1m ? (r.Cells["satuan_input"].Value?.ToString() ?? "") : "";

                decimal sisa = Convert.ToDecimal(r.Cells["sisa_dasar"].Value);

                // Lookup info rak & kode_satuan dari adapter
                var dto = GudangAdapterFactory.GetAdapter(_cmbGudang.SelectedItem.ToString()).CariByKodeAtauBarcode(_selKodeBarang);
                _txtRak.Text = dto?.KodeRak ?? "";
                _selKodeSatuanId = dto?.KodeSatuanId;

                PopulateSatuanCombo(_selSatuanDasar, _selSatuanKemasan, _selKonversiDefault);
                _lblSelectedItem.Text = $"{_selKodeBarang} — {_selNamaBarang} (Sisa OP: {sisa:#,##0.##} {_selSatuanDasar})";
                _txtQtyIn.Text = sisa.ToString("0.##", CultureInfo.InvariantCulture);
                _txtQtyIn.Focus();
                _txtQtyIn.SelectAll();
            }
            else
            {
                // Dari katalog gudang
                var dto = new BarangKatalogDto
                {
                    IdBarangGudang = r.Cells["id_barang_gudang"].Value == DBNull.Value ? (int?)null : Convert.ToInt32(r.Cells["id_barang_gudang"].Value),
                    KodeBarang = r.Cells["kode_barang"].Value?.ToString(),
                    NamaBarang = r.Cells["nama_barang"].Value?.ToString(),
                    SatuanDasar = r.Cells["satuan_dasar"].Value?.ToString() ?? "PCS",
                    KodeSatuanId = r.Cells["kode_satuan_id"].Value == DBNull.Value ? (int?)null : Convert.ToInt32(r.Cells["kode_satuan_id"].Value),
                    SatuanKemasan = r.Cells["satuan_kemasan"].Value?.ToString(),
                    QtyPerKemasan = r.Cells["qty_per_kemasan"].Value == DBNull.Value ? 1m : Convert.ToDecimal(r.Cells["qty_per_kemasan"].Value),
                    KodeRak = r.Cells["kode_rak"].Value?.ToString()
                };
                SelectFromCatalogDto(dto);
            }
        }

        private void SelectFromCatalogDto(BarangKatalogDto dto)
        {
            _selIdOpDet = null;
            _selIdPpDet = null;
            _selNoPp = null;
            _selIdBarang = dto.IdBarangGudang;
            _selKodeSatuanId = dto.KodeSatuanId;
            _selKodeBarang = dto.KodeBarang;
            _selNamaBarang = dto.NamaBarang;
            _selSatuanDasar = string.IsNullOrWhiteSpace(dto.SatuanDasar) ? "PCS" : dto.SatuanDasar;
            _selSatuanKemasan = dto.SatuanKemasan ?? "";
            _selKonversiDefault = dto.QtyPerKemasan > 0m ? dto.QtyPerKemasan : 1m;
            _selHargaDefault = 0m;

            _txtRak.Text = dto.KodeRak ?? "";
            PopulateSatuanCombo(_selSatuanDasar, _selSatuanKemasan, _selKonversiDefault);
            _lblSelectedItem.Text = $"{_selKodeBarang} — {_selNamaBarang}";
            _txtQtyIn.Text = "1";
            _txtQtyIn.Focus();
            _txtQtyIn.SelectAll();
        }

        private void PopulateSatuanCombo(string satDasar, string satKemasan, decimal qtyPerKemasan)
        {
            _cmbSatuanIn.Items.Clear();
            _cmbSatuanIn.Items.Add(satDasar);
            if (!string.IsNullOrWhiteSpace(satKemasan) &&
                !string.Equals(satKemasan, satDasar, StringComparison.OrdinalIgnoreCase) &&
                qtyPerKemasan > 1m)
            {
                _cmbSatuanIn.Items.Add($"{satKemasan} ({qtyPerKemasan:#,##0.##} {satDasar})");
            }
            _cmbSatuanIn.SelectedIndex = 0;
            UpdateMasukDasarPreview();
        }

        private decimal GetSelectedKonversi(out string satInClean)
        {
            string sel = _cmbSatuanIn.Text.Trim();
            if (!string.IsNullOrWhiteSpace(_selSatuanKemasan) &&
                _selKonversiDefault > 1m &&
                sel.StartsWith(_selSatuanKemasan, StringComparison.OrdinalIgnoreCase) &&
                sel.Contains("("))
            {
                satInClean = _selSatuanKemasan;
                return _selKonversiDefault;
            }
            satInClean = string.IsNullOrWhiteSpace(sel) ? _selSatuanDasar : sel;
            return 1m;
        }

        private void UpdateMasukDasarPreview()
        {
            if (TryParseDecimal(_txtQtyIn.Text, out decimal q) && q > 0m)
            {
                decimal konv = GetSelectedKonversi(out _);
                _lblMasukDasar.Text = $"Masuk Stok: {q * konv:#,##0.##} {_selSatuanDasar}";
            }
            else
            {
                _lblMasukDasar.Text = string.Empty;
            }
        }

        private void BtnMasukkan_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(_selNamaBarang))
            {
                MessageBox.Show("Pilih barang terlebih dahulu.", "Validasi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (!TryParseDecimal(_txtQtyIn.Text, out decimal qtyIn) || qtyIn <= 0m)
            {
                MessageBox.Show("Qty datang harus lebih dari 0.", "Validasi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                _txtQtyIn.Focus();
                return;
            }

            decimal konv = GetSelectedKonversi(out string satIn);
            decimal qtyDasar = Math.Round(qtyIn * konv, 2);

            _btbItems.Add(new BtbDetailModel
            {
                IdOpDetail = _selIdOpDet,
                IdPpDetail = _selIdPpDet,
                IdBarangGudang = _selIdBarang,
                KodeSatuanId = _selKodeSatuanId,
                KodeBarang = _selKodeBarang ?? "-",
                NamaBarang = _selNamaBarang,
                KodeRakTujuan = _txtRak.Text.Trim(),
                QtyInput = qtyIn,
                SatuanInput = satIn,
                KonversiKeDasar = konv,
                QtyMasukDasar = qtyDasar,
                SatuanDasar = _selSatuanDasar,
                HargaSatuan = _selHargaDefault,
                NoBatchAtauSn = _txtBatch.Text.Trim()
            });

            RefreshBtbItemsGrid();
            ClearSelectedInput();
            _txtScanAtauCari.Focus();
        }

        private void BtnHapusBaris_Click(object sender, EventArgs e)
        {
            if (_dgvBtbItems.CurrentRow == null) return;
            int idx = _dgvBtbItems.CurrentRow.Index;
            if (idx >= 0 && idx < _btbItems.Count)
            {
                _btbItems.RemoveAt(idx);
                RefreshBtbItemsGrid();
            }
        }

        private void ClearSelectedInput()
        {
            _selIdOpDet = null;
            _selIdPpDet = null;
            _selIdBarang = null;
            _selKodeSatuanId = null;
            _selKodeBarang = null;
            _selNamaBarang = null;
            _lblSelectedItem.Text = "Pilih baris barang di atas atau scan barcode";
            _lblMasukDasar.Text = "";
            _txtQtyIn.Text = "";
            _txtRak.Text = "";
            _txtBatch.Text = "";
        }

        private void RefreshBtbItemsGrid()
        {
            var dt = new DataTable();
            dt.Columns.Add("Kode", typeof(string));
            dt.Columns.Add("Nama Barang", typeof(string));
            dt.Columns.Add("Qty Datang", typeof(string));
            dt.Columns.Add("Masuk Stok", typeof(string));
            dt.Columns.Add("Rak", typeof(string));
            dt.Columns.Add("Batch / SN", typeof(string));

            foreach (var it in _btbItems)
            {
                dt.Rows.Add(
                    it.KodeBarang,
                    it.NamaBarang,
                    $"{it.QtyInput:#,##0.##} {it.SatuanInput}",
                    $"{it.QtyMasukDasar:#,##0.##} {it.SatuanDasar}",
                    string.IsNullOrWhiteSpace(it.KodeRakTujuan) ? "-" : it.KodeRakTujuan,
                    string.IsNullOrWhiteSpace(it.NoBatchAtauSn) ? "-" : it.NoBatchAtauSn);
            }

            _dgvBtbItems.DataSource = dt;
            SetCol(_dgvBtbItems, "Kode", "Kode", 95);
            SetCol(_dgvBtbItems, "Nama Barang", "Nama Barang", 220);
            SetCol(_dgvBtbItems, "Qty Datang", "Qty Datang", 90);
            SetCol(_dgvBtbItems, "Masuk Stok", "Masuk Stok", 95);
            SetCol(_dgvBtbItems, "Rak", "Rak", 68);
            SetCol(_dgvBtbItems, "Batch / SN", "Batch / SN", 100);

            _lblFooterInfo.Text = $"{_btbItems.Count} item siap masuk stok {_cmbGudang.SelectedItem}";
        }

        private void SimpanBtb(bool cetakBtb, bool cetakStiker)
        {
            if (_cmbGudang.SelectedItem == null)
            {
                MessageBox.Show("Pilih gudang penerima terlebih dahulu.", "Validasi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string namaSupp = _cmbSupplier.Text.Trim();
            if (string.IsNullOrWhiteSpace(namaSupp))
            {
                MessageBox.Show("Supplier wajib diisi.", "Validasi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                _cmbSupplier.Focus();
                return;
            }

            if (_btbItems.Count == 0)
            {
                MessageBox.Show("Masukkan minimal 1 item barang diterima.", "Validasi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            int? idSupp = null;
            if (_cmbSupplier.SelectedItem is DataRowView drv && drv["id_supplier"] != DBNull.Value)
                idSupp = Convert.ToInt32(drv["id_supplier"]);

            Cursor = Cursors.WaitCursor;
            try
            {
                string gdg = _cmbGudang.SelectedItem.ToString();
                var header = new BtbHeaderModel
                {
                    NoBtb = _txtNoBtb.Text.Trim(),
                    AsalGudang = gdg,
                    TanggalBtb = _dtpTanggal.Value.Date,
                    NoOp = GetSelectedNoOp(),
                    NoPengajuan = _selNoPp,
                    IdSupplier = idSupp,
                    NamaSupplier = namaSupp,
                    NoSuratJalan = _txtSuratJalan.Text.Trim(),
                    GudangTujuanLabel = gdg,
                    DiterimaOleh = _txtPenerima.Text.Trim(),
                    Keterangan = _txtCatatan.Text.Trim(),
                    Details = _btbItems
                };

                CreatedNoBtb = _btbRepo.SimpanBtbAtomik(header);

                var fullModel = _btbRepo.GetHeaderDanDetailUntukCetak(CreatedNoBtb, gdg, "PURCHASING");
                if (cetakBtb && fullModel != null)
                    DocumentPrintService.CetakBuktiTerimaBarang(fullModel);
                if (cetakStiker && fullModel != null)
                    DocumentPrintService.CetakStikerBarcodeBtb(fullModel);

                MessageBox.Show($"BTB {CreatedNoBtb} berhasil disimpan & stok gudang {gdg} otomatis bertambah.",
                    "Sukses", MessageBoxButtons.OK, MessageBoxIcon.Information);
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Gagal menyimpan BTB (seluruh transaksi otomatis di-rollback):\n" + ex.Message,
                    "Kesalahan", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                Cursor = Cursors.Default;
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

        private static bool TryParseDecimal(string raw, out decimal value)
        {
            value = 0m;
            if (string.IsNullOrWhiteSpace(raw)) return false;
            return decimal.TryParse(raw.Trim().Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out value);
        }
    }
}
