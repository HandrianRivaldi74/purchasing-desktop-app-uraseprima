using System;
using System.Drawing;
using System.Windows.Forms;
using Guna.UI2.WinForms;
using PurchasingUP.Adapters;
using PurchasingUP.Core;
using PurchasingUP.Forms;
using PurchasingUP.Repositories;
using PurchasingUP.Services;

namespace PurchasingUP.Modules
{
    public class UcOrderPembelian : UserControl
    {
        private readonly OrderPembelianRepository _repo = new OrderPembelianRepository();

        private Guna2ComboBox _cmbGudang;
        private Guna2ComboBox _cmbStatus;
        private Guna2TextBox _txtCari;
        private DataGridView _dgvOp;
        private DataGridView _dgvDetail;
        private Label _lblDetailTitle;
        private Label _lblFooter;

        private string _selectedNoOp;

        public UcOrderPembelian()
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

            // TOP CARD: Daftar OP
            var cardTop = UiTheme.CreateCardPanel();
            cardTop.Dock = DockStyle.Fill;
            cardTop.Margin = new Padding(0, 0, 0, 12);

            var pnlTool = new Panel { Dock = DockStyle.Top, Height = 50, Padding = new Padding(0, 2, 0, 12) };

            var pnlLeftFilters = new Panel { Dock = DockStyle.Left, Width = 240, BackColor = Color.Transparent };
            _cmbGudang = UiTheme.CreateComboBox(0, 2, 96, editable: false, smallFont: true);
            _cmbGudang.SelectedIndexChanged += (s, e) => LoadList();
            pnlLeftFilters.Controls.Add(_cmbGudang);

            _cmbStatus = UiTheme.CreateComboBox(102, 2, 134, editable: false, smallFont: true);
            _cmbStatus.Items.AddRange(new object[] { "AKTIF", "SEMUA", "DIPESAN", "PARSIAL", "SELESAI", "DIBATALKAN" });
            _cmbStatus.SelectedIndex = 0;
            _cmbStatus.SelectedIndexChanged += (s, e) => LoadList();
            pnlLeftFilters.Controls.Add(_cmbStatus);

            var pnlSearchWrap = new Panel { Dock = DockStyle.Fill, Padding = new Padding(4, 2, 14, 0), BackColor = Color.Transparent };
            _txtCari = UiTheme.CreateSearchBox(0, 0, 200, "Cari No. OP, Antrian, Supplier...", _ => LoadList());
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

            var btnBuatOp = UiTheme.CreatePrimaryButton("Buat OP", 82, 34);
            btnBuatOp.Margin = new Padding(6, 0, 0, 0);
            btnBuatOp.Visible = UserSession.CanCreateOp;
            btnBuatOp.Click += BtnBuatOp_Click;

            var btnUbah = UiTheme.CreateGhostButton("Ubah OP", 96, 34, UiIcon.Edit);
            btnUbah.Margin = new Padding(6, 0, 0, 0);
            btnUbah.Visible = UserSession.CanCreateOp;
            btnUbah.Click += BtnUbahOp_Click;

            var btnCetak = UiTheme.CreateGhostButton("Cetak OP", 96, 34, UiIcon.Print);
            btnCetak.Margin = new Padding(6, 0, 0, 0);
            btnCetak.Click += BtnCetak_Click;

            var btnRefresh = UiTheme.CreateGhostButton("Muat Ulang", 108, 34, UiIcon.Refresh);
            btnRefresh.Margin = new Padding(6, 0, 0, 0);
            btnRefresh.Click += (s, e) => LoadList();

            var btnBatal = UiTheme.CreateDangerSoftButton("Batalkan", 92, 34, UiIcon.Cancel);
            btnBatal.Margin = new Padding(6, 0, 0, 0);
            btnBatal.Visible = UserSession.CanCreateOp;
            btnBatal.Click += BtnBatal_Click;

            flwActions.Controls.Add(btnBuatOp);
            flwActions.Controls.Add(btnUbah);
            flwActions.Controls.Add(btnCetak);
            flwActions.Controls.Add(btnRefresh);
            flwActions.Controls.Add(btnBatal);

            pnlTool.Controls.Add(pnlSearchWrap);
            pnlTool.Controls.Add(pnlLeftFilters);
            pnlTool.Controls.Add(flwActions);
            pnlSearchWrap.BringToFront();

            _lblFooter = new Label
            {
                Dock = DockStyle.Bottom,
                Height = 22,
                Font = UiTheme.FontSmall,
                ForeColor = UiTheme.TextMuted
            };

            _dgvOp = new DataGridView { Dock = DockStyle.Fill };
            UiTheme.StyleDataGridView(_dgvOp);
            _dgvOp.CellClick += DgvOp_CellClick;
            _dgvOp.CellFormatting += DgvOp_CellFormatting;

            cardTop.Controls.Add(_dgvOp);
            cardTop.Controls.Add(pnlTool);
            cardTop.Controls.Add(_lblFooter);
            _dgvOp.BringToFront();
            tlp.Controls.Add(cardTop, 0, 0);

            // BOTTOM CARD: Rincian OP
            var cardBottom = UiTheme.CreateCardPanel();
            cardBottom.Dock = DockStyle.Fill;

            var pnlDetHeader = new Panel { Dock = DockStyle.Top, Height = 34 };
            _lblDetailTitle = new Label
            {
                Text = "Rincian Order Pembelian",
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
            if (_cmbGudang.SelectedItem == null || _cmbStatus.SelectedItem == null) return;

            try
            {
                var dt = _repo.GetList(_cmbGudang.SelectedItem.ToString(), _cmbStatus.SelectedItem.ToString(), _txtCari.Text.Trim());
                _dgvOp.DataSource = dt;
                FormatOpGrid();
                _lblFooter.Text = $"{dt.Rows.Count:N0} order pembelian";

                if (_dgvOp.Rows.Count > 0)
                {
                    SelectRow(0);
                }
                else
                {
                    _selectedNoOp = null;
                    _lblDetailTitle.Text = "Rincian Order Pembelian";
                    _dgvDetail.DataSource = null;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Gagal memuat order pembelian:\n" + ex.Message, "Kesalahan", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void FormatOpGrid()
        {
            if (_dgvOp.Columns.Count == 0) return;

            string[] visible = { "no_op", "no_antrian", "asal_gudang", "tgl_op", "est_datang", "nama_supplier", "jml_item", "status" };
            foreach (DataGridViewColumn c in _dgvOp.Columns)
                c.Visible = Array.IndexOf(visible, c.Name) >= 0;

            SetCol(_dgvOp, "no_op", "No. OP", 130);
            SetCol(_dgvOp, "no_antrian", "Antrian", 78);
            SetCol(_dgvOp, "asal_gudang", "Gudang", 68);
            SetCol(_dgvOp, "tgl_op", "Tanggal", 82);
            SetCol(_dgvOp, "est_datang", "Est. Datang", 82);
            SetCol(_dgvOp, "nama_supplier", "Supplier", 180);
            SetCol(_dgvOp, "jml_item", "Item", 48, DataGridViewContentAlignment.MiddleCenter);
            SetCol(_dgvOp, "status", "Status", 82);
        }

        private void DgvOp_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0) SelectRow(e.RowIndex);
        }

        private void SelectRow(int rowIndex)
        {
            var noOp = _dgvOp.Rows[rowIndex].Cells["no_op"].Value?.ToString();
            if (string.IsNullOrWhiteSpace(noOp)) return;

            _selectedNoOp = noOp;
            _lblDetailTitle.Text = $"Rincian Order — {noOp}";

            var dtDet = _repo.GetDetailsDataTable(noOp);
            _dgvDetail.DataSource = dtDet;

            string[] visible = { "asal_gudang", "no_pengajuan", "kode_barang", "nama_barang", "qty_order_dasar", "qty_diterima_dasar", "sisa_terima", "satuan_dasar", "harga_satuan" };
            foreach (DataGridViewColumn c in _dgvDetail.Columns)
                c.Visible = Array.IndexOf(visible, c.Name) >= 0;

            SetCol(_dgvDetail, "asal_gudang", "Gdg", 52);
            SetCol(_dgvDetail, "no_pengajuan", "No. PP", 115);
            SetCol(_dgvDetail, "kode_barang", "Kode", 90);
            SetCol(_dgvDetail, "nama_barang", "Nama Barang", 200);
            SetCol(_dgvDetail, "qty_order_dasar", "Qty Order", 75, DataGridViewContentAlignment.MiddleRight, "#,##0.##");
            SetCol(_dgvDetail, "qty_diterima_dasar", "Diterima", 75, DataGridViewContentAlignment.MiddleRight, "#,##0.##");
            SetCol(_dgvDetail, "sisa_terima", "Sisa", 70, DataGridViewContentAlignment.MiddleRight, "#,##0.##");
            SetCol(_dgvDetail, "satuan_dasar", "Satuan", 55);
            SetCol(_dgvDetail, "harga_satuan", "Harga", 82, DataGridViewContentAlignment.MiddleRight, "#,##0.##");
        }

        private void DgvOp_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0) return;
            var col = _dgvOp.Columns[e.ColumnIndex].Name;
            var val = e.Value?.ToString() ?? string.Empty;

            if (col == "asal_gudang")
            {
                e.CellStyle.ForeColor = UiTheme.GetGudangColor(val);
                e.CellStyle.Font = UiTheme.FontBodyBold;
            }
            else if (col == "status")
            {
                e.CellStyle.Font = UiTheme.FontSmallBold;
                if (val == "SELESAI") e.CellStyle.ForeColor = UiTheme.Emerald;
                else if (val == "DIBATALKAN") e.CellStyle.ForeColor = UiTheme.Danger;
                else e.CellStyle.ForeColor = UiTheme.Info;
            }
        }

        private void BtnBuatOp_Click(object sender, EventArgs e)
        {
            using (var dlg = new FrmBuatOp())
            {
                if (dlg.ShowDialog(this) == DialogResult.OK)
                    LoadList();
            }
        }

        private void BtnUbahOp_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(_selectedNoOp)) return;
            try
            {
                var op = _repo.GetByNo(_selectedNoOp);
                if (op == null) return;
                if (op.Status == "SELESAI" || op.Status == "DIBATALKAN")
                {
                    MessageBox.Show($"OP {_selectedNoOp} sudah berstatus {op.Status} sehingga tidak dapat diubah.",
                        "Info", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                using (var dlg = new FrmEditOp(op))
                {
                    if (dlg.ShowDialog(this) == DialogResult.OK)
                        LoadList();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Gagal membuka form ubah OP:\n" + ex.Message, "Kesalahan", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnCetak_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(_selectedNoOp)) return;
            try
            {
                var op = _repo.GetByNo(_selectedNoOp);
                if (op != null) DocumentPrintService.CetakDokumenOp(op);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Gagal mencetak OP:\n" + ex.Message, "Kesalahan", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnBatal_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(_selectedNoOp)) return;
            var confirm = MessageBox.Show($"Batalkan Order Pembelian {_selectedNoOp}?", "Konfirmasi",
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
            if (confirm != DialogResult.Yes) return;

            try
            {
                _repo.Batalkan(_selectedNoOp);
                LoadList();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Tidak Dapat Dibatalkan", MessageBoxButtons.OK, MessageBoxIcon.Warning);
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
