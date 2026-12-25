using System;
using System.Drawing;
using System.Windows.Forms;
using Guna.UI2.WinForms;
using PurchasingUP.Adapters;
using PurchasingUP.Core;
using PurchasingUP.Models;
using PurchasingUP.Repositories;

namespace PurchasingUP.Modules
{
    public class UcKonfigurasiGudang : UserControl
    {
        private readonly GudangConfigRepository _repo = new GudangConfigRepository();
        private bool _isNewRecord;

        private DataGridView _dgvGudang;
        private Label _lblFormTitle;
        private Guna2TextBox _txtKode;
        private Guna2TextBox _txtNama;
        private Guna2TextBox _txtSuffix;
        private Guna2ComboBox _cmbAdapter;
        private Guna2TextBox _txtDbHost;
        private Guna2TextBox _txtDbPort;
        private Guna2TextBox _txtDbName;

        private Guna2TextBox _txtAccBranch;
        private Guna2TextBox _txtAccWarehouse;
        private Guna2TextBox _txtAccApAccount;
        private Guna2TextBox _txtAccTerms;
        private Guna2TextBox _txtAccDefVend;

        private Guna2CheckBox _chkKonversi;
        private Guna2CheckBox _chkWajibHarga;
        private Guna2CheckBox _chkAktif;

        private Label _lblTestResult;
        private Guna2Button _btnSimpan;
        private Guna2Button _btnTesKoneksi;

        public UcKonfigurasiGudang()
        {
            InitializeUi();
            LoadGrid();
        }

        private void InitializeUi()
        {
            BackColor = UiTheme.Canvas;
            Font = UiTheme.FontBody;

            var tlp = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1
            };
            tlp.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 48));
            tlp.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 52));
            Controls.Add(tlp);

            // LEFT: List of warehouses
            var pnlLeft = UiTheme.CreateCardPanel();
            pnlLeft.Dock = DockStyle.Fill;
            pnlLeft.Margin = new Padding(0, 0, 12, 0);

            var pnlLeftHeader = new Panel { Dock = DockStyle.Top, Height = 40 };
            var lblTitle = new Label
            {
                Text = "Daftar Gudang",
                Font = UiTheme.FontCardTitle,
                ForeColor = UiTheme.NavyDark,
                AutoSize = true,
                Location = new Point(0, 8)
            };

            var btnRefresh = new Guna2Button
            {
                Text = "Muat Ulang",
                Size = new Size(94, 30),
                BorderRadius = 6,
                FillColor = UiTheme.Slate,
                ForeColor = Color.White,
                Font = UiTheme.FontSmallBold,
                Dock = DockStyle.Right,
                Cursor = Cursors.Hand
            };
            btnRefresh.Click += (s, e) => LoadGrid();

            pnlLeftHeader.Controls.Add(lblTitle);
            pnlLeftHeader.Controls.Add(btnRefresh);

            _dgvGudang = new DataGridView { Dock = DockStyle.Fill };
            UiTheme.StyleDataGridView(_dgvGudang);
            _dgvGudang.CellClick += DgvGudang_CellClick;
            _dgvGudang.CellFormatting += DgvGudang_CellFormatting;

            pnlLeft.Controls.Add(_dgvGudang);
            pnlLeft.Controls.Add(pnlLeftHeader);
            _dgvGudang.BringToFront();
            tlp.Controls.Add(pnlLeft, 0, 0);

            // RIGHT: Detail editor
            var pnlRight = UiTheme.CreateCardPanel();
            pnlRight.Dock = DockStyle.Fill;
            pnlRight.AutoScroll = true;

            var pnlHeader = new Panel { Dock = DockStyle.Top, Height = 40 };
            _lblFormTitle = new Label
            {
                Text = "Pengaturan Gudang",
                Font = UiTheme.FontCardTitle,
                ForeColor = UiTheme.NavyDark,
                AutoSize = true,
                Location = new Point(0, 8)
            };

            var btnTambah = new Guna2Button
            {
                Text = "+ Baru",
                Size = new Size(84, 30),
                BorderRadius = 6,
                FillColor = UiTheme.Info,
                ForeColor = Color.White,
                Font = UiTheme.FontSmallBold,
                Dock = DockStyle.Right,
                Cursor = Cursors.Hand
            };
            btnTambah.Click += (s, e) => PrepareNew();

            pnlHeader.Controls.Add(_lblFormTitle);
            pnlHeader.Controls.Add(btnTambah);

            var pnlForm = new Panel
            {
                Dock = DockStyle.Top,
                Height = 610,
                Padding = new Padding(0, 8, 6, 12)
            };

            int y = 4;
            _txtKode = AddBox(pnlForm, "Kode *", 0, y, 120, "OBAT");
            _txtSuffix = AddBox(pnlForm, "Suffix *", 134, y, 120, "OBT");

            pnlForm.Controls.Add(MakeLabel("Adapter", 268, y));
            _cmbAdapter = new Guna2ComboBox
            {
                Location = new Point(268, y + 20),
                Size = new Size(195, 34),
                BorderRadius = 6,
                BorderColor = UiTheme.Border,
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = UiTheme.FontBody
            };
            _cmbAdapter.Items.AddRange(new object[] { "GUDANG_OBAT", "GUDANG_ENG", "GUDANG_WH", "STD" });
            pnlForm.Controls.Add(_cmbAdapter);
            y += 62;

            _txtNama = AddBox(pnlForm, "Nama Gudang *", 0, y, 463, "Nama gudang");
            _txtNama.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            y += 64;

            pnlForm.Controls.Add(MakeSectionLabel("Database", 0, y));
            y += 22;

            _txtDbHost = AddBox(pnlForm, "Host *", 0, y, 190, "192.104.30.224");
            _txtDbPort = AddBox(pnlForm, "Port *", 204, y, 80, "3306");
            _txtDbName = AddBox(pnlForm, "Database *", 298, y, 165, "gudang");
            y += 66;

            pnlForm.Controls.Add(MakeSectionLabel("ACCURATE", 0, y));
            y += 22;

            _txtAccBranch = AddBox(pnlForm, "Branch Code", 0, y, 224, "2125890400");
            _txtAccWarehouse = AddBox(pnlForm, "Warehouse ID", 238, y, 225, "OBAT");
            y += 62;

            _txtAccApAccount = AddBox(pnlForm, "Akun Hutang", 0, y, 148, "210102");
            _txtAccTerms = AddBox(pnlForm, "Termin", 160, y, 130, "C.O.D");
            _txtAccDefVend = AddBox(pnlForm, "Vendor Default", 302, y, 161, "S-200241IDR");
            y += 66;

            _chkKonversi = MakeCheck("Konversi kemasan (DUS/TONG ke satuan dasar)", 0, y);
            pnlForm.Controls.Add(_chkKonversi);
            y += 28;

            _chkWajibHarga = MakeCheck("Wajib isi harga di OP && BTB", 0, y);
            pnlForm.Controls.Add(_chkWajibHarga);
            y += 28;

            _chkAktif = MakeCheck("Gudang Aktif", 0, y);
            pnlForm.Controls.Add(_chkAktif);
            y += 36;

            _btnSimpan = new Guna2Button
            {
                Text = "Simpan",
                Location = new Point(0, y),
                Size = new Size(130, 38),
                BorderRadius = 6,
                FillColor = UiTheme.Emerald,
                HoverState = { FillColor = UiTheme.EmeraldHover },
                ForeColor = Color.White,
                Font = UiTheme.FontBodyBold,
                Cursor = Cursors.Hand
            };
            _btnSimpan.Click += BtnSimpan_Click;

            _btnTesKoneksi = new Guna2Button
            {
                Text = "Tes Koneksi",
                Location = new Point(140, y),
                Size = new Size(126, 38),
                BorderRadius = 6,
                FillColor = UiTheme.Slate,
                ForeColor = Color.White,
                Font = UiTheme.FontSmallBold,
                Cursor = Cursors.Hand
            };
            _btnTesKoneksi.Click += BtnTesKoneksi_Click;

            pnlForm.Controls.Add(_btnSimpan);
            pnlForm.Controls.Add(_btnTesKoneksi);
            y += 46;

            _lblTestResult = new Label
            {
                Location = new Point(0, y),
                Size = new Size(463, 44),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                Font = UiTheme.FontSmall,
                ForeColor = UiTheme.TextMuted,
                Text = string.Empty
            };
            pnlForm.Controls.Add(_lblTestResult);

            pnlRight.Controls.Add(pnlForm);
            pnlRight.Controls.Add(pnlHeader);
            tlp.Controls.Add(pnlRight, 1, 0);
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

        private Label MakeSectionLabel(string text, int x, int y)
        {
            return new Label
            {
                Text = text,
                Font = new Font("Segoe UI", 8f, FontStyle.Bold),
                ForeColor = UiTheme.NavyDark,
                AutoSize = true,
                Location = new Point(x, y)
            };
        }

        private Guna2TextBox AddBox(Control parent, string label, int x, int y, int width, string placeholder)
        {
            parent.Controls.Add(MakeLabel(label, x, y));
            var tb = new Guna2TextBox
            {
                AutoScaleMode = AutoScaleMode.None,
                Font = UiTheme.FontBody,
                Location = new Point(x, y + 20),
                Size = new Size(width, 34),
                BorderRadius = 6,
                BorderColor = UiTheme.Border,
                FocusedState = { BorderColor = UiTheme.NavyDark },
                PlaceholderText = placeholder
            };
            parent.Controls.Add(tb);
            return tb;
        }

        private Guna2CheckBox MakeCheck(string text, int x, int y)
        {
            return new Guna2CheckBox
            {
                Text = text,
                Location = new Point(x, y),
                AutoSize = true,
                Font = UiTheme.FontBody,
                ForeColor = UiTheme.TextPrimary,
                CheckedState = { FillColor = UiTheme.NavyDark, BorderColor = UiTheme.NavyDark }
            };
        }

        private void LoadGrid()
        {
            try
            {
                var dt = _repo.GetAllDataTable();
                _dgvGudang.DataSource = dt;

                string[] visible = { "kode_gudang", "nama_gudang", "db_name", "accurate_branch_code", "status_label" };
                foreach (DataGridViewColumn col in _dgvGudang.Columns)
                    col.Visible = Array.IndexOf(visible, col.Name) >= 0;

                _dgvGudang.Columns["kode_gudang"].HeaderText = "Kode";
                _dgvGudang.Columns["kode_gudang"].FillWeight = 62;
                _dgvGudang.Columns["nama_gudang"].HeaderText = "Nama Gudang";
                _dgvGudang.Columns["nama_gudang"].FillWeight = 135;
                _dgvGudang.Columns["db_name"].HeaderText = "DB Target";
                _dgvGudang.Columns["db_name"].FillWeight = 85;
                _dgvGudang.Columns["accurate_branch_code"].HeaderText = "BranchCode";
                _dgvGudang.Columns["accurate_branch_code"].FillWeight = 95;
                _dgvGudang.Columns["status_label"].HeaderText = "Status";
                _dgvGudang.Columns["status_label"].FillWeight = 68;

                if (_dgvGudang.Rows.Count > 0)
                {
                    LoadIntoForm(_dgvGudang.Rows[0].Cells["kode_gudang"].Value?.ToString());
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Gagal memuat konfigurasi gudang:\n" + ex.Message,
                    "Kesalahan", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void DgvGudang_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0) return;
            var col = _dgvGudang.Columns[e.ColumnIndex].Name;
            var val = e.Value?.ToString() ?? string.Empty;

            if (col == "kode_gudang")
            {
                e.CellStyle.ForeColor = UiTheme.GetGudangColor(val);
                e.CellStyle.Font = UiTheme.FontBodyBold;
            }
            else if (col == "status_label")
            {
                e.CellStyle.ForeColor = val == "AKTIF" ? UiTheme.Emerald : UiTheme.TextMuted;
                e.CellStyle.Font = UiTheme.FontSmallBold;
            }
        }

        private void DgvGudang_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;
            var kode = _dgvGudang.Rows[e.RowIndex].Cells["kode_gudang"].Value?.ToString();
            LoadIntoForm(kode);
        }

        private void LoadIntoForm(string kodeGudang)
        {
            if (string.IsNullOrWhiteSpace(kodeGudang)) return;
            var cfg = _repo.GetByKode(kodeGudang);
            if (cfg == null) return;

            _isNewRecord = false;
            _lblFormTitle.Text = $"{cfg.NamaGudang} ({cfg.KodeGudang})";
            _txtKode.Text = cfg.KodeGudang;
            _txtKode.ReadOnly = true;
            _txtNama.Text = cfg.NamaGudang;
            _txtSuffix.Text = cfg.SuffixDokumen;
            _cmbAdapter.SelectedItem = _cmbAdapter.Items.Contains(cfg.AdapterKey) ? cfg.AdapterKey : "STD";
            _txtDbHost.Text = cfg.DbHost;
            _txtDbPort.Text = cfg.DbPort.ToString();
            _txtDbName.Text = cfg.DbName;
            _txtAccBranch.Text = cfg.AccurateBranchCode ?? string.Empty;
            _txtAccWarehouse.Text = cfg.AccurateWarehouseId ?? string.Empty;
            _txtAccApAccount.Text = cfg.AccurateApAccount ?? string.Empty;
            _txtAccTerms.Text = cfg.AccurateTermsId ?? "C.O.D";
            _txtAccDefVend.Text = cfg.AccurateDefaultVend ?? string.Empty;
            _chkKonversi.Checked = cfg.WajibKonversiKemasan;
            _chkWajibHarga.Checked = cfg.WajibHargaDiOp;
            _chkAktif.Checked = cfg.Aktif;
            _lblTestResult.Text = string.Empty;
        }

        private void PrepareNew()
        {
            _isNewRecord = true;
            _lblFormTitle.Text = "Gudang Baru";
            _txtKode.ReadOnly = false;
            _txtKode.Text = string.Empty;
            _txtNama.Text = string.Empty;
            _txtSuffix.Text = string.Empty;
            _cmbAdapter.SelectedItem = "STD";
            _txtDbHost.Text = AppConfigManager.Current.Server;
            _txtDbPort.Text = AppConfigManager.Current.Port.ToString();
            _txtDbName.Text = string.Empty;
            _txtAccBranch.Text = string.Empty;
            _txtAccWarehouse.Text = string.Empty;
            _txtAccApAccount.Text = string.Empty;
            _txtAccTerms.Text = "C.O.D";
            _txtAccDefVend.Text = string.Empty;
            _chkKonversi.Checked = true;
            _chkWajibHarga.Checked = false;
            _chkAktif.Checked = false;
            _lblTestResult.Text = string.Empty;
            _txtKode.Focus();
        }

        private void BtnSimpan_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(_txtKode.Text) ||
                string.IsNullOrWhiteSpace(_txtNama.Text) ||
                string.IsNullOrWhiteSpace(_txtSuffix.Text) ||
                string.IsNullOrWhiteSpace(_txtDbName.Text))
            {
                MessageBox.Show("Kode Gudang, Nama Gudang, Suffix Dokumen, dan Nama Database wajib diisi.",
                    "Validasi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (!int.TryParse(_txtDbPort.Text.Trim(), out int port) || port <= 0)
                port = 3306;

            try
            {
                var cfg = new GudangConfigModel
                {
                    KodeGudang = _txtKode.Text.Trim().ToUpperInvariant(),
                    NamaGudang = _txtNama.Text.Trim(),
                    SuffixDokumen = _txtSuffix.Text.Trim().ToUpperInvariant(),
                    AdapterKey = _cmbAdapter.SelectedItem?.ToString() ?? "STD",
                    DbHost = string.IsNullOrWhiteSpace(_txtDbHost.Text) ? "192.104.30.224" : _txtDbHost.Text.Trim(),
                    DbPort = port,
                    DbName = _txtDbName.Text.Trim(),
                    AccurateBranchCode = _txtAccBranch.Text.Trim(),
                    AccurateWarehouseId = _txtAccWarehouse.Text.Trim(),
                    AccurateApAccount = _txtAccApAccount.Text.Trim(),
                    AccurateTermsId = _txtAccTerms.Text.Trim(),
                    AccurateDefaultVend = _txtAccDefVend.Text.Trim(),
                    WajibKonversiKemasan = _chkKonversi.Checked,
                    WajibHargaDiOp = _chkWajibHarga.Checked,
                    Aktif = _chkAktif.Checked
                };

                _repo.Save(cfg, _isNewRecord);
                MessageBox.Show($"Konfigurasi gudang `{cfg.KodeGudang}` berhasil disimpan.",
                    "Sukses", MessageBoxButtons.OK, MessageBoxIcon.Information);

                LoadGrid();
                LoadIntoForm(cfg.KodeGudang);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Gagal menyimpan konfigurasi gudang:\n" + ex.Message,
                    "Kesalahan", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnTesKoneksi_Click(object sender, EventArgs e)
        {
            string host = _txtDbHost.Text.Trim();
            string db = _txtDbName.Text.Trim();
            if (!int.TryParse(_txtDbPort.Text.Trim(), out int port) || port <= 0) port = 3306;

            Cursor = Cursors.WaitCursor;
            _lblTestResult.ForeColor = UiTheme.Info;
            _lblTestResult.Text = $"Menguji koneksi & adapter ke {host}:{port}/{db}...";

            try
            {
                var tempCfg = new GudangConfigModel
                {
                    KodeGudang = string.IsNullOrWhiteSpace(_txtKode.Text) ? "TEST" : _txtKode.Text.Trim().ToUpperInvariant(),
                    AdapterKey = _cmbAdapter.SelectedItem?.ToString() ?? "STD",
                    DbHost = host,
                    DbPort = port,
                    DbName = db
                };

                var adapter = GudangAdapterFactory.Create(tempCfg);
                if (adapter.CekKesiapanTabel(out string ringkasan))
                {
                    _lblTestResult.ForeColor = UiTheme.Emerald;
                    _lblTestResult.Text = ringkasan;
                }
                else
                {
                    _lblTestResult.ForeColor = UiTheme.Danger;
                    _lblTestResult.Text = ringkasan;
                }
            }
            finally
            {
                Cursor = Cursors.Default;
            }
        }
    }
}
