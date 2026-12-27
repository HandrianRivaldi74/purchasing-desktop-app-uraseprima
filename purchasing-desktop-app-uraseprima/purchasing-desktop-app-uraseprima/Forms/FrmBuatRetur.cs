using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;
using Guna.UI2.WinForms;
using PurchasingUP.Core;
using PurchasingUP.Models;
using PurchasingUP.Repositories;
using PurchasingUP.Services;

namespace PurchasingUP.Forms
{
    public class FrmBuatRetur : Form
    {
        private readonly ReturPembelianRepository _repo = new ReturPembelianRepository();
        private readonly List<ReturDetailModel> _returItems = new List<ReturDetailModel>();

        private DataTable _dtBtb;
        private DataTable _dtBtbItems;
        private string _selGudang;
        private int? _selIdSupplier;
        private string _selNamaSupplier;

        public string CreatedNoRetur { get; private set; }

        private Guna2ComboBox _cmbBtb;
        private Guna2TextBox _txtNoRetur;
        private DateTimePicker _dtpTanggal;
        private Guna2TextBox _txtAlasan;
        private Guna2CheckBox _chkBukaOp;

        private DataGridView _dgvBtbItems;
        private Guna2TextBox _txtQtyRetur;
        private Guna2ComboBox _cmbKondisi;
        private DataGridView _dgvReturItems;

        public FrmBuatRetur()
        {
            InitializeUi();
            LoadBtbList();
        }

        private void InitializeUi()
        {
            AutoScaleMode = AutoScaleMode.None;
            Text = "Buat Retur Pembelian";
            StartPosition = FormStartPosition.CenterParent;
            Size = new Size(960, 680);
            MinimumSize = new Size(880, 600);
            BackColor = UiTheme.Canvas;
            Font = UiTheme.FontBody;

            var pnlHeader = new Panel { Dock = DockStyle.Top, Height = 54, BackColor = UiTheme.NavyDark };
            pnlHeader.Controls.Add(new Label
            {
                Text = "Retur Pembelian ke Supplier",
                Font = UiTheme.FontPageTitle,
                ForeColor = Color.White,
                AutoSize = true,
                Location = new Point(20, 13)
            });

            var pnlFooter = new Panel { Dock = DockStyle.Bottom, Height = 54, BackColor = UiTheme.CardBg, Padding = new Padding(20, 9, 20, 9) };
            pnlFooter.Paint += (s, e) => { using (var p = new Pen(UiTheme.Border)) e.Graphics.DrawLine(p, 0, 0, pnlFooter.Width, 0); };

            var btnBatal = MakeBtn("Batal", UiTheme.TextMuted, 86);
            btnBatal.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };

            var btnSimpanCetak = MakeBtn("Simpan && Cetak", UiTheme.NavyDark, 132);
            btnSimpanCetak.Click += (s, e) => Simpan(cetak: true);

            var btnSimpan = MakeBtn("Simpan Retur", UiTheme.Danger, 122);
            btnSimpan.Click += (s, e) => Simpan(cetak: false);

            pnlFooter.Controls.Add(btnSimpan);
            pnlFooter.Controls.Add(new Panel { Dock = DockStyle.Right, Width = 8 });
            pnlFooter.Controls.Add(btnSimpanCetak);
            pnlFooter.Controls.Add(new Panel { Dock = DockStyle.Right, Width = 8 });
            pnlFooter.Controls.Add(btnBatal);

            var pnlMain = new Panel { Dock = DockStyle.Fill, Padding = new Padding(16) };
            var tlp = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3 };
            tlp.RowStyles.Add(new RowStyle(SizeType.Absolute, 136));
            tlp.RowStyles.Add(new RowStyle(SizeType.Absolute, 215));
            tlp.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            pnlMain.Controls.Add(tlp);

            // Row 0: Header Retur
            var cardInfo = UiTheme.CreateCardPanel();
            cardInfo.Size = new Size(910, 126);
            cardInfo.Dock = DockStyle.Fill;
            cardInfo.Padding = new Padding(14, 8, 14, 8);
            cardInfo.Margin = new Padding(0, 0, 0, 10);

            cardInfo.Controls.Add(MakeLabel("BTB Asal *", 14, 8));
            _cmbBtb = new Guna2ComboBox
            {
                Location = new Point(14, 26),
                Size = new Size(375, 34),
                BorderRadius = 6,
                BorderColor = UiTheme.Border,
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = UiTheme.FontSmall
            };
            _cmbBtb.SelectedIndexChanged += (s, e) => OnBtbSelected();
            cardInfo.Controls.Add(_cmbBtb);

            cardInfo.Controls.Add(MakeLabel("No. Retur", 402, 8));
            _txtNoRetur = MakeTextBox(402, 26, 175, "Otomatis");
            cardInfo.Controls.Add(_txtNoRetur);

            cardInfo.Controls.Add(MakeLabel("Tanggal", 590, 8));
            _dtpTanggal = new DateTimePicker
            {
                Location = new Point(590, 28),
                Size = new Size(125, 32),
                Format = DateTimePickerFormat.Short,
                Value = DateTime.Today
            };
            cardInfo.Controls.Add(_dtpTanggal);

            _chkBukaOp = new Guna2CheckBox
            {
                Text = "Buka kembali sisa OP",
                Location = new Point(730, 34),
                AutoSize = true,
                Checked = true,
                Font = UiTheme.FontSmallBold,
                ForeColor = UiTheme.NavyDark,
                CheckedState = { FillColor = UiTheme.Emerald, BorderColor = UiTheme.Emerald }
            };
            cardInfo.Controls.Add(_chkBukaOp);

            cardInfo.Controls.Add(MakeLabel("Alasan Retur *", 14, 68));
            _txtAlasan = MakeTextBox(14, 86, 882, "contoh: Kemasan bocor / salah kirim part");
            _txtAlasan.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            cardInfo.Controls.Add(_txtAlasan);

            tlp.Controls.Add(cardInfo, 0, 0);

            // Row 1: Pilih item dari BTB
            var cardSrc = UiTheme.CreateCardPanel();
            cardSrc.Size = new Size(910, 205);
            cardSrc.Dock = DockStyle.Fill;
            cardSrc.Padding = new Padding(12);
            cardSrc.Margin = new Padding(0, 0, 0, 10);

            var pnlAdd = new Panel { Size = new Size(886, 42), Dock = DockStyle.Bottom, Height = 42, Padding = new Padding(0, 6, 0, 0) };
            pnlAdd.Controls.Add(MakeLabel("Qty Retur:", 0, 14));
            _txtQtyRetur = MakeTextBox(72, 6, 100, "0");
            pnlAdd.Controls.Add(_txtQtyRetur);

            pnlAdd.Controls.Add(MakeLabel("Kondisi:", 186, 14));
            _cmbKondisi = new Guna2ComboBox
            {
                Location = new Point(242, 6),
                Size = new Size(155, 34),
                BorderRadius = 6,
                BorderColor = UiTheme.Border,
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = UiTheme.FontSmall
            };
            _cmbKondisi.Items.AddRange(new object[] { "CACAT", "SALAH KIRIM", "EXPIRED", "KURANG MUTU" });
            _cmbKondisi.SelectedIndex = 0;
            pnlAdd.Controls.Add(_cmbKondisi);

            var btnTambah = new Guna2Button
            {
                Text = "+ Retur Item",
                Location = new Point(756, 6),
                Size = new Size(130, 34),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                BorderRadius = 6,
                FillColor = UiTheme.Danger,
                ForeColor = Color.White,
                Font = UiTheme.FontSmallBold,
                Cursor = Cursors.Hand
            };
            btnTambah.Click += BtnTambah_Click;
            pnlAdd.Controls.Add(btnTambah);

            _dgvBtbItems = new DataGridView { Dock = DockStyle.Fill };
            UiTheme.StyleDataGridView(_dgvBtbItems);
            _dgvBtbItems.ColumnHeadersHeight = 30;
            _dgvBtbItems.RowTemplate.Height = 28;
            _dgvBtbItems.CellClick += DgvBtbItems_CellClick;

            cardSrc.Controls.Add(_dgvBtbItems);
            cardSrc.Controls.Add(pnlAdd);
            _dgvBtbItems.BringToFront();
            tlp.Controls.Add(cardSrc, 0, 1);

            // Row 2: Item yang diretur
            var cardList = UiTheme.CreateCardPanel();
            cardList.Dock = DockStyle.Fill;
            cardList.Padding = new Padding(12);

            var pnlListTop = new Panel { Dock = DockStyle.Top, Height = 34, Padding = new Padding(0, 0, 0, 4) };
            pnlListTop.Controls.Add(new Label
            {
                Text = "Barang Diretur",
                Font = UiTheme.FontCardTitle,
                ForeColor = UiTheme.NavyDark,
                AutoSize = true,
                Location = new Point(0, 4)
            });

            var btnHapus = new Guna2Button
            {
                Text = "Hapus",
                Size = new Size(76, 28),
                BorderRadius = 5,
                FillColor = UiTheme.TextMuted,
                ForeColor = Color.White,
                Font = UiTheme.FontSmallBold,
                Dock = DockStyle.Right,
                Cursor = Cursors.Hand
            };
            btnHapus.Click += (s, e) =>
            {
                if (_dgvReturItems.CurrentRow == null) return;
                int idx = _dgvReturItems.CurrentRow.Index;
                if (idx >= 0 && idx < _returItems.Count) { _returItems.RemoveAt(idx); RefreshReturGrid(); }
            };
            pnlListTop.Controls.Add(btnHapus);

            _dgvReturItems = new DataGridView { Dock = DockStyle.Fill };
            UiTheme.StyleDataGridView(_dgvReturItems);
            _dgvReturItems.ColumnHeadersHeight = 30;
            _dgvReturItems.RowTemplate.Height = 28;

            cardList.Controls.Add(_dgvReturItems);
            cardList.Controls.Add(pnlListTop);
            _dgvReturItems.BringToFront();
            tlp.Controls.Add(cardList, 0, 2);

            Controls.Add(pnlMain);
            Controls.Add(pnlHeader);
            Controls.Add(pnlFooter);
            pnlMain.BringToFront();
        }

        private static Guna2Button MakeBtn(string text, Color fill, int width)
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

        private Label MakeLabel(string text, int x, int y) => new Label
        {
            Text = text,
            Font = UiTheme.FontSmallBold,
            ForeColor = UiTheme.TextSecondary,
            AutoSize = true,
            Location = new Point(x, y)
        };

        private Guna2TextBox MakeTextBox(int x, int y, int width, string placeholder) => new Guna2TextBox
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

        private void LoadBtbList()
        {
            _cmbBtb.Items.Clear();
            _dtBtb = _repo.GetDaftarBtbBisaRetur();
            foreach (DataRow r in _dtBtb.Rows)
            {
                _cmbBtb.Items.Add($"{r["no_btb"]} ({r["asal_gudang"]}) — {r["nama_supplier"]}");
            }
            if (_cmbBtb.Items.Count > 0) _cmbBtb.SelectedIndex = 0;
        }

        private void OnBtbSelected()
        {
            _returItems.Clear();
            RefreshReturGrid();
            if (_cmbBtb.SelectedIndex < 0 || _dtBtb == null) return;

            var r = _dtBtb.Rows[_cmbBtb.SelectedIndex];
            string noBtb = r["no_btb"]?.ToString();
            _selGudang = r["asal_gudang"]?.ToString();
            _selIdSupplier = r["id_supplier"] == DBNull.Value ? (int?)null : Convert.ToInt32(r["id_supplier"]);
            _selNamaSupplier = r["nama_supplier"]?.ToString();

            try { _txtNoRetur.Text = _repo.GenerateNextNoRetur(_selGudang, _dtpTanggal.Value.Date); } catch { }

            _dtBtbItems = _repo.GetItemBtbUntukRetur(noBtb);
            _dgvBtbItems.DataSource = _dtBtbItems;

            string[] vis = { "kode_barang", "nama_barang", "qty_masuk_dasar", "sudah_retur", "sisa_bisa_retur", "satuan_dasar" };
            foreach (DataGridViewColumn c in _dgvBtbItems.Columns) c.Visible = Array.IndexOf(vis, c.Name) >= 0;

            SetCol(_dgvBtbItems, "kode_barang", "Kode", 95);
            SetCol(_dgvBtbItems, "nama_barang", "Nama Barang", 220);
            SetCol(_dgvBtbItems, "qty_masuk_dasar", "Masuk", 75, DataGridViewContentAlignment.MiddleRight, "#,##0.##");
            SetCol(_dgvBtbItems, "sudah_retur", "Diretur", 75, DataGridViewContentAlignment.MiddleRight, "#,##0.##");
            SetCol(_dgvBtbItems, "sisa_bisa_retur", "Bisa Retur", 80, DataGridViewContentAlignment.MiddleRight, "#,##0.##");
            SetCol(_dgvBtbItems, "satuan_dasar", "Satuan", 60);
        }

        private void DgvBtbItems_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;
            var sisa = Convert.ToDecimal(_dgvBtbItems.Rows[e.RowIndex].Cells["sisa_bisa_retur"].Value);
            _txtQtyRetur.Text = sisa.ToString("0.##", CultureInfo.InvariantCulture);
            _txtQtyRetur.Focus();
            _txtQtyRetur.SelectAll();
        }

        private void BtnTambah_Click(object sender, EventArgs e)
        {
            if (_dgvBtbItems.CurrentRow == null) return;
            var r = _dgvBtbItems.CurrentRow;
            int idBtbDet = Convert.ToInt32(r.Cells["id_btb_detail"].Value);

            if (_returItems.Any(x => x.IdBtbDetail == idBtbDet))
            {
                MessageBox.Show("Item ini sudah ditambahkan.", "Info", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            if (!decimal.TryParse(_txtQtyRetur.Text.Trim().Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out decimal qty) || qty <= 0m)
            {
                MessageBox.Show("Qty retur harus lebih dari 0.", "Validasi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            decimal maxBisa = Convert.ToDecimal(r.Cells["sisa_bisa_retur"].Value);
            if (qty > maxBisa + 0.001m)
            {
                MessageBox.Show($"Qty retur melebihi sisa yang dapat diretur ({maxBisa:#,##0.##}).", "Validasi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            _returItems.Add(new ReturDetailModel
            {
                IdBtbDetail = idBtbDet,
                IdOpDetail = r.Cells["id_op_detail"].Value == DBNull.Value ? (int?)null : Convert.ToInt32(r.Cells["id_op_detail"].Value),
                IdPpDetail = r.Cells["id_pp_detail"].Value == DBNull.Value ? (int?)null : Convert.ToInt32(r.Cells["id_pp_detail"].Value),
                IdBarangGudang = r.Cells["id_barang_gudang"].Value == DBNull.Value ? (int?)null : Convert.ToInt32(r.Cells["id_barang_gudang"].Value),
                KodeBarang = r.Cells["kode_barang"].Value?.ToString(),
                NamaBarang = r.Cells["nama_barang"].Value?.ToString(),
                QtyReturDasar = qty,
                SatuanDasar = r.Cells["satuan_dasar"].Value?.ToString(),
                KondisiBarang = _cmbKondisi.SelectedItem?.ToString() ?? "CACAT"
            });

            RefreshReturGrid();
        }

        private void RefreshReturGrid()
        {
            var dt = new DataTable();
            dt.Columns.Add("Kode", typeof(string));
            dt.Columns.Add("Nama Barang", typeof(string));
            dt.Columns.Add("Qty Retur", typeof(string));
            dt.Columns.Add("Kondisi", typeof(string));

            foreach (var it in _returItems)
                dt.Rows.Add(it.KodeBarang, it.NamaBarang, $"{it.QtyReturDasar:#,##0.##} {it.SatuanDasar}", it.KondisiBarang);

            _dgvReturItems.DataSource = dt;
        }

        private void Simpan(bool cetak)
        {
            if (_cmbBtb.SelectedIndex < 0 || _dtBtb == null)
            {
                MessageBox.Show("Pilih BTB asal terlebih dahulu.", "Validasi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (string.IsNullOrWhiteSpace(_txtAlasan.Text))
            {
                MessageBox.Show("Alasan retur wajib diisi.", "Validasi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                _txtAlasan.Focus();
                return;
            }
            if (_returItems.Count == 0)
            {
                MessageBox.Show("Tambahkan minimal 1 item barang diretur.", "Validasi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                string noBtb = _dtBtb.Rows[_cmbBtb.SelectedIndex]["no_btb"].ToString();
                var header = new ReturHeaderModel
                {
                    NoRetur = _txtNoRetur.Text.Trim(),
                    NoBtb = noBtb,
                    AsalGudang = _selGudang,
                    TanggalRetur = _dtpTanggal.Value.Date,
                    IdSupplier = _selIdSupplier,
                    NamaSupplier = _selNamaSupplier,
                    AlasanRetur = _txtAlasan.Text.Trim(),
                    BukaSisaOp = _chkBukaOp.Checked,
                    DibuatOleh = UserSession.NamaLengkap,
                    Details = _returItems
                };

                CreatedNoRetur = _repo.SimpanReturAtomik(header);

                if (cetak)
                {
                    var full = _repo.GetByNo(CreatedNoRetur);
                    if (full != null) DocumentPrintService.CetakBuktiRetur(full);
                }

                MessageBox.Show($"Retur {CreatedNoRetur} berhasil disimpan & stok gudang {_selGudang} otomatis disesuaikan.",
                    "Sukses", MessageBoxButtons.OK, MessageBoxIcon.Information);
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Gagal menyimpan retur:\n" + ex.Message, "Kesalahan", MessageBoxButtons.OK, MessageBoxIcon.Error);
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
