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
    public class FrmBuatOp : Form
    {
        private readonly OrderPembelianRepository _opRepo = new OrderPembelianRepository();
        private readonly PengajuanRepository _ppRepo = new PengajuanRepository();
        private readonly SupplierRepository _suppRepo = new SupplierRepository();

        private readonly string _initialNoPp;
        private readonly List<OpDetailModel> _opItems = new List<OpDetailModel>();
        private DataTable _dtSuppliers;
        private DataTable _dtPpReady;

        public string CreatedNoOp { get; private set; }

        private Guna2ComboBox _cmbSupplier;
        private Guna2TextBox _txtNoOp;
        private Guna2TextBox _txtNoAntrian;
        private DateTimePicker _dtpTglOp;
        private DateTimePicker _dtpEstimasi;
        private Guna2TextBox _txtTermin;
        private Guna2ComboBox _cmbMataUang;
        private Guna2TextBox _txtCatatan;

        // Antrean item PP siap order
        private Guna2ComboBox _cmbFilterGudangPp;
        private DataGridView _dgvPpReady;
        private Guna2TextBox _txtQtyOrder;
        private Guna2TextBox _txtHarga;
        private Label _lblSelectedPpInfo;

        // Keranjang OP
        private DataGridView _dgvOpItems;
        private Label _lblGrandTotal;

        public FrmBuatOp(string initialNoPp = null)
        {
            _initialNoPp = initialNoPp;
            InitializeUi();
            LoadSuppliers();
            LoadFilterGudang();
            RefreshAntrianDanNomor();
            LoadPpReady();
        }

        private void InitializeUi()
        {
            AutoScaleMode = AutoScaleMode.None;
            Text = "Buat Order Pembelian (OP)";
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
                Text = "Buat Order Pembelian (OP)",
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

            _lblGrandTotal = new Label
            {
                Dock = DockStyle.Left,
                AutoSize = true,
                Font = UiTheme.FontCardTitle,
                ForeColor = UiTheme.NavyDark,
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(0, 8, 0, 0),
                Text = "0 item"
            };

            var btnBatal = new Guna2Button
            {
                Text = "Batal",
                Size = new Size(90, 36),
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
                Cursor = Cursors.Hand
            };
            btnSimpanCetak.Click += (s, e) => SimpanOp(cetak: true);

            var btnSimpan = new Guna2Button
            {
                Text = "Simpan OP",
                Size = new Size(116, 36),
                BorderRadius = 6,
                FillColor = UiTheme.Emerald,
                HoverState = { FillColor = UiTheme.EmeraldHover },
                ForeColor = Color.White,
                Font = UiTheme.FontSmallBold,
                Dock = DockStyle.Right,
                Cursor = Cursors.Hand
            };
            btnSimpan.Click += (s, e) => SimpanOp(cetak: false);

            pnlFooter.Controls.Add(_lblGrandTotal);
            pnlFooter.Controls.Add(btnSimpan);
            pnlFooter.Controls.Add(new Panel { Dock = DockStyle.Right, Width = 8 });
            pnlFooter.Controls.Add(btnSimpanCetak);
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
            tlp.RowStyles.Add(new RowStyle(SizeType.Absolute, 134)); // Info OP + Supplier
            tlp.RowStyles.Add(new RowStyle(SizeType.Absolute, 238)); // Pilih Item dari PP
            tlp.RowStyles.Add(new RowStyle(SizeType.Percent, 100));  // Keranjang OP
            pnlMain.Controls.Add(tlp);

            // --- ROW 0: Header OP ---
            var cardInfo = UiTheme.CreateCardPanel();
            cardInfo.Size = new Size(1030, 124);
            cardInfo.Dock = DockStyle.Fill;
            cardInfo.Padding = new Padding(14, 8, 14, 8);
            cardInfo.Margin = new Padding(0, 0, 0, 10);

            cardInfo.Controls.Add(MakeLabel("Supplier *", 14, 8));
            _cmbSupplier = new Guna2ComboBox
            {
                Location = new Point(14, 26),
                Size = new Size(280, 34),
                BorderRadius = 6,
                BorderColor = UiTheme.Border,
                DropDownStyle = ComboBoxStyle.DropDown,
                AutoCompleteSource = AutoCompleteSource.ListItems,
                AutoCompleteMode = AutoCompleteMode.SuggestAppend,
                Font = UiTheme.FontBody
            };
            _cmbSupplier.SelectedIndexChanged += CmbSupplier_SelectedIndexChanged;
            cardInfo.Controls.Add(_cmbSupplier);

            cardInfo.Controls.Add(MakeLabel("No. OP", 306, 8));
            _txtNoOp = MakeTextBox(306, 26, 170, "Otomatis");
            cardInfo.Controls.Add(_txtNoOp);

            cardInfo.Controls.Add(MakeLabel("No. Antrian", 488, 8));
            _txtNoAntrian = MakeTextBox(488, 26, 115, "YYMMNNN");
            cardInfo.Controls.Add(_txtNoAntrian);

            cardInfo.Controls.Add(MakeLabel("Tanggal OP", 614, 8));
            _dtpTglOp = new DateTimePicker
            {
                Location = new Point(614, 28),
                Size = new Size(118, 32),
                Format = DateTimePickerFormat.Short,
                Value = DateTime.Today
            };
            _dtpTglOp.ValueChanged += (s, e) => RefreshAntrianDanNomor();
            cardInfo.Controls.Add(_dtpTglOp);

            cardInfo.Controls.Add(MakeLabel("Est. Datang", 742, 8));
            _dtpEstimasi = new DateTimePicker
            {
                Location = new Point(742, 28),
                Size = new Size(118, 32),
                Format = DateTimePickerFormat.Short,
                Value = DateTime.Today.AddDays(5)
            };
            cardInfo.Controls.Add(_dtpEstimasi);

            cardInfo.Controls.Add(MakeLabel("Mata Uang", 870, 8));
            _cmbMataUang = new Guna2ComboBox
            {
                Location = new Point(870, 26),
                Size = new Size(92, 34),
                BorderRadius = 6,
                BorderColor = UiTheme.Border,
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = UiTheme.FontBody
            };
            _cmbMataUang.Items.AddRange(new object[] { "IDR", "USD", "JPY", "EUR", "SGD" });
            _cmbMataUang.SelectedIndex = 0;
            cardInfo.Controls.Add(_cmbMataUang);

            cardInfo.Controls.Add(MakeLabel("Termin", 14, 68));
            _txtTermin = MakeTextBox(14, 86, 140, "C.O.D");
            _txtTermin.Text = "C.O.D";
            cardInfo.Controls.Add(_txtTermin);

            cardInfo.Controls.Add(MakeLabel("Catatan", 166, 68));
            _txtCatatan = MakeTextBox(166, 86, 796, "Catatan OP (opsional)");
            _txtCatatan.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            cardInfo.Controls.Add(_txtCatatan);

            tlp.Controls.Add(cardInfo, 0, 0);

            // --- ROW 1: Item PP Siap Order ---
            var cardPp = UiTheme.CreateCardPanel();
            cardPp.Dock = DockStyle.Fill;
            cardPp.Padding = new Padding(12);
            cardPp.Margin = new Padding(0, 0, 0, 10);

            var pnlPpBar = new Panel { Dock = DockStyle.Top, Height = 40, Padding = new Padding(0, 0, 0, 6) };
            pnlPpBar.Controls.Add(new Label
            {
                Text = "Pilih Item dari Antrean PP (bisa gabung beberapa PP / ubah qty untuk split)",
                Font = UiTheme.FontCardTitle,
                ForeColor = UiTheme.NavyDark,
                AutoSize = true,
                Location = new Point(0, 6)
            });

            _cmbFilterGudangPp = new Guna2ComboBox
            {
                Size = new Size(125, 32),
                BorderRadius = 6,
                BorderColor = UiTheme.Border,
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = UiTheme.FontSmall,
                Dock = DockStyle.Right
            };
            _cmbFilterGudangPp.SelectedIndexChanged += (s, e) => LoadPpReady();
            pnlPpBar.Controls.Add(_cmbFilterGudangPp);

            var pnlAddBar = new Panel { Size = new Size(1006, 44), Dock = DockStyle.Bottom, Height = 44, Padding = new Padding(0, 8, 0, 0) };
            _lblSelectedPpInfo = new Label
            {
                Location = new Point(0, 14),
                Size = new Size(420, 22),
                Font = UiTheme.FontSmallBold,
                ForeColor = UiTheme.Slate,
                Text = "Klik baris item PP di atas untuk dimasukkan ke OP"
            };
            pnlAddBar.Controls.Add(_lblSelectedPpInfo);

            pnlAddBar.Controls.Add(MakeLabel("Qty Order:", 430, 15));
            _txtQtyOrder = MakeTextBox(500, 8, 95, "0");
            pnlAddBar.Controls.Add(_txtQtyOrder);

            pnlAddBar.Controls.Add(MakeLabel("Harga (Opsional):", 608, 15));
            _txtHarga = MakeTextBox(722, 8, 120, "0");
            _txtHarga.Text = "0";
            pnlAddBar.Controls.Add(_txtHarga);

            var btnAddFromPp = new Guna2Button
            {
                Text = "+ Masukkan ke OP",
                Location = new Point(854, 8),
                Size = new Size(148, 34),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                BorderRadius = 6,
                FillColor = UiTheme.Emerald,
                HoverState = { FillColor = UiTheme.EmeraldHover },
                ForeColor = Color.White,
                Font = UiTheme.FontSmallBold,
                Cursor = Cursors.Hand
            };
            btnAddFromPp.Click += BtnAddFromPp_Click;
            pnlAddBar.Controls.Add(btnAddFromPp);

            _dgvPpReady = new DataGridView { Dock = DockStyle.Fill };
            UiTheme.StyleDataGridView(_dgvPpReady);
            _dgvPpReady.ColumnHeadersHeight = 30;
            _dgvPpReady.RowTemplate.Height = 28;
            _dgvPpReady.CellClick += DgvPpReady_CellClick;
            _dgvPpReady.CellDoubleClick += (s, e) => { if (e.RowIndex >= 0) BtnAddFromPp_Click(s, EventArgs.Empty); };

            cardPp.Controls.Add(_dgvPpReady);
            cardPp.Controls.Add(pnlPpBar);
            cardPp.Controls.Add(pnlAddBar);
            _dgvPpReady.BringToFront();
            tlp.Controls.Add(cardPp, 0, 1);

            // --- ROW 2: Keranjang OP ---
            var cardOp = UiTheme.CreateCardPanel();
            cardOp.Dock = DockStyle.Fill;
            cardOp.Padding = new Padding(12);

            var pnlOpBar = new Panel { Dock = DockStyle.Top, Height = 36, Padding = new Padding(0, 0, 0, 6) };
            pnlOpBar.Controls.Add(new Label
            {
                Text = "Item Order Pembelian (OP)",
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
            btnHapus.Click += BtnHapus_Click;
            pnlOpBar.Controls.Add(btnHapus);

            _dgvOpItems = new DataGridView { Dock = DockStyle.Fill };
            UiTheme.StyleDataGridView(_dgvOpItems);
            _dgvOpItems.ColumnHeadersHeight = 30;
            _dgvOpItems.RowTemplate.Height = 28;

            cardOp.Controls.Add(_dgvOpItems);
            cardOp.Controls.Add(pnlOpBar);
            _dgvOpItems.BringToFront();
            tlp.Controls.Add(cardOp, 0, 2);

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

        private void LoadSuppliers()
        {
            try
            {
                _dtSuppliers = _suppRepo.GetAllDataTable();
                var activeView = new DataView(_dtSuppliers) { RowFilter = "aktif = 1" };
                _cmbSupplier.DataSource = activeView;
                _cmbSupplier.DisplayMember = "nama_supplier";
                _cmbSupplier.ValueMember = "id_supplier";
                _cmbSupplier.SelectedIndex = -1;
            }
            catch { }
        }

        private void CmbSupplier_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (_cmbSupplier.SelectedItem is DataRowView drv)
            {
                _txtTermin.Text = drv["termin_default"]?.ToString() ?? "C.O.D";
                var curr = drv["mata_uang"]?.ToString() ?? "IDR";
                if (_cmbMataUang.Items.Contains(curr)) _cmbMataUang.SelectedItem = curr;
            }
        }

        private void LoadFilterGudang()
        {
            _cmbFilterGudangPp.Items.Clear();
            _cmbFilterGudangPp.Items.Add("SEMUA");
            foreach (var a in GudangAdapterFactory.GetActiveAdapters(respectUserAccess: true))
                _cmbFilterGudangPp.Items.Add(a.KodeGudang);
            _cmbFilterGudangPp.SelectedIndex = 0;
        }

        private void LoadPpReady()
        {
            if (_cmbFilterGudangPp.SelectedItem == null) return;
            try
            {
                string gdg = _cmbFilterGudangPp.SelectedItem.ToString();
                _dtPpReady = _ppRepo.GetItemsSiapOrder(gdg, null);
                _dgvPpReady.DataSource = _dtPpReady;

                string[] visible = { "no_pengajuan", "asal_gudang", "prioritas", "kode_barang", "nama_barang", "sisa_dasar", "satuan_dasar" };
                foreach (DataGridViewColumn c in _dgvPpReady.Columns)
                    c.Visible = Array.IndexOf(visible, c.Name) >= 0;

                SetCol(_dgvPpReady, "no_pengajuan", "No. PP", 125);
                SetCol(_dgvPpReady, "asal_gudang", "Gdg", 52);
                SetCol(_dgvPpReady, "prioritas", "Prioritas", 65);
                SetCol(_dgvPpReady, "kode_barang", "Kode", 90);
                SetCol(_dgvPpReady, "nama_barang", "Nama Barang", 200);
                SetCol(_dgvPpReady, "sisa_dasar", "Sisa", 70, DataGridViewContentAlignment.MiddleRight, "#,##0.##");
                SetCol(_dgvPpReady, "satuan_dasar", "Satuan", 55);

                // Jika dibuka dari PP tertentu, otomatis sorot baris pertama PP tersebut
                if (!string.IsNullOrWhiteSpace(_initialNoPp) && _opItems.Count == 0)
                {
                    foreach (DataGridViewRow row in _dgvPpReady.Rows)
                    {
                        if (string.Equals(row.Cells["no_pengajuan"].Value?.ToString(), _initialNoPp, StringComparison.OrdinalIgnoreCase))
                        {
                            row.Selected = true;
                            _dgvPpReady.CurrentCell = row.Cells["no_pengajuan"];
                            PopulateSelectedPpInputs(row);
                            break;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Gagal memuat antrean PP:\n" + ex.Message, "Kesalahan", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void DgvPpReady_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;
            PopulateSelectedPpInputs(_dgvPpReady.Rows[e.RowIndex]);
        }

        private void PopulateSelectedPpInputs(DataGridViewRow r)
        {
            string kode = r.Cells["kode_barang"].Value?.ToString() ?? "";
            string nama = r.Cells["nama_barang"].Value?.ToString() ?? "";
            decimal sisa = Convert.ToDecimal(r.Cells["sisa_dasar"].Value);
            string sat = r.Cells["satuan_dasar"].Value?.ToString() ?? "";

            _lblSelectedPpInfo.Text = $"{kode} — {nama} (Sisa: {sisa:#,##0.##} {sat})";
            _txtQtyOrder.Text = sisa.ToString("0.##", CultureInfo.InvariantCulture);
            _txtHarga.Text = "0";
            _txtQtyOrder.Focus();
            _txtQtyOrder.SelectAll();
        }

        private void BtnAddFromPp_Click(object sender, EventArgs e)
        {
            if (_dgvPpReady.CurrentRow == null)
            {
                MessageBox.Show("Pilih item PP di tabel atas terlebih dahulu.", "Info", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            var r = _dgvPpReady.CurrentRow;
            int idPpDet = Convert.ToInt32(r.Cells["id_pp_detail"].Value);

            if (_opItems.Any(x => x.IdPpDetail == idPpDet))
            {
                MessageBox.Show("Item PP ini sudah ada di keranjang OP.", "Duplikat", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (!TryParseDecimal(_txtQtyOrder.Text, out decimal qtyOrder) || qtyOrder <= 0m)
            {
                MessageBox.Show("Qty Order harus lebih dari 0.", "Validasi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            decimal sisa = Convert.ToDecimal(r.Cells["sisa_dasar"].Value);
            if (qtyOrder > sisa + 0.01m)
            {
                var confirmOver = MessageBox.Show(
                    $"Qty Order ({qtyOrder:#,##0.##}) melebihi sisa PP ({sisa:#,##0.##}). Tetap lanjutkan?",
                    "Konfirmasi Qty", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (confirmOver != DialogResult.Yes) return;
            }

            TryParseDecimal(_txtHarga.Text, out decimal harga);
            if (harga < 0m) harga = 0m;

            decimal konv = Convert.ToDecimal(r.Cells["konversi_ke_dasar"].Value);
            if (konv <= 0m) konv = 1m;
            decimal qtyIn = konv > 1m ? Math.Round(qtyOrder / konv, 2) : qtyOrder;

            _opItems.Add(new OpDetailModel
            {
                IdPpDetail = idPpDet,
                NoPengajuanRef = r.Cells["no_pengajuan"].Value?.ToString(),
                AsalGudang = r.Cells["asal_gudang"].Value?.ToString(),
                IdBarangGudang = r.Cells["id_barang_gudang"].Value == DBNull.Value ? (int?)null : Convert.ToInt32(r.Cells["id_barang_gudang"].Value),
                KodeBarang = r.Cells["kode_barang"].Value?.ToString(),
                NamaBarang = r.Cells["nama_barang"].Value?.ToString(),
                QtyOrderInput = qtyIn,
                SatuanInput = konv > 1m ? r.Cells["satuan_input"].Value?.ToString() : r.Cells["satuan_dasar"].Value?.ToString(),
                KonversiKeDasar = konv,
                QtyOrderDasar = qtyOrder,
                SatuanDasar = r.Cells["satuan_dasar"].Value?.ToString(),
                HargaSatuan = harga,
                Keterangan = r.Cells["keterangan"].Value?.ToString()
            });

            RefreshOpItemsGrid();
            RefreshAntrianDanNomor();
        }

        private void BtnHapus_Click(object sender, EventArgs e)
        {
            if (_dgvOpItems.CurrentRow == null) return;
            int idx = _dgvOpItems.CurrentRow.Index;
            if (idx >= 0 && idx < _opItems.Count)
            {
                _opItems.RemoveAt(idx);
                RefreshOpItemsGrid();
                RefreshAntrianDanNomor();
            }
        }

        private void RefreshOpItemsGrid()
        {
            var dt = new DataTable();
            dt.Columns.Add("Gudang", typeof(string));
            dt.Columns.Add("No. PP", typeof(string));
            dt.Columns.Add("Kode", typeof(string));
            dt.Columns.Add("Nama Barang", typeof(string));
            dt.Columns.Add("Qty Order", typeof(string));
            dt.Columns.Add("Harga", typeof(decimal));
            dt.Columns.Add("Subtotal", typeof(decimal));

            decimal total = 0m;
            foreach (var it in _opItems)
            {
                decimal sub = it.QtyOrderDasar * it.HargaSatuan;
                total += sub;
                dt.Rows.Add(
                    it.AsalGudang,
                    it.NoPengajuanRef ?? "-",
                    it.KodeBarang,
                    it.NamaBarang,
                    $"{it.QtyOrderDasar:#,##0.##} {it.SatuanDasar}",
                    it.HargaSatuan,
                    sub);
            }

            _dgvOpItems.DataSource = dt;
            SetCol(_dgvOpItems, "Gudang", "Gdg", 52);
            SetCol(_dgvOpItems, "No. PP", "No. PP", 115);
            SetCol(_dgvOpItems, "Kode", "Kode", 90);
            SetCol(_dgvOpItems, "Nama Barang", "Nama Barang", 200);
            SetCol(_dgvOpItems, "Qty Order", "Qty Order", 85);
            SetCol(_dgvOpItems, "Harga", "Harga", 80, DataGridViewContentAlignment.MiddleRight, "#,##0.##");
            SetCol(_dgvOpItems, "Subtotal", "Subtotal", 90, DataGridViewContentAlignment.MiddleRight, "#,##0.##");

            _lblGrandTotal.Text = total > 0m
                ? $"{_opItems.Count} item  ·  Total: {_cmbMataUang.SelectedItem} {total:#,##0.##}"
                : $"{_opItems.Count} item (Mode Qty)";
        }

        private void RefreshAntrianDanNomor()
        {
            try
            {
                if (string.IsNullOrWhiteSpace(_txtNoAntrian.Text))
                    _txtNoAntrian.Text = _opRepo.GenerateNextNoAntrian(_dtpTglOp.Value.Date);

                var distinct = _opItems.Select(x => x.AsalGudang).Distinct().ToList();
                string gdgKode = distinct.Count == 1 ? distinct[0] : (distinct.Count > 1 ? "MULTI" : "OBAT");
                _txtNoOp.Text = _opRepo.GenerateNextNoOp(gdgKode, _dtpTglOp.Value.Date);
            }
            catch { }
        }

        private void SimpanOp(bool cetak)
        {
            string namaSupp = _cmbSupplier.Text.Trim();
            if (string.IsNullOrWhiteSpace(namaSupp))
            {
                MessageBox.Show("Pilih atau ketik nama supplier terlebih dahulu.", "Validasi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                _cmbSupplier.Focus();
                return;
            }

            if (_opItems.Count == 0)
            {
                MessageBox.Show("Masukkan minimal 1 item ke Order Pembelian.", "Validasi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            int? idSupp = null;
            if (_cmbSupplier.SelectedItem is DataRowView drv && drv["id_supplier"] != DBNull.Value)
                idSupp = Convert.ToInt32(drv["id_supplier"]);

            try
            {
                var header = new OpHeaderModel
                {
                    NoOp = _txtNoOp.Text.Trim(),
                    NoAntrian = _txtNoAntrian.Text.Trim(),
                    TanggalOp = _dtpTglOp.Value.Date,
                    EstimasiDatang = _dtpEstimasi.Value.Date,
                    IdSupplier = idSupp,
                    NamaSupplier = namaSupp,
                    MataUang = _cmbMataUang.SelectedItem?.ToString() ?? "IDR",
                    Termin = string.IsNullOrWhiteSpace(_txtTermin.Text) ? "C.O.D" : _txtTermin.Text.Trim(),
                    DibuatOleh = UserSession.NamaLengkap,
                    Keterangan = _txtCatatan.Text.Trim(),
                    Details = _opItems
                };

                CreatedNoOp = _opRepo.Create(header);

                if (cetak)
                {
                    var fullOp = _opRepo.GetByNo(CreatedNoOp);
                    if (fullOp != null) DocumentPrintService.CetakDokumenOp(fullOp);
                }

                MessageBox.Show($"Order Pembelian {CreatedNoOp} berhasil diterbitkan.", "Sukses",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Gagal menyimpan OP:\n" + ex.Message, "Kesalahan", MessageBoxButtons.OK, MessageBoxIcon.Error);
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
