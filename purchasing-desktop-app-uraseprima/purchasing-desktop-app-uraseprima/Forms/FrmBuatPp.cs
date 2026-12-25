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
        private DateTimePicker _dtpTanggal;
        private DateTimePicker _dtpButuh;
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
            Size = new Size(1040, 720);
            MinimumSize = new Size(960, 660);
            BackColor = UiTheme.Canvas;
            Font = UiTheme.FontBody;

            // Header bar
            var pnlHeader = new Panel
            {
                Dock = DockStyle.Top,
                Height = 56,
                BackColor = UiTheme.NavyDark,
                Padding = new Padding(20, 12, 20, 10)
            };
            pnlHeader.Controls.Add(new Label
            {
                Text = "Buat Pengajuan Pembelian (PP)",
                Font = UiTheme.FontPageTitle,
                ForeColor = Color.White,
                AutoSize = true,
                Location = new Point(20, 14)
            });

            // Footer actions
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

            var btnBatal = new Guna2Button
            {
                Text = "Batal",
                Size = new Size(96, 36),
                BorderRadius = 6,
                FillColor = UiTheme.TextMuted,
                ForeColor = Color.White,
                Font = UiTheme.FontSmallBold,
                Dock = DockStyle.Right,
                Cursor = Cursors.Hand
            };
            btnBatal.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };

            var btnSimpanCetak = new Guna2Button
            {
                Text = "Simpan && Cetak",
                Size = new Size(138, 36),
                BorderRadius = 6,
                FillColor = UiTheme.NavyDark,
                ForeColor = Color.White,
                Font = UiTheme.FontSmallBold,
                Dock = DockStyle.Right,
                Margin = new Padding(0, 0, 10, 0),
                Cursor = Cursors.Hand
            };
            btnSimpanCetak.Click += (s, e) => SimpanPp(cetakSetelahSimpan: true);

            var btnSimpan = new Guna2Button
            {
                Text = "Simpan PP",
                Size = new Size(118, 36),
                BorderRadius = 6,
                FillColor = UiTheme.Emerald,
                HoverState = { FillColor = UiTheme.EmeraldHover },
                ForeColor = Color.White,
                Font = UiTheme.FontSmallBold,
                Dock = DockStyle.Right,
                Cursor = Cursors.Hand
            };
            btnSimpan.Click += (s, e) => SimpanPp(cetakSetelahSimpan: false);

            var pnlBtnSpacer1 = new Panel { Dock = DockStyle.Right, Width = 8 };
            var pnlBtnSpacer2 = new Panel { Dock = DockStyle.Right, Width = 8 };
            pnlFooter.Controls.Add(btnSimpan);
            pnlFooter.Controls.Add(pnlBtnSpacer1);
            pnlFooter.Controls.Add(btnSimpanCetak);
            pnlFooter.Controls.Add(pnlBtnSpacer2);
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
            tlpMain.RowStyles.Add(new RowStyle(SizeType.Absolute, 114)); // Info Header PP
            tlpMain.RowStyles.Add(new RowStyle(SizeType.Absolute, 236)); // Cari Barang + Form Tambah Item
            tlpMain.RowStyles.Add(new RowStyle(SizeType.Percent, 100));  // Daftar Item PP
            pnlMain.Controls.Add(tlpMain);

            // --- ROW 0: Info Header PP ---
            var cardInfo = UiTheme.CreateCardPanel();
            cardInfo.Size = new Size(992, 104);
            cardInfo.Dock = DockStyle.Fill;
            cardInfo.Padding = new Padding(14, 10, 14, 10);
            cardInfo.Margin = new Padding(0, 0, 0, 10);

            _cmbGudang = new Guna2ComboBox
            {
                Location = new Point(14, 28),
                Size = new Size(125, 34),
                BorderRadius = 6,
                BorderColor = UiTheme.Border,
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = UiTheme.FontBody
            };
            _cmbGudang.SelectedIndexChanged += (s, e) => OnGudangChanged();
            cardInfo.Controls.Add(MakeLabel("Gudang *", 14, 8));
            cardInfo.Controls.Add(_cmbGudang);

            _txtNoPp = MakeTextBox(150, 28, 170, "Otomatis");
            cardInfo.Controls.Add(MakeLabel("No. PP", 150, 8));
            cardInfo.Controls.Add(_txtNoPp);

            cardInfo.Controls.Add(MakeLabel("Tanggal", 332, 8));
            _dtpTanggal = new DateTimePicker
            {
                Location = new Point(332, 30),
                Size = new Size(118, 32),
                Format = DateTimePickerFormat.Short,
                Value = DateTime.Today
            };
            _dtpTanggal.ValueChanged += (s, e) => RefreshNomorPp();
            cardInfo.Controls.Add(_dtpTanggal);

            cardInfo.Controls.Add(MakeLabel("Dibutuhkan", 460, 8));
            _dtpButuh = new DateTimePicker
            {
                Location = new Point(460, 30),
                Size = new Size(118, 32),
                Format = DateTimePickerFormat.Short,
                Value = DateTime.Today.AddDays(3)
            };
            cardInfo.Controls.Add(_dtpButuh);

            cardInfo.Controls.Add(MakeLabel("Prioritas", 588, 8));
            _cmbPrioritas = new Guna2ComboBox
            {
                Location = new Point(588, 28),
                Size = new Size(105, 34),
                BorderRadius = 6,
                BorderColor = UiTheme.Border,
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = UiTheme.FontBody
            };
            _cmbPrioritas.Items.AddRange(new object[] { "NORMAL", "URGENT" });
            _cmbPrioritas.SelectedIndex = 0;
            cardInfo.Controls.Add(_cmbPrioritas);

            _txtPemohon = MakeTextBox(704, 28, 130, "Pemohon");
            _txtPemohon.Text = UserSession.NamaLengkap;
            cardInfo.Controls.Add(MakeLabel("Pemohon", 704, 8));
            cardInfo.Controls.Add(_txtPemohon);

            _txtCatatan = MakeTextBox(844, 28, 140, "Catatan");
            _txtCatatan.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            cardInfo.Controls.Add(MakeLabel("Catatan", 844, 8));
            cardInfo.Controls.Add(_txtCatatan);

            var lblInfoQuick = new Label
            {
                Location = new Point(14, 70),
                AutoSize = true,
                Font = UiTheme.FontSmall,
                ForeColor = UiTheme.TextMuted,
                Text = "Pilih barang dari katalog di kiri, atau ketik langsung bila barang baru."
            };
            cardInfo.Controls.Add(lblInfoQuick);

            tlpMain.Controls.Add(cardInfo, 0, 0);

            // --- ROW 1: Split Katalog Barang (kiri) + Input Item (kanan) ---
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
            cardKatalog.Size = new Size(490, 226);
            cardKatalog.Dock = DockStyle.Fill;
            cardKatalog.Padding = new Padding(12);
            cardKatalog.Margin = new Padding(0, 0, 8, 0);

            var pnlCariBar = new Panel { Dock = DockStyle.Top, Height = 44, Padding = new Padding(0, 0, 0, 8) };
            var btnCari = new Guna2Button
            {
                Text = "Cari",
                Size = new Size(72, 34),
                BorderRadius = 6,
                FillColor = UiTheme.Slate,
                ForeColor = Color.White,
                Font = UiTheme.FontSmallBold,
                Dock = DockStyle.Right,
                Cursor = Cursors.Hand
            };
            btnCari.Click += (s, e) => LoadKatalogBarang(_txtCariBarang.Text.Trim());

            _txtCariBarang = MakeTextBox(0, 0, 380, "Cari barang (kode, nama, barcode)...");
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
            _dgvKatalog.ColumnHeadersHeight = 30;
            _dgvKatalog.RowTemplate.Height = 28;
            _dgvKatalog.CellClick += DgvKatalog_CellClick;

            cardKatalog.Controls.Add(_dgvKatalog);
            cardKatalog.Controls.Add(pnlCariBar);
            _dgvKatalog.BringToFront();
            tlpPicker.Controls.Add(cardKatalog, 0, 0);

            // Kanan: Form Tambah Item
            var cardAdd = UiTheme.CreateCardPanel();
            cardAdd.Size = new Size(490, 226);
            cardAdd.Dock = DockStyle.Fill;
            cardAdd.Padding = new Padding(14, 10, 14, 10);
            cardAdd.Margin = new Padding(4, 0, 0, 0);

            _txtKode = MakeTextBox(14, 28, 120, "Kode");
            cardAdd.Controls.Add(MakeLabel("Kode Barang", 14, 8));
            cardAdd.Controls.Add(_txtKode);

            _txtNama = MakeTextBox(142, 28, 334, "Nama barang *");
            _txtNama.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            cardAdd.Controls.Add(MakeLabel("Nama Barang *", 142, 8));
            cardAdd.Controls.Add(_txtNama);

            _txtQty = MakeTextBox(14, 88, 95, "0");
            _txtQty.TextChanged += (s, e) => UpdateTotalDasarPreview();
            cardAdd.Controls.Add(MakeLabel("Qty *", 14, 68));
            cardAdd.Controls.Add(_txtQty);

            cardAdd.Controls.Add(MakeLabel("Satuan", 118, 68));
            _cmbSatuanPakai = new Guna2ComboBox
            {
                Location = new Point(118, 88),
                Size = new Size(155, 34),
                BorderRadius = 6,
                BorderColor = UiTheme.Border,
                DropDownStyle = ComboBoxStyle.DropDown,
                Font = UiTheme.FontBody
            };
            _cmbSatuanPakai.SelectedIndexChanged += (s, e) => UpdateTotalDasarPreview();
            _cmbSatuanPakai.TextChanged += (s, e) => UpdateTotalDasarPreview();
            cardAdd.Controls.Add(_cmbSatuanPakai);

            _lblTotalDasar = new Label
            {
                Location = new Point(282, 96),
                AutoSize = true,
                Font = UiTheme.FontSmallBold,
                ForeColor = UiTheme.Emerald,
                Text = ""
            };
            cardAdd.Controls.Add(_lblTotalDasar);

            _txtSpek = MakeTextBox(14, 148, 175, "Merk / Mesin");
            cardAdd.Controls.Add(MakeLabel("Spesifikasi / Mesin", 14, 128));
            cardAdd.Controls.Add(_txtSpek);

            _txtKetItem = MakeTextBox(198, 148, 172, "Catatan");
            _txtKetItem.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            cardAdd.Controls.Add(MakeLabel("Catatan", 198, 128));
            cardAdd.Controls.Add(_txtKetItem);

            var btnTambah = new Guna2Button
            {
                Text = "+ Tambah",
                Location = new Point(378, 148),
                Size = new Size(98, 34),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                BorderRadius = 6,
                FillColor = UiTheme.Emerald,
                HoverState = { FillColor = UiTheme.EmeraldHover },
                ForeColor = Color.White,
                Font = UiTheme.FontSmallBold,
                Cursor = Cursors.Hand
            };
            btnTambah.Click += BtnTambah_Click;
            cardAdd.Controls.Add(btnTambah);

            tlpPicker.Controls.Add(cardAdd, 1, 0);
            tlpMain.Controls.Add(tlpPicker, 0, 1);

            // --- ROW 2: Daftar Item PP ---
            var cardList = UiTheme.CreateCardPanel();
            cardList.Dock = DockStyle.Fill;
            cardList.Padding = new Padding(12);

            var pnlListHeader = new Panel { Dock = DockStyle.Top, Height = 36, Padding = new Padding(0, 0, 0, 6) };
            pnlListHeader.Controls.Add(new Label
            {
                Text = "Daftar Barang Diajukan",
                Font = UiTheme.FontCardTitle,
                ForeColor = UiTheme.NavyDark,
                AutoSize = true,
                Location = new Point(0, 4)
            });

            var btnHapusBaris = new Guna2Button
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
            btnHapusBaris.Click += BtnHapusBaris_Click;
            pnlListHeader.Controls.Add(btnHapusBaris);

            _dgvItems = new DataGridView { Dock = DockStyle.Fill };
            UiTheme.StyleDataGridView(_dgvItems);
            _dgvItems.ColumnHeadersHeight = 32;
            _dgvItems.RowTemplate.Height = 30;

            cardList.Controls.Add(_dgvItems);
            cardList.Controls.Add(pnlListHeader);
            _dgvItems.BringToFront();
            tlpMain.Controls.Add(cardList, 0, 2);

            Controls.Add(pnlMain);
            Controls.Add(pnlHeader);
            Controls.Add(pnlFooter);
            pnlMain.BringToFront();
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

                string[] visible = { "kode_barang", "nama_barang", "stok_saat_ini", "satuan_dasar" };
                foreach (DataGridViewColumn c in _dgvKatalog.Columns)
                    c.Visible = Array.IndexOf(visible, c.Name) >= 0;

                if (_dgvKatalog.Columns.Contains("kode_barang")) { _dgvKatalog.Columns["kode_barang"].HeaderText = "Kode"; _dgvKatalog.Columns["kode_barang"].FillWeight = 85; }
                if (_dgvKatalog.Columns.Contains("nama_barang")) { _dgvKatalog.Columns["nama_barang"].HeaderText = "Nama Barang"; _dgvKatalog.Columns["nama_barang"].FillWeight = 190; }
                if (_dgvKatalog.Columns.Contains("stok_saat_ini"))
                {
                    _dgvKatalog.Columns["stok_saat_ini"].HeaderText = "Stok";
                    _dgvKatalog.Columns["stok_saat_ini"].FillWeight = 60;
                    _dgvKatalog.Columns["stok_saat_ini"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                    _dgvKatalog.Columns["stok_saat_ini"].DefaultCellStyle.Format = "#,##0.##";
                }
                if (_dgvKatalog.Columns.Contains("satuan_dasar")) { _dgvKatalog.Columns["satuan_dasar"].HeaderText = "Satuan"; _dgvKatalog.Columns["satuan_dasar"].FillWeight = 55; }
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
                _lblTotalDasar.Text = konv > 1m ? $"= {total:#,##0.##} {_selSatuanDasar}" : string.Empty;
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
            if (_dgvItems.Columns.Contains("Kode")) _dgvItems.Columns["Kode"].FillWeight = 85;
            if (_dgvItems.Columns.Contains("Nama Barang")) _dgvItems.Columns["Nama Barang"].FillWeight = 200;
            if (_dgvItems.Columns.Contains("Spesifikasi")) _dgvItems.Columns["Spesifikasi"].FillWeight = 130;
            if (_dgvItems.Columns.Contains("Qty Input")) _dgvItems.Columns["Qty Input"].FillWeight = 85;
            if (_dgvItems.Columns.Contains("Total Dasar")) _dgvItems.Columns["Total Dasar"].FillWeight = 90;
            if (_dgvItems.Columns.Contains("Catatan")) _dgvItems.Columns["Catatan"].FillWeight = 110;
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
