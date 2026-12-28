using System;
using System.Data;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;
using Guna.UI2.WinForms;
using PurchasingUP.Core;
using PurchasingUP.Models;
using PurchasingUP.Repositories;

namespace PurchasingUP.Forms
{
    public class FrmEditOp : Form
    {
        private readonly OrderPembelianRepository _opRepo = new OrderPembelianRepository();
        private readonly SupplierRepository _suppRepo = new SupplierRepository();
        private readonly OpHeaderModel _op;

        private Guna2TextBox _txtSupplier;
        private Guna2TextBox _txtNoOp;
        private Guna2TextBox _txtNoAntrian;
        private Guna2DateTimePicker _dtpEstimasi;
        private Guna2ComboBox _cmbMataUang;
        private Guna2TextBox _txtTermin;
        private Guna2TextBox _txtCatatan;
        private DataGridView _dgvItems;
        private Label _lblGrandTotal;

        public FrmEditOp(OpHeaderModel op)
        {
            _op = op ?? throw new ArgumentNullException(nameof(op));
            InitializeUi();
            BindData();
        }

        private void InitializeUi()
        {
            AutoScaleMode = AutoScaleMode.None;
            Text = $"Ubah Order Pembelian — {_op.NoOp}";
            StartPosition = FormStartPosition.CenterParent;
            Size = new Size(920, 600);
            MinimumSize = new Size(840, 520);
            BackColor = UiTheme.Canvas;
            Font = UiTheme.FontBody;
            UiTheme.ApplyFormIcon(this);

            var pnlHeader = UiTheme.CreateDialogHeader($"Ubah Order Pembelian ({_op.NoOp})", "Edit Estimasi, Supplier & Harga");

            var pnlFooter = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 60,
                BackColor = UiTheme.CardBg,
                Padding = new Padding(20, 12, 20, 12)
            };
            pnlFooter.Paint += (s, e) => { using (var p = new Pen(UiTheme.Border)) e.Graphics.DrawLine(p, 0, 0, pnlFooter.Width, 0); };

            _lblGrandTotal = new Label
            {
                Dock = DockStyle.Left,
                AutoSize = true,
                Font = UiTheme.FontCardTitle,
                ForeColor = UiTheme.NavyDark,
                Padding = new Padding(0, 7, 0, 0),
                UseMnemonic = false
            };

            var btnBatal = UiTheme.CreateGhostButton("Batal", 92, 36);
            btnBatal.Dock = DockStyle.Right;
            btnBatal.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };

            var btnSimpan = UiTheme.CreatePrimaryButton("Simpan Perubahan", 156, 36, UiIcon.Save);
            btnSimpan.Dock = DockStyle.Right;
            btnSimpan.Click += BtnSimpan_Click;

            pnlFooter.Controls.Add(_lblGrandTotal);
            pnlFooter.Controls.Add(btnSimpan);
            pnlFooter.Controls.Add(new Panel { Dock = DockStyle.Right, Width = 8 });
            pnlFooter.Controls.Add(btnBatal);

            var pnlMain = new Panel { Dock = DockStyle.Fill, Padding = new Padding(16) };
            var tlp = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2 };
            tlp.RowStyles.Add(new RowStyle(SizeType.Absolute, 148));
            tlp.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            pnlMain.Controls.Add(tlp);

            // Row 0: Header Info
            var cardInfo = UiTheme.CreateCardPanel();
            cardInfo.Size = new Size(872, 138);
            cardInfo.Dock = DockStyle.Fill;
            cardInfo.Padding = new Padding(16, 10, 16, 10);
            cardInfo.Margin = new Padding(0, 0, 0, 10);

            cardInfo.Controls.Add(UiTheme.CreateFieldLabel("No. OP", 16, 10));
            _txtNoOp = UiTheme.CreateTextBox(16, 29, 168, "", readOnly: true, mono: true);
            cardInfo.Controls.Add(_txtNoOp);

            cardInfo.Controls.Add(UiTheme.CreateFieldLabel("Supplier *", 196, 10));
            _txtSupplier = UiTheme.CreateTextBox(196, 29, 270, "Ketik nama supplier atau klik ▾...");
            cardInfo.Controls.Add(_txtSupplier);

            cardInfo.Controls.Add(UiTheme.CreateFieldLabel("No. Antrian", 478, 10));
            _txtNoAntrian = UiTheme.CreateTextBox(478, 29, 118, "YYMMNNN", readOnly: false, mono: true);
            cardInfo.Controls.Add(_txtNoAntrian);

            cardInfo.Controls.Add(UiTheme.CreateFieldLabel("Est. Datang", 608, 10));
            _dtpEstimasi = UiTheme.CreateDatePicker(608, 29, 132, DateTime.Today.AddDays(3));
            cardInfo.Controls.Add(_dtpEstimasi);

            cardInfo.Controls.Add(UiTheme.CreateFieldLabel("Mata Uang", 752, 10));
            _cmbMataUang = UiTheme.CreateComboBox(752, 29, 104);
            _cmbMataUang.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            _cmbMataUang.Items.AddRange(new object[] { "IDR", "USD", "JPY", "EUR", "SGD" });
            cardInfo.Controls.Add(_cmbMataUang);

            cardInfo.Controls.Add(UiTheme.CreateFieldLabel("Termin", 16, 72));
            _txtTermin = UiTheme.CreateTextBox(16, 91, 168, "C.O.D");
            cardInfo.Controls.Add(_txtTermin);

            cardInfo.Controls.Add(UiTheme.CreateFieldLabel("Catatan OP", 196, 72));
            _txtCatatan = UiTheme.CreateTextBox(196, 91, 660, "Catatan OP (opsional)");
            _txtCatatan.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            cardInfo.Controls.Add(_txtCatatan);

            tlp.Controls.Add(cardInfo, 0, 0);

            // Row 1: Editable Pricing Grid
            var cardItems = UiTheme.CreateCardPanel();
            cardItems.Dock = DockStyle.Fill;
            cardItems.Padding = new Padding(14, 12, 14, 12);

            var pnlTitle = new Panel { Dock = DockStyle.Top, Height = 30 };
            pnlTitle.Controls.Add(new Label
            {
                Text = "Item Order Pembelian",
                Font = UiTheme.FontCardTitle,
                ForeColor = UiTheme.NavyDark,
                AutoSize = true,
                Location = new Point(0, 2)
            });
            pnlTitle.Controls.Add(new Label
            {
                Text = "Klik kolom Harga Satuan atau Diskon (%) untuk mengubah",
                Font = UiTheme.FontSmall,
                ForeColor = UiTheme.TextMuted,
                AutoSize = true,
                Dock = DockStyle.Right,
                Padding = new Padding(0, 4, 0, 0)
            });

            _dgvItems = new DataGridView { Dock = DockStyle.Fill };
            UiTheme.StyleDataGridView(_dgvItems);
            _dgvItems.ReadOnly = false;
            _dgvItems.EditMode = DataGridViewEditMode.EditOnEnter;
            _dgvItems.CellEndEdit += (s, e) => RecalcTotal();

            cardItems.Controls.Add(_dgvItems);
            cardItems.Controls.Add(pnlTitle);
            _dgvItems.BringToFront();
            tlp.Controls.Add(cardItems, 0, 1);

            Controls.Add(pnlMain);
            Controls.Add(pnlHeader);
            Controls.Add(pnlFooter);
            pnlMain.BringToFront();
        }

        private void BindData()
        {
            _txtNoOp.Text = _op.NoOp;
            _txtSupplier.Text = _op.NamaSupplier ?? "";
            _txtNoAntrian.Text = _op.NoAntrian ?? "";
            _dtpEstimasi.Value = _op.EstimasiDatang ?? DateTime.Today.AddDays(3);
            _txtTermin.Text = string.IsNullOrWhiteSpace(_op.Termin) ? "C.O.D" : _op.Termin;
            _txtCatatan.Text = _op.Keterangan ?? "";

            string curr = string.IsNullOrWhiteSpace(_op.MataUang) ? "IDR" : _op.MataUang.Trim().ToUpperInvariant();
            _cmbMataUang.SelectedIndex = _cmbMataUang.Items.Contains(curr) ? _cmbMataUang.Items.IndexOf(curr) : 0;

            try
            {
                var suggestions = _suppRepo.GetDaftarNamaSupplierUntukAutocomplete();
                UiTheme.AttachComboTextPicker(_txtSupplier, suggestions, null,
                    "Ketik nama supplier baru secara manual");
            }
            catch { }

            var dt = new DataTable();
            dt.Columns.Add("id_op_detail", typeof(int));
            dt.Columns.Add("Kode", typeof(string));
            dt.Columns.Add("Nama Barang", typeof(string));
            dt.Columns.Add("Qty Order", typeof(decimal));
            dt.Columns.Add("Satuan", typeof(string));
            dt.Columns.Add("Harga Satuan", typeof(decimal));
            dt.Columns.Add("Diskon %", typeof(decimal));
            dt.Columns.Add("Subtotal", typeof(decimal));

            foreach (var d in _op.Details)
            {
                decimal sub = d.QtyOrderDasar * d.HargaSatuan * (1m - d.DiskonPersen / 100m);
                dt.Rows.Add(d.IdOpDetail, d.KodeBarang, d.NamaBarang, d.QtyOrderDasar, d.SatuanDasar, d.HargaSatuan, d.DiskonPersen, sub);
            }

            _dgvItems.DataSource = dt;
            foreach (DataGridViewColumn c in _dgvItems.Columns)
            {
                c.SortMode = DataGridViewColumnSortMode.NotSortable;
                c.ReadOnly = c.Name != "Harga Satuan" && c.Name != "Diskon %";
            }

            if (_dgvItems.Columns.Contains("id_op_detail")) _dgvItems.Columns["id_op_detail"].Visible = false;
            SetFixed("Kode", 104);
            if (_dgvItems.Columns.Contains("Nama Barang")) _dgvItems.Columns["Nama Barang"].FillWeight = 220;
            SetFixed("Qty Order", 96, DataGridViewContentAlignment.MiddleRight, "#,##0.##");
            SetFixed("Satuan", 76);
            SetFixed("Harga Satuan", 112, DataGridViewContentAlignment.MiddleRight, "#,##0.##");
            SetFixed("Diskon %", 90, DataGridViewContentAlignment.MiddleRight, "#,##0.##");
            SetFixed("Subtotal", 112, DataGridViewContentAlignment.MiddleRight, "#,##0.##");

            RecalcTotal();
        }

        private void SetFixed(string col, int w, DataGridViewContentAlignment align = DataGridViewContentAlignment.MiddleLeft, string fmt = null)
        {
            if (!_dgvItems.Columns.Contains(col)) return;
            var c = _dgvItems.Columns[col];
            c.AutoSizeMode = DataGridViewAutoSizeColumnMode.None;
            c.Width = w;
            c.DefaultCellStyle.Alignment = align;
            if (!string.IsNullOrEmpty(fmt)) c.DefaultCellStyle.Format = fmt;
        }

        private void RecalcTotal()
        {
            decimal total = 0m;
            if (_dgvItems.DataSource is DataTable dt)
            {
                foreach (DataRow r in dt.Rows)
                {
                    decimal qty = r["Qty Order"] == DBNull.Value ? 0m : Convert.ToDecimal(r["Qty Order"]);
                    decimal harga = r["Harga Satuan"] == DBNull.Value ? 0m : Math.Max(0m, Convert.ToDecimal(r["Harga Satuan"]));
                    decimal disc = r["Diskon %"] == DBNull.Value ? 0m : Math.Max(0m, Math.Min(100m, Convert.ToDecimal(r["Diskon %"])));
                    decimal sub = qty * harga * (1m - disc / 100m);
                    r["Subtotal"] = sub;
                    total += sub;
                }
            }
            string curr = _cmbMataUang.SelectedItem?.ToString() ?? "IDR";
            _lblGrandTotal.Text = total > 0m ? $"{_op.Details.Count} item  ·  Total {curr} {total:#,##0.##}" : $"{_op.Details.Count} item (Mode Qty)";
        }

        private void BtnSimpan_Click(object sender, EventArgs e)
        {
            _dgvItems.EndEdit();
            string namaSupp = _txtSupplier.Text.Trim();
            if (string.IsNullOrWhiteSpace(namaSupp))
            {
                MessageBox.Show("Nama supplier wajib diisi.", "Validasi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                _txtSupplier.Focus();
                return;
            }

            try
            {
                string curr = _cmbMataUang.SelectedItem?.ToString() ?? "IDR";
                string termin = string.IsNullOrWhiteSpace(_txtTermin.Text) ? "C.O.D" : _txtTermin.Text.Trim();
                int? idSupp = null;
                try { idSupp = _suppRepo.EnsureExistsByName(namaSupp, termin, curr); } catch { }

                _op.IdSupplier = idSupp;
                _op.NamaSupplier = namaSupp;
                _op.NoAntrian = _txtNoAntrian.Text.Trim();
                _op.EstimasiDatang = _dtpEstimasi.Value.Date;
                _op.MataUang = curr;
                _op.Termin = termin;
                _op.Keterangan = _txtCatatan.Text.Trim();

                if (_dgvItems.DataSource is DataTable dt)
                {
                    foreach (DataRow r in dt.Rows)
                    {
                        int idDet = Convert.ToInt32(r["id_op_detail"]);
                        var match = _op.Details.FirstOrDefault(x => x.IdOpDetail == idDet);
                        if (match != null)
                        {
                            match.HargaSatuan = r["Harga Satuan"] == DBNull.Value ? 0m : Convert.ToDecimal(r["Harga Satuan"]);
                            match.DiskonPersen = r["Diskon %"] == DBNull.Value ? 0m : Convert.ToDecimal(r["Diskon %"]);
                        }
                    }
                }

                _opRepo.UpdateHeaderDanHarga(_op);
                MessageBox.Show($"Perubahan pada OP {_op.NoOp} berhasil disimpan.", "Sukses", MessageBoxButtons.OK, MessageBoxIcon.Information);
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Gagal menyimpan perubahan OP:\n" + ex.Message, "Kesalahan", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
