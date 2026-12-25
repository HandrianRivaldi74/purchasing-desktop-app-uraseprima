using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using Guna.UI2.WinForms;
using PurchasingUP.Core;
using PurchasingUP.Models;
using PurchasingUP.Repositories;

namespace PurchasingUP.Modules
{
    public class UcMasterSupplier : UserControl
    {
        private readonly SupplierRepository _repo = new SupplierRepository();
        private readonly GudangConfigRepository _gudangRepo = new GudangConfigRepository();

        private DataTable _sourceTable;
        private int _editingId;

        private Guna2TextBox _txtSearch;
        private Guna2ComboBox _cmbFilterStatus;
        private DataGridView _dgvSuppliers;

        private Label _lblFormTitle;
        private Guna2TextBox _txtKode;
        private Guna2TextBox _txtNama;
        private Guna2TextBox _txtPic;
        private Guna2TextBox _txtTelepon;
        private Guna2TextBox _txtNpwp;
        private Guna2TextBox _txtTermin;
        private Guna2ComboBox _cmbMataUang;
        private Guna2TextBox _txtAlamat;
        private Guna2TextBox _txtKeterangan;
        private Guna2CheckBox _chkAktif;

        // Sub-panel pemetaan VendorID ACCURATE dinamis per gudang
        private readonly Dictionary<string, Guna2TextBox> _accurateMapInputs = new Dictionary<string, Guna2TextBox>();
        private Panel _pnlAccurateMapContainer;

        private Guna2Button _btnBaru;
        private Guna2Button _btnSimpan;
        private Guna2Button _btnHapus;

        public UcMasterSupplier()
        {
            InitializeUi();
            BuildAccurateMappingInputs();
            LoadGrid();
            ResetForm();
            ApplyPermissions();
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
            tlp.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 56));
            tlp.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 44));
            Controls.Add(tlp);

            // LEFT: List & Search
            var pnlLeft = UiTheme.CreateCardPanel();
            pnlLeft.Dock = DockStyle.Fill;
            pnlLeft.Margin = new Padding(0, 0, 12, 0);

            var pnlTool = new Panel { Dock = DockStyle.Top, Height = 48 };
            _txtSearch = new Guna2TextBox
            {
                AutoScaleMode = AutoScaleMode.None,
                Font = UiTheme.FontBody,
                Location = new Point(0, 4),
                Size = new Size(250, 36),
                BorderRadius = 6,
                BorderColor = UiTheme.Border,
                PlaceholderText = "Cari supplier..."
            };
            _txtSearch.TextChanged += (s, e) => ApplyFilter();

            _cmbFilterStatus = new Guna2ComboBox
            {
                Location = new Point(260, 4),
                Size = new Size(115, 36),
                BorderRadius = 6,
                BorderColor = UiTheme.Border,
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = UiTheme.FontBody
            };
            _cmbFilterStatus.Items.AddRange(new object[] { "SEMUA", "AKTIF", "NONAKTIF" });
            _cmbFilterStatus.SelectedIndex = 0;
            _cmbFilterStatus.SelectedIndexChanged += (s, e) => ApplyFilter();

            var btnRefresh = new Guna2Button
            {
                Text = "Muat Ulang",
                Size = new Size(94, 36),
                BorderRadius = 6,
                FillColor = UiTheme.Slate,
                ForeColor = Color.White,
                Font = UiTheme.FontSmallBold,
                Dock = DockStyle.Right,
                Cursor = Cursors.Hand
            };
            btnRefresh.Click += (s, e) => LoadGrid();

            pnlTool.Controls.Add(_txtSearch);
            pnlTool.Controls.Add(_cmbFilterStatus);
            pnlTool.Controls.Add(btnRefresh);

            _dgvSuppliers = new DataGridView { Dock = DockStyle.Fill };
            UiTheme.StyleDataGridView(_dgvSuppliers);
            _dgvSuppliers.CellClick += DgvSuppliers_CellClick;
            _dgvSuppliers.CellFormatting += DgvSuppliers_CellFormatting;

            pnlLeft.Controls.Add(_dgvSuppliers);
            pnlLeft.Controls.Add(pnlTool);
            _dgvSuppliers.BringToFront();
            tlp.Controls.Add(pnlLeft, 0, 0);

            // RIGHT: Editor Form + ACCURATE Mapping
            var pnlRight = UiTheme.CreateCardPanel();
            pnlRight.Dock = DockStyle.Fill;
            pnlRight.AutoScroll = true;

            var pnlHeader = new Panel { Dock = DockStyle.Top, Height = 40 };
            _lblFormTitle = new Label
            {
                Text = "Supplier Baru",
                Font = UiTheme.FontCardTitle,
                ForeColor = UiTheme.NavyDark,
                AutoSize = true,
                Location = new Point(0, 8)
            };

            _btnBaru = new Guna2Button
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
            _btnBaru.Click += (s, e) => ResetForm();

            pnlHeader.Controls.Add(_lblFormTitle);
            pnlHeader.Controls.Add(_btnBaru);

            var pnlForm = new Panel
            {
                Dock = DockStyle.Top,
                Height = 680,
                Padding = new Padding(0, 8, 6, 12)
            };

            int y = 4;
            // Row 1: Kode + Mata Uang + Termin
            _txtKode = AddHalfField(pnlForm, "Kode *", 0, y, 165, "SUP-001");
            pnlForm.Controls.Add(MakeLabel("Mata Uang", 180, y));
            _cmbMataUang = new Guna2ComboBox
            {
                Location = new Point(180, y + 20),
                Size = new Size(105, 34),
                BorderRadius = 6,
                BorderColor = UiTheme.Border,
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = UiTheme.FontBody
            };
            _cmbMataUang.Items.AddRange(new object[] { "IDR", "USD", "JPY", "EUR", "SGD" });
            pnlForm.Controls.Add(_cmbMataUang);

            _txtTermin = AddHalfField(pnlForm, "Termin", 298, y, 125, "C.O.D");
            y += 62;

            // Row 2: Nama Supplier
            _txtNama = AddFullField(pnlForm, "Nama Supplier *", ref y, "Nama perusahaan / supplier");

            // Row 3: PIC + Telepon
            _txtPic = AddHalfField(pnlForm, "PIC", 0, y, 205, "Nama kontak");
            _txtTelepon = AddHalfField(pnlForm, "Telepon", 218, y, 205, "No. telepon / WA");
            y += 62;

            // Row 4: NPWP
            _txtNpwp = AddFullField(pnlForm, "NPWP", ref y, "Opsional");

            // Row 5: Alamat
            pnlForm.Controls.Add(MakeLabel("Alamat", 0, y));
            _txtAlamat = new Guna2TextBox
            {
                AutoScaleMode = AutoScaleMode.None,
                Font = UiTheme.FontBody,
                Location = new Point(0, y + 20),
                Width = 423,
                Height = 52,
                Multiline = true,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                BorderRadius = 6,
                BorderColor = UiTheme.Border,
                FocusedState = { BorderColor = UiTheme.NavyDark }
            };
            pnlForm.Controls.Add(_txtAlamat);
            y += 80;

            // Row 6: Catatan
            _txtKeterangan = AddFullField(pnlForm, "Catatan", ref y, "Opsional");

            // Section: Kode Vendor ACCURATE
            var lblAccSection = new Label
            {
                Text = "Kode Vendor ACCURATE",
                Font = UiTheme.FontSmallBold,
                ForeColor = UiTheme.NavyDark,
                AutoSize = true,
                Location = new Point(0, y + 4)
            };
            pnlForm.Controls.Add(lblAccSection);
            y += 24;

            _pnlAccurateMapContainer = new Panel
            {
                Location = new Point(0, y),
                Width = 423,
                Height = 135,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                BackColor = UiTheme.Canvas,
                Padding = new Padding(10)
            };
            _pnlAccurateMapContainer.Paint += (s, e) =>
            {
                using (var pen = new Pen(UiTheme.Border, 1))
                    e.Graphics.DrawRectangle(pen, 0, 0, _pnlAccurateMapContainer.Width - 1, _pnlAccurateMapContainer.Height - 1);
            };
            pnlForm.Controls.Add(_pnlAccurateMapContainer);
            y += 146;

            _chkAktif = new Guna2CheckBox
            {
                Text = "Aktif",
                Location = new Point(0, y),
                AutoSize = true,
                Checked = true,
                Font = UiTheme.FontBody,
                ForeColor = UiTheme.TextPrimary,
                CheckedState = { FillColor = UiTheme.Emerald, BorderColor = UiTheme.Emerald }
            };
            pnlForm.Controls.Add(_chkAktif);
            y += 34;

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

            _btnHapus = new Guna2Button
            {
                Text = "Hapus",
                Location = new Point(140, y),
                Size = new Size(92, 38),
                BorderRadius = 6,
                FillColor = UiTheme.Danger,
                ForeColor = Color.White,
                Font = UiTheme.FontBodyBold,
                Cursor = Cursors.Hand,
                Visible = false
            };
            _btnHapus.Click += BtnHapus_Click;

            pnlForm.Controls.Add(_btnSimpan);
            pnlForm.Controls.Add(_btnHapus);

            pnlRight.Controls.Add(pnlForm);
            pnlRight.Controls.Add(pnlHeader);
            tlp.Controls.Add(pnlRight, 1, 0);
        }

        private void BuildAccurateMappingInputs()
        {
            _pnlAccurateMapContainer.Controls.Clear();
            _accurateMapInputs.Clear();

            List<GudangConfigModel> gudangs;
            try
            {
                gudangs = _gudangRepo.GetAll();
            }
            catch
            {
                gudangs = new List<GudangConfigModel>
                {
                    new GudangConfigModel { KodeGudang = "OBAT", NamaGudang = "Gudang Obat" },
                    new GudangConfigModel { KodeGudang = "ENG", NamaGudang = "Gudang Engineering" },
                    new GudangConfigModel { KodeGudang = "WH", NamaGudang = "Gudang Warehouse" }
                };
            }

            int y = 10;
            foreach (var g in gudangs)
            {
                var lblBadge = new Label
                {
                    Text = $"{g.KodeGudang}",
                    Font = UiTheme.FontSmallBold,
                    ForeColor = Color.White,
                    BackColor = UiTheme.GetGudangColor(g.KodeGudang),
                    TextAlign = ContentAlignment.MiddleCenter,
                    Location = new Point(10, y + 4),
                    Size = new Size(56, 24)
                };

                var lblName = new Label
                {
                    Text = g.NamaGudang,
                    Font = UiTheme.FontSmall,
                    ForeColor = UiTheme.TextSecondary,
                    Location = new Point(74, y + 7),
                    Size = new Size(120, 20)
                };

                var txtVend = new Guna2TextBox
                {
                    AutoScaleMode = AutoScaleMode.None,
                    Font = UiTheme.FontSmall,
                    Location = new Point(196, y),
                    Size = new Size(214, 32),
                    Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                    BorderRadius = 5,
                    BorderColor = UiTheme.Border,
                    FocusedState = { BorderColor = UiTheme.NavyDark },
                    PlaceholderText = g.KodeGudang == "OBAT" ? "mis. S-200241IDR" : "VendorID ACCURATE (opsional)"
                };

                _pnlAccurateMapContainer.Controls.Add(lblBadge);
                _pnlAccurateMapContainer.Controls.Add(lblName);
                _pnlAccurateMapContainer.Controls.Add(txtVend);
                _accurateMapInputs[g.KodeGudang] = txtVend;

                y += 38;
            }

            _pnlAccurateMapContainer.Height = Math.Max(126, y + 8);
        }

        private void ApplyPermissions()
        {
            bool canEdit = UserSession.CanManageSupplier;
            _btnBaru.Visible = canEdit;
            _btnSimpan.Visible = canEdit;
            if (!canEdit)
            {
                _btnHapus.Visible = false;
                _lblFormTitle.Text = "Detail Supplier (Mode Lihat Saja)";
            }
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

        private Guna2TextBox AddFullField(Control parent, string label, ref int y, string placeholder)
        {
            parent.Controls.Add(MakeLabel(label, 0, y));
            var txt = new Guna2TextBox
            {
                AutoScaleMode = AutoScaleMode.None,
                Font = UiTheme.FontBody,
                Location = new Point(0, y + 20),
                Width = 423,
                Height = 34,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                BorderRadius = 6,
                BorderColor = UiTheme.Border,
                FocusedState = { BorderColor = UiTheme.NavyDark },
                PlaceholderText = placeholder
            };
            parent.Controls.Add(txt);
            y += 62;
            return txt;
        }

        private Guna2TextBox AddHalfField(Control parent, string label, int x, int y, int width, string placeholder)
        {
            parent.Controls.Add(MakeLabel(label, x, y));
            var txt = new Guna2TextBox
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
            parent.Controls.Add(txt);
            return txt;
        }

        private void LoadGrid()
        {
            try
            {
                _sourceTable = _repo.GetAllDataTable();
                _dgvSuppliers.DataSource = _sourceTable;
                FormatGrid();
                ApplyFilter();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Gagal memuat data supplier:\n" + ex.Message,
                    "Kesalahan", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void FormatGrid()
        {
            if (_dgvSuppliers.Columns.Count == 0) return;

            string[] visible = { "kode_supplier", "nama_supplier", "kontak_pic", "telepon", "termin_default", "accurate_mapping", "status_label" };
            foreach (DataGridViewColumn col in _dgvSuppliers.Columns)
                col.Visible = Array.IndexOf(visible, col.Name) >= 0;

            SetCol("kode_supplier", "Kode", 75);
            SetCol("nama_supplier", "Nama Supplier", 160);
            SetCol("kontak_pic", "PIC", 85);
            SetCol("telepon", "Telepon", 85);
            SetCol("termin_default", "Termin", 65);
            SetCol("accurate_mapping", "Mapping ACCURATE", 130);
            SetCol("status_label", "Status", 65);
        }

        private void SetCol(string name, string header, int weight)
        {
            if (!_dgvSuppliers.Columns.Contains(name)) return;
            _dgvSuppliers.Columns[name].HeaderText = header;
            _dgvSuppliers.Columns[name].FillWeight = weight;
        }

        private void ApplyFilter()
        {
            if (_sourceTable == null) return;
            var parts = new List<string>();

            var kw = DbHelper.EscapeRowFilterLike(_txtSearch.Text.Trim());
            if (!string.IsNullOrEmpty(kw))
            {
                parts.Add($"(kode_supplier LIKE '%{kw}%' OR nama_supplier LIKE '%{kw}%' OR kontak_pic LIKE '%{kw}%' OR telepon LIKE '%{kw}%' OR accurate_mapping LIKE '%{kw}%')");
            }

            var status = _cmbFilterStatus.SelectedItem?.ToString() ?? "SEMUA";
            if (status == "AKTIF") parts.Add("aktif = 1");
            else if (status == "NONAKTIF") parts.Add("aktif = 0");

            _sourceTable.DefaultView.RowFilter = string.Join(" AND ", parts);
        }

        private void DgvSuppliers_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0) return;
            var col = _dgvSuppliers.Columns[e.ColumnIndex].Name;
            var val = e.Value?.ToString() ?? string.Empty;

            if (col == "kode_supplier")
            {
                e.CellStyle.Font = UiTheme.FontBodyBold;
                e.CellStyle.ForeColor = UiTheme.NavyDark;
            }
            else if (col == "status_label")
            {
                e.CellStyle.Font = UiTheme.FontSmallBold;
                e.CellStyle.ForeColor = val == "AKTIF" ? UiTheme.Emerald : UiTheme.Danger;
            }
        }

        private void DgvSuppliers_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;
            var row = _dgvSuppliers.Rows[e.RowIndex];
            if (row.Cells["id_supplier"].Value == null) return;

            int id = Convert.ToInt32(row.Cells["id_supplier"].Value);
            var supp = _repo.GetById(id);
            if (supp == null) return;

            _editingId = supp.IdSupplier;
            _lblFormTitle.Text = $"Edit: {supp.KodeSupplier}";
            _txtKode.Text = supp.KodeSupplier;
            _txtNama.Text = supp.NamaSupplier;
            _txtPic.Text = supp.KontakPic ?? string.Empty;
            _txtTelepon.Text = supp.Telepon ?? string.Empty;
            _txtNpwp.Text = supp.Npwp ?? string.Empty;
            _txtTermin.Text = supp.TerminDefault ?? "C.O.D";
            _cmbMataUang.SelectedItem = _cmbMataUang.Items.Contains(supp.MataUang) ? supp.MataUang : "IDR";
            _txtAlamat.Text = supp.Alamat ?? string.Empty;
            _txtKeterangan.Text = supp.Keterangan ?? string.Empty;
            _chkAktif.Checked = supp.Aktif;

            foreach (var tb in _accurateMapInputs.Values)
                tb.Text = string.Empty;

            var maps = _repo.GetAccurateMaps(supp.IdSupplier);
            foreach (var m in maps)
            {
                if (_accurateMapInputs.TryGetValue(m.KodeGudang, out var tb))
                    tb.Text = m.AccurateVendorId;
            }

            _btnSimpan.Text = "Simpan";
            _btnHapus.Visible = UserSession.CanManageSupplier;
        }

        private void ResetForm()
        {
            _editingId = 0;
            _lblFormTitle.Text = "Supplier Baru";
            try { _txtKode.Text = _repo.GenerateNextKode(); }
            catch { _txtKode.Text = "SUP-001"; }

            _txtNama.Text = string.Empty;
            _txtPic.Text = string.Empty;
            _txtTelepon.Text = string.Empty;
            _txtNpwp.Text = string.Empty;
            _txtTermin.Text = "C.O.D";
            _cmbMataUang.SelectedItem = "IDR";
            _txtAlamat.Text = string.Empty;
            _txtKeterangan.Text = string.Empty;
            _chkAktif.Checked = true;

            foreach (var tb in _accurateMapInputs.Values)
                tb.Text = string.Empty;

            _btnSimpan.Text = "Simpan";
            _btnHapus.Visible = false;
            _txtNama.Focus();
        }

        private void BtnSimpan_Click(object sender, EventArgs e)
        {
            string kode = _txtKode.Text.Trim().ToUpperInvariant();
            string nama = _txtNama.Text.Trim();

            if (string.IsNullOrWhiteSpace(kode) || string.IsNullOrWhiteSpace(nama))
            {
                MessageBox.Show("Kode Supplier dan Nama Supplier wajib diisi.", "Validasi",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                if (_repo.KodeExists(kode, _editingId == 0 ? (int?)null : _editingId))
                {
                    MessageBox.Show($"Kode Supplier `{kode}` sudah digunakan.", "Duplikat",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                var model = new SupplierModel
                {
                    IdSupplier = _editingId,
                    KodeSupplier = kode,
                    NamaSupplier = nama,
                    KontakPic = _txtPic.Text.Trim(),
                    Telepon = _txtTelepon.Text.Trim(),
                    Npwp = _txtNpwp.Text.Trim(),
                    TerminDefault = string.IsNullOrWhiteSpace(_txtTermin.Text) ? "C.O.D" : _txtTermin.Text.Trim(),
                    MataUang = _cmbMataUang.SelectedItem?.ToString() ?? "IDR",
                    Alamat = _txtAlamat.Text.Trim(),
                    Keterangan = _txtKeterangan.Text.Trim(),
                    Aktif = _chkAktif.Checked
                };

                var maps = _accurateMapInputs
                    .Where(kv => !string.IsNullOrWhiteSpace(kv.Value.Text))
                    .Select(kv => new SupplierAccurateMapModel
                    {
                        KodeGudang = kv.Key,
                        AccurateVendorId = kv.Value.Text.Trim()
                    })
                    .ToList();

                _repo.Save(model, maps);
                MessageBox.Show("Data supplier & pemetaan ACCURATE berhasil disimpan.", "Sukses",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);

                LoadGrid();
                ResetForm();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Gagal menyimpan supplier:\n" + ex.Message,
                    "Kesalahan", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnHapus_Click(object sender, EventArgs e)
        {
            if (_editingId <= 0) return;

            var confirm = MessageBox.Show(
                $"Hapus supplier `{_txtKode.Text}` - {_txtNama.Text}?\n\n" +
                "Catatan: Jika supplier sudah pernah dipakai di OP/BTB, sebaiknya cukup nonaktifkan (uncheck 'Supplier Aktif') agar riwayat tetap terjaga.",
                "Konfirmasi Hapus Supplier",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning);

            if (confirm != DialogResult.Yes) return;

            try
            {
                _repo.Delete(_editingId, _txtKode.Text.Trim(), _txtNama.Text.Trim());
                MessageBox.Show("Supplier berhasil dihapus.", "Sukses",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);

                LoadGrid();
                ResetForm();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Gagal menghapus supplier:\n" + ex.Message,
                    "Kesalahan", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
