using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using Guna.UI2.WinForms;
using PurchasingUP.Adapters;
using PurchasingUP.Core;

namespace PurchasingUP.Modules
{
    public class UcKatalogBarang : UserControl
    {
        private Guna2ComboBox _cmbGudang;
        private Guna2TextBox _txtSearch;
        private Guna2CheckBox _chkKritis;
        private DataGridView _dgvBarang;
        private Label _lblSummary;

        public UcKatalogBarang()
        {
            InitializeUi();
            LoadGudangFilter();
            LoadKatalog();
        }

        private void InitializeUi()
        {
            BackColor = UiTheme.Canvas;
            Font = UiTheme.FontBody;

            var card = UiTheme.CreateCardPanel();
            card.Dock = DockStyle.Fill;
            Controls.Add(card);

            // Toolbar 1 baris ringkas
            var pnlToolbar = new Panel { Dock = DockStyle.Top, Height = 54, Padding = new Padding(0, 6, 0, 12) };

            _cmbGudang = new Guna2ComboBox
            {
                Location = new Point(0, 6),
                Size = new Size(145, 36),
                BorderRadius = 6,
                BorderColor = UiTheme.Border,
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = UiTheme.FontBody
            };
            _cmbGudang.SelectedIndexChanged += (s, e) => LoadKatalog();
            pnlToolbar.Controls.Add(_cmbGudang);

            _txtSearch = new Guna2TextBox
            {
                AutoScaleMode = AutoScaleMode.None,
                Font = UiTheme.FontBody,
                Location = new Point(155, 6),
                Size = new Size(290, 36),
                BorderRadius = 6,
                BorderColor = UiTheme.Border,
                FocusedState = { BorderColor = UiTheme.NavyDark },
                PlaceholderText = "Cari kode, nama, barcode, rak..."
            };
            _txtSearch.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.SuppressKeyPress = true;
                    LoadKatalog();
                }
            };
            pnlToolbar.Controls.Add(_txtSearch);

            _chkKritis = new Guna2CheckBox
            {
                Text = "Stok Kritis",
                Location = new Point(458, 14),
                AutoSize = true,
                Font = UiTheme.FontBody,
                ForeColor = UiTheme.TextPrimary,
                CheckedState = { FillColor = UiTheme.Danger, BorderColor = UiTheme.Danger }
            };
            _chkKritis.CheckedChanged += (s, e) => LoadKatalog();
            pnlToolbar.Controls.Add(_chkKritis);

            var btnCari = new Guna2Button
            {
                Text = "Cari",
                Location = new Point(564, 6),
                Size = new Size(82, 36),
                BorderRadius = 6,
                FillColor = UiTheme.Emerald,
                HoverState = { FillColor = UiTheme.EmeraldHover },
                ForeColor = Color.White,
                Font = UiTheme.FontSmallBold,
                Cursor = Cursors.Hand
            };
            btnCari.Click += (s, e) => LoadKatalog();
            pnlToolbar.Controls.Add(btnCari);

            var btnRefresh = new Guna2Button
            {
                Text = "Muat Ulang",
                Size = new Size(96, 36),
                BorderRadius = 6,
                FillColor = UiTheme.Slate,
                ForeColor = Color.White,
                Font = UiTheme.FontSmallBold,
                Dock = DockStyle.Right,
                Cursor = Cursors.Hand
            };
            btnRefresh.Click += (s, e) =>
            {
                _txtSearch.Text = string.Empty;
                LoadKatalog();
            };
            pnlToolbar.Controls.Add(btnRefresh);

            _lblSummary = new Label
            {
                Dock = DockStyle.Bottom,
                Height = 28,
                Font = UiTheme.FontSmall,
                ForeColor = UiTheme.TextMuted,
                TextAlign = ContentAlignment.MiddleLeft,
                UseMnemonic = false
            };

            _dgvBarang = new DataGridView { Dock = DockStyle.Fill };
            UiTheme.StyleDataGridView(_dgvBarang);
            _dgvBarang.CellFormatting += DgvBarang_CellFormatting;

            card.Controls.Add(_dgvBarang);
            card.Controls.Add(pnlToolbar);
            card.Controls.Add(_lblSummary);
            _dgvBarang.BringToFront();
        }

        private void LoadGudangFilter()
        {
            _cmbGudang.Items.Clear();
            _cmbGudang.Items.Add("SEMUA");

            try
            {
                foreach (var adapter in GudangAdapterFactory.GetActiveAdapters(respectUserAccess: true))
                {
                    _cmbGudang.Items.Add(adapter.KodeGudang);
                }
            }
            catch
            {
                // Fallback bila konfigurasi belum siap
            }

            _cmbGudang.SelectedIndex = 0;
        }

        private void LoadKatalog()
        {
            if (_cmbGudang.SelectedItem == null) return;

            Cursor = Cursors.WaitCursor;
            try
            {
                var warnings = new List<string>();
                var dt = GudangAdapterFactory.CariKatalogGabungan(
                    filterGudang: _cmbGudang.SelectedItem.ToString(),
                    keyword: _txtSearch.Text.Trim(),
                    hanyaStokKritis: _chkKritis.Checked,
                    limitPerGudang: 500,
                    warnings: warnings);

                // Tambahkan kolom tampilan kemasan ringkas
                if (!dt.Columns.Contains("info_kemasan"))
                    dt.Columns.Add("info_kemasan", typeof(string));

                int totalKritis = 0;
                foreach (DataRow r in dt.Rows)
                {
                    if (string.Equals(r["status_stok"]?.ToString(), "KRITIS", StringComparison.OrdinalIgnoreCase))
                        totalKritis++;

                    string kem = r["satuan_kemasan"]?.ToString() ?? string.Empty;
                    decimal qtyKem = r["qty_per_kemasan"] == DBNull.Value ? 1m : Convert.ToDecimal(r["qty_per_kemasan"]);
                    string sat = r["satuan_dasar"]?.ToString() ?? string.Empty;

                    r["info_kemasan"] = !string.IsNullOrWhiteSpace(kem) && qtyKem > 1m
                        ? $"{kem} ({qtyKem:#,##0.##} {sat})"
                        : (string.IsNullOrWhiteSpace(kem) ? "-" : kem);
                }

                _dgvBarang.DataSource = dt;
                FormatGrid();

                string warnText = warnings.Count > 0 ? $"  |  Peringatan: {string.Join("; ", warnings)}" : string.Empty;
                _lblSummary.Text = $"{dt.Rows.Count:N0} barang  ·  {totalKritis:N0} stok kritis{warnText}";
            }
            catch (Exception ex)
            {
                MessageBox.Show("Gagal memuat data barang:\n" + ex.Message,
                    "Kesalahan", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                Cursor = Cursors.Default;
            }
        }

        private void FormatGrid()
        {
            if (_dgvBarang.Columns.Count == 0) return;

            string[] visible = { "kode_gudang", "kode_barang", "nama_barang", "stok_saat_ini", "min_stock", "satuan_dasar", "info_kemasan", "kode_rak", "status_stok" };
            foreach (DataGridViewColumn col in _dgvBarang.Columns)
                col.Visible = Array.IndexOf(visible, col.Name) >= 0;

            SetCol("kode_gudang", "Gudang", 80);
            SetCol("kode_barang", "Kode", 95);
            SetCol("nama_barang", "Nama Barang", 210);
            SetCol("stok_saat_ini", "Stok", 72, DataGridViewContentAlignment.MiddleRight, "#,##0.##");
            SetCol("min_stock", "Min", 65, DataGridViewContentAlignment.MiddleRight, "#,##0.##");
            SetCol("satuan_dasar", "Satuan", 65);
            SetCol("info_kemasan", "Kemasan", 112);
            SetCol("kode_rak", "Rak", 62);
            SetCol("status_stok", "Status", 72);
        }

        private void SetCol(
            string name,
            string header,
            int weight,
            DataGridViewContentAlignment align = DataGridViewContentAlignment.MiddleLeft,
            string format = null)
        {
            if (!_dgvBarang.Columns.Contains(name)) return;
            var c = _dgvBarang.Columns[name];
            c.HeaderText = header;
            c.FillWeight = weight;
            c.DefaultCellStyle.Alignment = align;
            if (!string.IsNullOrEmpty(format))
                c.DefaultCellStyle.Format = format;
        }

        private void DgvBarang_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0) return;
            var col = _dgvBarang.Columns[e.ColumnIndex].Name;
            var val = e.Value?.ToString() ?? string.Empty;

            if (col == "kode_gudang")
            {
                e.CellStyle.ForeColor = UiTheme.GetGudangColor(val);
                e.CellStyle.Font = UiTheme.FontBodyBold;
            }
            else if (col == "status_stok")
            {
                e.CellStyle.Font = UiTheme.FontSmallBold;
                e.CellStyle.ForeColor = val == "KRITIS" ? UiTheme.Danger : UiTheme.Emerald;
            }
            else if (col == "kode_rak" && string.IsNullOrWhiteSpace(val))
            {
                e.Value = "-";
                e.CellStyle.ForeColor = UiTheme.TextMuted;
            }
        }
    }
}
