using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using Guna.UI2.WinForms;
using PurchasingUP.Adapters;
using PurchasingUP.Core;
using PurchasingUP.Models;
using PurchasingUP.Repositories;
using PurchasingUP.Services;

namespace PurchasingUP.Forms
{
    public class FrmBuatPp : Form
    {
        private readonly PengajuanRepository _ppRepo = new PengajuanRepository();
        private readonly List<PengajuanDetailModel> _items = new List<PengajuanDetailModel>();
        private DataTable _dtKatalog;

        public string CreatedNoPp { get; private set; }

        private Guna2ComboBox _cmbGudang;
        private Guna2TextBox _txtNoPp;
        private Guna2DateTimePicker _dtpTanggal;
        private Guna2DateTimePicker _dtpButuh;
        private Guna2ComboBox _cmbPrioritas;
        private Guna2TextBox _txtPemohon;
        private Guna2TextBox _txtCatatan;

        // Pilih barang
        private Guna2TextBox _txtCariBarang;
        private DataGridView _dgvKatalog;

        // Input baris
        private int? _selIdBarang;
        private decimal? _selStok;
        private string _selSatuanDasar = "PCS";
        private string _selSatuanKemasan = "";
        private decimal _selQtyPerKemasan = 1m;

        private Guna2TextBox _txtKode;
        private Guna2TextBox _txtNama;
        private Guna2TextBox _txtQty;
        private Guna2ComboBox _cmbSatuanPakai;
        private Label _lblTotalDasar;
        private Guna2TextBox _txtSpek;
        private Guna2TextBox _txtKetItem;

        private DataGridView _dgvItems;
        private Label _lblItemCountBadge;
        private Label _lblFooterSummary;
        private Guna2Button _btnHapusBaris;

        public FrmBuatPp()
        {
            InitializeUi();
            LoadGudangOptions();
        }

        private void InitializeUi()
        {
            AutoScaleMode = AutoScaleMode.None;
            Text = "Buat Pengajuan Pembelian (PP)";
            StartPosition = FormStartPosition.CenterParent;
            Size = new Size(1060, 748);
            MinimumSize = new Size(980, 680);
            BackColor = UiTheme.Canvas;
            Font = UiTheme.FontBody;

            // Header bar elegan dengan garis aksen emerald
            var pnlHeader = UiTheme.CreateDialogHeader("Buat Pengajuan Pembelian (PP)", "PT. Urase Prima · Pengadaan");

            // Footer actions dengan hierarki tombol jelas (Ghost / Secondary / Primary)
            var pnlFooter = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 60,
                BackColor = UiTheme.CardBg,
                Padding = new Padding(20, 12, 20, 12)
            };
            pnlFooter.Paint += (s, e) =>
            {
                using (var pen = new Pen(UiTheme.Border, 1))
                    e.Graphics.DrawLine(pen, 0, 0, pnlFooter.Width, 0);
            };

            _lblFooterSummary = new Label
            {
                Dock = DockStyle.Left,
                AutoSize = true,
                Font = UiTheme.FontBodyBold,
                ForeColor = UiTheme.TextSecondary,
                Padding = new Padding(0, 8, 0, 0),
                Text = "0 item diajukan",
                UseMnemonic = false
            };

            var btnBatal = UiTheme.CreateGhostButton("Batal", 92, 36);
            btnBatal.Dock = DockStyle.Right;
            btnBatal.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };

            var btnSimpanCetak = UiTheme.CreateSecondaryButton("Simpan && Cetak", 138, 36);
            btnSimpanCetak.Dock = DockStyle.Right;
            btnSimpanCetak.Click += (s, e) => SimpanPp(cetakSetelahSimpan: true);

            var btnSimpan = UiTheme.CreatePrimaryButton("Simpan PP", 118, 36);
            btnSimpan.Dock = DockStyle.Right;
            btnSimpan.Click += (s, e) => SimpanPp(cetakSetelahSimpan: false);

            pnlFooter.Controls.Add(_lblFooterSummary);
            pnlFooter.Controls.Add(btnSimpan);
            pnlFooter.Controls.Add(new Panel { Dock = DockStyle.Right, Width = 8 });
            pnlFooter.Controls.Add(btnSimpanCetak);
            pnlFooter.Controls.Add(new Panel { Dock = DockStyle.Right, Width = 8 });
            pnlFooter.Controls.Add(btnBatal);

            // Main content
            var pnlMain = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(16)
            };

            var tlpMain = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 3
            };
            tlpMain.RowStyles.Add(new RowStyle(SizeType.Absolute, 146)); // Info Header PP (2 baris lega)
            tlpMain.RowStyles.Add(new RowStyle(SizeType.Absolute, 264)); // Katalog Barang + Detail Item
            tlpMain.RowStyles.Add(new RowStyle(SizeType.Percent, 100));  // Daftar Item PP
            pnlMain.Controls.Add(tlpMain);

            // --- ROW 0: Info Header PP (2 baris seimbang, bebas terpotong) ---
            var cardInfo = UiTheme.CreateCardPanel();
            cardInfo.Size = new Size(1012, 136);
            cardInfo.Dock = DockStyle.Fill;
            cardInfo.Padding = new Padding(16, 12, 16, 12);
            cardInfo.Margin = new Padding(0, 0, 0, 10);

            // Baris 1: Gudang, No. PP, Tanggal, Dibutuhkan, Prioritas, Pemohon
            cardInfo.Controls.Add(UiTheme.CreateFieldLabel("Gudang *", 16, 10));
            _cmbGudang = UiTheme.CreateComboBox(16, 29, 108);
            _cmbGudang.SelectedIndexChanged += (s, e) => OnGudangChanged();
            cardInfo.Controls.Add(_cmbGudang);

            cardInfo.Controls.Add(UiTheme.CreateFieldLabel("No. PP", 136, 10));
            _txtNoPp = UiTheme.CreateTextBox(136, 29, 174, "Otomatis", readOnly: false, mono: true);
            _txtNoPp.FillColor = UiTheme.InputReadOnlyBg;
            cardInfo.Controls.Add(_txtNoPp);

            cardInfo.Controls.Add(UiTheme.CreateFieldLabel("Tanggal", 322, 10));
            _dtpTanggal = UiTheme.CreateDatePicker(322, 29, 132, DateTime.Today);
            _dtpTanggal.ValueChanged += (s, e) => RefreshNomorPp();
            cardInfo.Controls.Add(_dtpTanggal);

            cardInfo.Controls.Add(UiTheme.CreateFieldLabel("Dibutuhkan", 466, 10));
            _dtpButuh = UiTheme.CreateDatePicker(466, 29, 132, DateTime.Today.AddDays(3));
            cardInfo.Controls.Add(_dtpButuh);

            cardInfo.Controls.Add(UiTheme.CreateFieldLabel("Prioritas", 610, 10));
            _cmbPrioritas = UiTheme.CreateComboBox(610, 29, 114);
            _cmbPrioritas.Items.AddRange(new object[] { "NORMAL", "URGENT" });
            _cmbPrioritas.SelectedIndex = 0;
            cardInfo.Controls.Add(_cmbPrioritas);

            cardInfo.Controls.Add(UiTheme.CreateFieldLabel("Pemohon", 736, 10));
            _txtPemohon = UiTheme.CreateTextBox(736, 29, 260, "Nama pemohon");
            _txtPemohon.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            _txtPemohon.Text = UserSession.NamaLengkap;
            cardInfo.Controls.Add(_txtPemohon);

            // Baris 2: Catatan Pengajuan (full width)
            cardInfo.Controls.Add(UiTheme.CreateFieldLabel("Catatan Pengajuan (Opsional)", 16, 72));
            _txtCatatan = UiTheme.CreateTextBox(16, 91, 980, "Tambahkan catatan keperluan, mesin, atau keterangan khusus bila ada...");
            _txtCatatan.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            cardInfo.Controls.Add(_txtCatatan);

            tlpMain.Controls.Add(cardInfo, 0, 0);

            // --- ROW 1: Split Katalog Barang (50%) + Detail Item (50%) ---
            var tlpPicker = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                Margin = new Padding(0, 0, 0, 10)
            };
            tlpPicker.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            tlpPicker.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));

            // Kiri: Katalog cepat
            var cardKatalog = UiTheme.CreateCardPanel();
            cardKatalog.Size = new Size(500, 254);
            cardKatalog.Dock = DockStyle.Fill;
            cardKatalog.Padding = new Padding(14, 12, 14, 12);
            cardKatalog.Margin = new Padding(0, 0, 8, 0);

            var pnlKatTitle = new Panel { Dock = DockStyle.Top, Height = 26 };
            pnlKatTitle.Controls.Add(new Label
            {
                Text = "Katalog Barang",
                Font = UiTheme.FontCardTitle,
                ForeColor = UiTheme.NavyDark,
                AutoSize = true,
                Location = new Point(0, 0),
                UseMnemonic = false
            });
            pnlKatTitle.Controls.Add(new Label
            {
                Text = "Klik item untuk memilih",
                Font = UiTheme.FontSmall,
                ForeColor = UiTheme.TextMuted,
                AutoSize = true,
                Dock = DockStyle.Right,
                Padding = new Padding(0, 2, 0, 0),
                UseMnemonic = false
            });

            var pnlCariBar = new Panel { Dock = DockStyle.Top, Height = 44, Padding = new Padding(0, 2, 0, 8) };
            var btnCari = new Guna2Button
            {
                Text = "Cari",
                Size = new Size(74, 34),
                BorderRadius = 6,
                FillColor = UiTheme.Slate,
                HoverState = { FillColor = UiTheme.NavyHover },
                ForeColor = Color.White,
                Font = UiTheme.FontSmallBold,
                Dock = DockStyle.Right,
                Cursor = Cursors.Hand
            };
            btnCari.Click += (s, e) => LoadKatalogBarang(_txtCariBarang.Text.Trim());

            _txtCariBarang = UiTheme.CreateTextBox(0, 0, 380, "Cari kode, nama barang, atau barcode...");
            _txtCariBarang.Dock = DockStyle.Fill;
            _txtCariBarang.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.SuppressKeyPress = true;
                    LoadKatalogBarang(_txtCariBarang.Text.Trim());
                }
            };
            pnlCariBar.Controls.Add(_txtCariBarang);
            pnlCariBar.Controls.Add(new Panel { Dock = DockStyle.Right, Width = 8 });
            pnlCariBar.Controls.Add(btnCari);
            _txtCariBarang.BringToFront();

            _dgvKatalog = new DataGridView { Dock = DockStyle.Fill };
            UiTheme.StyleDataGridView(_dgvKatalog);
            _dgvKatalog.ColumnHeadersHeight = 32;
            _dgvKatalog.RowTemplate.Height = 30;
            _dgvKatalog.CellClick += DgvKatalog_CellClick;
            UiTheme.AttachEmptyState(_dgvKatalog, () => "Tidak ada barang yang cocok di katalog.");

            cardKatalog.Controls.Add(_dgvKatalog);
            cardKatalog.Controls.Add(pnlCariBar);
            cardKatalog.Controls.Add(pnlKatTitle);
            _dgvKatalog.BringToFront();
            tlpPicker.Controls.Add(cardKatalog, 0, 0);

            // Kanan: Form Detail Item (3 baris presisi tanpa ruang kosong)
            var cardAdd = UiTheme.CreateCardPanel();
            cardAdd.Size = new Size(500, 254);
            cardAdd.Dock = DockStyle.Fill;
            cardAdd.Padding = new Padding(16, 12, 16, 12);
            cardAdd.Margin = new Padding(4, 0, 0, 0);

            cardAdd.Controls.Add(new Label
            {
                Text = "Detail Item",
                Font = UiTheme.FontCardTitle,
                ForeColor = UiTheme.NavyDark,
                AutoSize = true,
                Location = new Point(16, 12),
                UseMnemonic = false
            });

            _lblTotalDasar = new Label
            {
                Location = new Point(310, 14),
                Size = new Size(174, 20),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                TextAlign = ContentAlignment.MiddleRight,
                Font = UiTheme.FontSmallBold,
                ForeColor = UiTheme.Emerald,
                Text = "",
                UseMnemonic = false
            };
            cardAdd.Controls.Add(_lblTotalDasar);

            // Baris 1 Item: Kode Barang + Nama Barang *
            cardAdd.Controls.Add(UiTheme.CreateFieldLabel("Kode Barang", 16, 42));
            _txtKode = UiTheme.CreateTextBox(16, 61, 134, "Kode / BARU", readOnly: false, mono: true);
            cardAdd.Controls.Add(_txtKode);

            cardAdd.Controls.Add(UiTheme.CreateFieldLabel("Nama Barang *", 160, 42));
            _txtNama = UiTheme.CreateTextBox(160, 61, 324, "Ketik nama barang atau pilih dari katalog");
            _txtNama.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            cardAdd.Controls.Add(_txtNama);

            // Baris 2 Item: Qty * + Satuan + Spesifikasi / Mesin
            cardAdd.Controls.Add(UiTheme.CreateFieldLabel("Qty *", 16, 105));
            _txtQty = UiTheme.CreateTextBox(16, 124, 92, "0");
            _txtQty.TextChanged += (s, e) => UpdateTotalDasarPreview();
            _txtQty.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; BtnTambah_Click(s, e); } };
            cardAdd.Controls.Add(_txtQty);

            cardAdd.Controls.Add(UiTheme.CreateFieldLabel("Satuan", 118, 105));
            _cmbSatuanPakai = UiTheme.CreateComboBox(118, 124, 134, editable: true);
            _cmbSatuanPakai.SelectedIndexChanged += (s, e) => UpdateTotalDasarPreview();
            _cmbSatuanPakai.TextChanged += (s, e) => UpdateTotalDasarPreview();
            cardAdd.Controls.Add(_cmbSatuanPakai);

            cardAdd.Controls.Add(UiTheme.CreateFieldLabel("Spesifikasi / Mesin", 262, 105));
            _txtSpek = UiTheme.CreateTextBox(262, 124, 222, "Merk, tipe, atau mesin");
            _txtSpek.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            cardAdd.Controls.Add(_txtSpek);

            // Baris 3 Item: Catatan Item + Tombol + Tambah sejajar
            cardAdd.Controls.Add(UiTheme.CreateFieldLabel("Catatan Item", 16, 168));
            _txtKetItem = UiTheme.CreateTextBox(16, 187, 336, "Keterangan tambahan per item (opsional)");
            _txtKetItem.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            _txtKetItem.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; BtnTambah_Click(s, e); } };
            cardAdd.Controls.Add(_txtKetItem);

            var btnTambah = UiTheme.CreatePrimaryButton("+ Tambah", 122, 34);
            btnTambah.Location = new Point(362, 187);
            btnTambah.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnTambah.Click += BtnTambah_Click;
            cardAdd.Controls.Add(btnTambah);

            tlpPicker.Controls.Add(cardAdd, 1, 0);
            tlpMain.Controls.Add(tlpPicker, 0, 1);

            // --- ROW 2: Daftar Item PP ---
            var cardList = UiTheme.CreateCardPanel();
            cardList.Dock = DockStyle.Fill;
            cardList.Padding = new Padding(14, 12, 14, 12);

            var pnlListHeader = new Panel { Dock = DockStyle.Top, Height = 38, Padding = new Padding(0, 0, 0, 8) };
            pnlListHeader.Controls.Add(new Label
            {
                Text = "Daftar Barang Diajukan",
                Font = UiTheme.FontCardTitle,
                ForeColor = UiTheme.NavyDark,
                AutoSize = true,
                Location = new Point(0, 5),
                UseMnemonic = false
            });

            _lblItemCountBadge = new Label
            {
                Text = "0 item",
                Font = UiTheme.FontMicroBold,
                ForeColor = UiTheme.Emerald,
                BackColor = UiTheme.EmeraldSoft,
                AutoSize = true,
                Padding = new Padding(8, 3, 8, 3),
                Location = new Point(182, 6),
                UseMnemonic = false
            };
            pnlListHeader.Controls.Add(_lblItemCountBadge);

            _btnHapusBaris = UiTheme.CreateDangerSoftButton("Hapus Baris", 98, 30);
            _btnHapusBaris.Dock = DockStyle.Right;
            _btnHapusBaris.Enabled = false;
            _btnHapusBaris.Click += BtnHapusBaris_Click;
            pnlListHeader.Controls.Add(_btnHapusBaris);

            _dgvItems = new DataGridView { Dock = DockStyle.Fill };
            UiTheme.StyleDataGridView(_dgvItems);
            _dgvItems.ColumnHeadersHeight = 34;
            _dgvItems.RowTemplate.Height = 32;
            UiTheme.AttachEmptyState(_dgvItems, () => "Belum ada barang ditambahkan — pilih item dari katalog di atas lalu klik + Tambah.");

            cardList.Controls.Add(_dgvItems);
            cardList.Controls.Add(pnlListHeader);
            _dgvItems.BringToFront();
            tlpMain.Controls.Add(cardList, 0, 2);

            Controls.Add(pnlMain);
            Controls.Add(pnlHeader);
            Controls.Add(pnlFooter);
            pnlMain.BringToFront();
        }

        private void LoadGudangOptions()
        {
            _cmbGudang.Items.Clear();
            foreach (var adp in GudangAdapterFactory.GetActiveAdapters(respectUserAccess: true))
            {
                _cmbGudang.Items.Add(adp.KodeGudang);
            }
            if (_cmbGudang.Items.Count > 0)
                _cmbGudang.SelectedIndex = 0;
        }

        private void OnGudangChanged()
        {
            _items.Clear();
            RefreshItemsGrid();
            ClearItemInput();
            RefreshNomorPp();
            LoadKatalogBarang("");
        }

        private void RefreshNomorPp()
        {
            if (_cmbGudang.SelectedItem == null) return;
            try
            {
                _txtNoPp.Text = _ppRepo.GenerateNextNoPengajuan(_cmbGudang.SelectedItem.ToString(), _dtpTanggal.Value.Date);
            }
            catch
            {
                _txtNoPp.Text = string.Empty;
            }
        }

        private void LoadKatalogBarang(string keyword)
        {
            if (_cmbGudang.SelectedItem == null) return;
            try
            {
                var adp = GudangAdapterFactory.GetAdapter(_cmbGudang.SelectedItem.ToString());
                _dtKatalog = adp.CariMasterBarang(keyword, hanyaStokKritis: false, limit: 150);
                _dgvKatalog.DataSource = _dtKatalog;

                string[] visible = { "kode_barang", "nama_barang", "satuan_dasar", "stok_saat_ini" };
                foreach (DataGridViewColumn c in _dgvKatalog.Columns)
                {
                    c.Visible = Array.IndexOf(visible, c.Name) >= 0;
                    c.SortMode = DataGridViewColumnSortMode.NotSortable;
                }

                if (_dgvKatalog.Columns.Contains("kode_barang"))
                {
                    var c = _dgvKatalog.Columns["kode_barang"];
                    c.HeaderText = "Kode";
                    c.AutoSizeMode = DataGridViewAutoSizeColumnMode.None;
                    c.Width = 96;
                    c.DisplayIndex = 0;
                }
                if (_dgvKatalog.Columns.Contains("nama_barang"))
                {
                    var c = _dgvKatalog.Columns["nama_barang"];
                    c.HeaderText = "Nama Barang";
                    c.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
                    c.DisplayIndex = 1;
                }
                if (_dgvKatalog.Columns.Contains("satuan_dasar"))
                {
                    var c = _dgvKatalog.Columns["satuan_dasar"];
                    c.HeaderText = "Satuan";
                    c.AutoSizeMode = DataGridViewAutoSizeColumnMode.None;
                    c.Width = 76;
                    c.DisplayIndex = 2;
                }
                if (_dgvKatalog.Columns.Contains("stok_saat_ini"))
                {
                    var c = _dgvKatalog.Columns["stok_saat_ini"];
                    c.HeaderText = "Stok";
                    c.AutoSizeMode = DataGridViewAutoSizeColumnMode.None;
                    c.Width = 70;
                    c.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                    c.DefaultCellStyle.Format = "#,##0.##";
                    c.DisplayIndex = 3;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Gagal memuat katalog gudang:\n" + ex.Message, "Kesalahan", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void DgvKatalog_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;
            var r = _dgvKatalog.Rows[e.RowIndex];

            _selIdBarang = r.Cells["id_barang_gudang"].Value == DBNull.Value || r.Cells["id_barang_gudang"].Value == null
                ? (int?)null
                : Convert.ToInt32(r.Cells["id_barang_gudang"].Value);
            _selStok = r.Cells["stok_saat_ini"].Value == DBNull.Value ? (decimal?)null : Convert.ToDecimal(r.Cells["stok_saat_ini"].Value);
            _selSatuanDasar = r.Cells["satuan_dasar"].Value?.ToString() ?? "PCS";
            _selSatuanKemasan = r.Cells["satuan_kemasan"].Value?.ToString() ?? string.Empty;
            _selQtyPerKemasan = r.Cells["qty_per_kemasan"].Value == DBNull.Value ? 1m : Convert.ToDecimal(r.Cells["qty_per_kemasan"].Value);
            if (_selQtyPerKemasan <= 0m) _selQtyPerKemasan = 1m;

            _txtKode.Text = r.Cells["kode_barang"].Value?.ToString() ?? "";
            _txtNama.Text = r.Cells["nama_barang"].Value?.ToString() ?? "";
            _txtSpek.Text = r.Cells["mesin_bagian"].Value?.ToString() ?? "";

            _cmbSatuanPakai.Items.Clear();
            _cmbSatuanPakai.Items.Add(_selSatuanDasar);
            if (!string.IsNullOrWhiteSpace(_selSatuanKemasan) &&
                !string.Equals(_selSatuanKemasan, _selSatuanDasar, StringComparison.OrdinalIgnoreCase) &&
                _selQtyPerKemasan > 1m)
            {
                _cmbSatuanPakai.Items.Add($"{_selSatuanKemasan} ({_selQtyPerKemasan:#,##0.##} {_selSatuanDasar})");
            }
            _cmbSatuanPakai.SelectedIndex = 0;

            _txtQty.Focus();
            _txtQty.SelectAll();
        }

        private decimal GetSelectedKonversi(out string satuanInputClean)
        {
            string selected = _cmbSatuanPakai.Text.Trim();
            if (!string.IsNullOrWhiteSpace(_selSatuanKemasan) &&
                _selQtyPerKemasan > 1m &&
                selected.StartsWith(_selSatuanKemasan, StringComparison.OrdinalIgnoreCase) &&
                selected.Contains("("))
            {
                satuanInputClean = _selSatuanKemasan;
                return _selQtyPerKemasan;
            }

            satuanInputClean = string.IsNullOrWhiteSpace(selected) ? _selSatuanDasar : selected;
            return 1m;
        }

        private void UpdateTotalDasarPreview()
        {
            if (TryParseDecimal(_txtQty.Text, out decimal qty) && qty > 0m)
            {
                decimal konv = GetSelectedKonversi(out _);
                decimal total = qty * konv;
                _lblTotalDasar.Text = konv > 1m ? $"Konversi: {total:#,##0.##} {_selSatuanDasar}" : string.Empty;
            }
            else
            {
                _lblTotalDasar.Text = string.Empty;
            }
        }

        private void BtnTambah_Click(object sender, EventArgs e)
        {
            string nama = _txtNama.Text.Trim();
            if (string.IsNullOrWhiteSpace(nama))
            {
                MessageBox.Show("Nama barang wajib diisi.", "Validasi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                _txtNama.Focus();
                return;
            }

            if (!TryParseDecimal(_txtQty.Text, out decimal qtyIn) || qtyIn <= 0m)
            {
                MessageBox.Show("Qty harus lebih dari 0.", "Validasi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                _txtQty.Focus();
                return;
            }

            decimal konv = GetSelectedKonversi(out string satIn);
            string satDasar = string.IsNullOrWhiteSpace(_selSatuanDasar) ? satIn : _selSatuanDasar;

            _items.Add(new PengajuanDetailModel
            {
                IdBarangGudang = _selIdBarang,
                KodeBarang = string.IsNullOrWhiteSpace(_txtKode.Text) ? "BARU" : _txtKode.Text.Trim(),
                NamaBarang = nama,
                SpesifikasiTeknis = _txtSpek.Text.Trim(),
                QtyInput = qtyIn,
                SatuanInput = satIn,
                KonversiKeDasar = konv,
                QtyDiminta = Math.Round(qtyIn * konv, 2),
                SatuanDasar = satDasar,
                StokSaatAjukan = _selStok,
                Keterangan = _txtKetItem.Text.Trim()
            });

            RefreshItemsGrid();
            ClearItemInput();
            _txtCariBarang.Focus();
        }

        private void BtnHapusBaris_Click(object sender, EventArgs e)
        {
            if (_dgvItems.CurrentRow == null) return;
            int idx = _dgvItems.CurrentRow.Index;
            if (idx >= 0 && idx < _items.Count)
            {
                _items.RemoveAt(idx);
                RefreshItemsGrid();
            }
        }

        private void ClearItemInput()
        {
            _selIdBarang = null;
            _selStok = null;
            _selSatuanDasar = "PCS";
            _selSatuanKemasan = "";
            _selQtyPerKemasan = 1m;
            _txtKode.Text = "";
            _txtNama.Text = "";
            _txtQty.Text = "";
            _txtSpek.Text = "";
            _txtKetItem.Text = "";
            _cmbSatuanPakai.Items.Clear();
            _cmbSatuanPakai.Text = "PCS";
            _lblTotalDasar.Text = "";
        }

        private void RefreshItemsGrid()
        {
            var dt = new DataTable();
            dt.Columns.Add("Kode", typeof(string));
            dt.Columns.Add("Nama Barang", typeof(string));
            dt.Columns.Add("Spesifikasi", typeof(string));
            dt.Columns.Add("Qty Input", typeof(string));
            dt.Columns.Add("Total Dasar", typeof(string));
            dt.Columns.Add("Catatan", typeof(string));

            foreach (var it in _items)
            {
                dt.Rows.Add(
                    it.KodeBarang,
                    it.NamaBarang,
                    it.SpesifikasiTeknis ?? "",
                    $"{it.QtyInput:#,##0.##} {it.SatuanInput}",
                    $"{it.QtyDiminta:#,##0.##} {it.SatuanDasar}",
                    it.Keterangan ?? "");
            }

            _dgvItems.DataSource = dt;
            foreach (DataGridViewColumn col in _dgvItems.Columns)
                col.SortMode = DataGridViewColumnSortMode.NotSortable;

            if (_dgvItems.Columns.Contains("Kode"))
            {
                _dgvItems.Columns["Kode"].AutoSizeMode = DataGridViewAutoSizeColumnMode.None;
                _dgvItems.Columns["Kode"].Width = 115;
            }
            if (_dgvItems.Columns.Contains("Nama Barang")) _dgvItems.Columns["Nama Barang"].FillWeight = 220;
            if (_dgvItems.Columns.Contains("Spesifikasi")) _dgvItems.Columns["Spesifikasi"].FillWeight = 130;
            if (_dgvItems.Columns.Contains("Qty Input"))
            {
                _dgvItems.Columns["Qty Input"].AutoSizeMode = DataGridViewAutoSizeColumnMode.None;
                _dgvItems.Columns["Qty Input"].Width = 98;
                _dgvItems.Columns["Qty Input"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            }
            if (_dgvItems.Columns.Contains("Total Dasar"))
            {
                _dgvItems.Columns["Total Dasar"].AutoSizeMode = DataGridViewAutoSizeColumnMode.None;
                _dgvItems.Columns["Total Dasar"].Width = 104;
                _dgvItems.Columns["Total Dasar"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            }
            if (_dgvItems.Columns.Contains("Catatan")) _dgvItems.Columns["Catatan"].FillWeight = 120;

            _lblItemCountBadge.Text = $"{_items.Count} item";
            _lblFooterSummary.Text = _items.Count > 0 ? $"{_items.Count} item siap disimpan" : "0 item diajukan";
            _btnHapusBaris.Enabled = _items.Count > 0;
            _dgvItems.Invalidate();
        }

        private void SimpanPp(bool cetakSetelahSimpan)
        {
            if (_cmbGudang.SelectedItem == null)
            {
                MessageBox.Show("Pilih gudang terlebih dahulu.", "Validasi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (_items.Count == 0)
            {
                MessageBox.Show("Tambahkan minimal 1 item barang.", "Validasi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                var header = new PengajuanHeaderModel
                {
                    NoPengajuan = _txtNoPp.Text.Trim(),
                    AsalGudang = _cmbGudang.SelectedItem.ToString(),
                    TanggalPengajuan = _dtpTanggal.Value.Date,
                    TanggalDibutuhkan = _dtpButuh.Value.Date,
                    DiajukanOleh = _txtPemohon.Text.Trim(),
                    Prioritas = _cmbPrioritas.SelectedItem?.ToString() ?? "NORMAL",
                    Catatan = _txtCatatan.Text.Trim(),
                    Details = _items
                };

                CreatedNoPp = _ppRepo.Create(header);

                if (cetakSetelahSimpan)
                {
                    var fullPp = _ppRepo.GetByNo(CreatedNoPp);
                    if (fullPp != null) DocumentPrintService.CetakFormPp(fullPp);
                }

                MessageBox.Show($"Pengajuan {CreatedNoPp} berhasil disimpan.", "Sukses", MessageBoxButtons.OK, MessageBoxIcon.Information);
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Gagal menyimpan pengajuan:\n" + ex.Message, "Kesalahan", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private static bool TryParseDecimal(string raw, out decimal value)
        {
            value = 0m;
            if (string.IsNullOrWhiteSpace(raw)) return false;
            string s = raw.Trim().Replace(',', '.');
            return decimal.TryParse(s, NumberStyles.Any, CultureInfo.InvariantCulture, out value);
        }
    }
}
