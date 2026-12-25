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
    public class UcManajemenUser : UserControl
    {
        private readonly UserRepository _repo = new UserRepository();
        private DataTable _sourceTable;
        private int _editingUserId;

        private Guna2TextBox _txtSearch;
        private DataGridView _dgvUsers;

        private Label _lblFormTitle;
        private Guna2TextBox _txtUsername;
        private Guna2TextBox _txtNamaLengkap;
        private Guna2ComboBox _cmbRole;
        private Guna2CheckBox _chkAksesAll;
        private Guna2CheckBox _chkObat;
        private Guna2CheckBox _chkEng;
        private Guna2CheckBox _chkWh;
        private Guna2TextBox _txtPassword;
        private Guna2TextBox _txtPasswordConfirm;
        private Label _lblPasswordHint;
        private Guna2CheckBox _chkAktif;
        private Guna2Button _btnSimpan;
        private Guna2Button _btnBaru;

        public UcManajemenUser()
        {
            InitializeUi();
            LoadGrid();
            ResetForm();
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
            tlp.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58));
            tlp.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42));
            Controls.Add(tlp);

            // Left Card: List of Users
            var pnlLeft = UiTheme.CreateCardPanel();
            pnlLeft.Dock = DockStyle.Fill;
            pnlLeft.Margin = new Padding(0, 0, 12, 0);

            var pnlToolbar = new Panel { Dock = DockStyle.Top, Height = 48 };
            _txtSearch = new Guna2TextBox
            {
                AutoScaleMode = AutoScaleMode.None,
                Font = UiTheme.FontBody,
                Location = new Point(0, 4),
                Size = new Size(260, 36),
                BorderRadius = 6,
                BorderColor = UiTheme.Border,
                PlaceholderText = "Cari pengguna..."
            };
            _txtSearch.TextChanged += (s, e) => ApplyFilter();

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

            pnlToolbar.Controls.Add(_txtSearch);
            pnlToolbar.Controls.Add(btnRefresh);

            _dgvUsers = new DataGridView { Dock = DockStyle.Fill };
            UiTheme.StyleDataGridView(_dgvUsers);
            _dgvUsers.CellClick += DgvUsers_CellClick;
            _dgvUsers.CellFormatting += DgvUsers_CellFormatting;

            pnlLeft.Controls.Add(_dgvUsers);
            pnlLeft.Controls.Add(pnlToolbar);
            _dgvUsers.BringToFront();
            tlp.Controls.Add(pnlLeft, 0, 0);

            // Right Card: User Editor
            var pnlRight = UiTheme.CreateCardPanel();
            pnlRight.Dock = DockStyle.Fill;
            pnlRight.AutoScroll = true;

            var pnlFormHeader = new Panel { Dock = DockStyle.Top, Height = 40 };
            _lblFormTitle = new Label
            {
                Text = "Pengguna Baru",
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
            pnlFormHeader.Controls.Add(_lblFormTitle);
            pnlFormHeader.Controls.Add(_btnBaru);

            var pnlFields = new Panel
            {
                Dock = DockStyle.Top,
                Height = 500,
                Padding = new Padding(0, 8, 0, 8)
            };

            int y = 6;
            _txtUsername = AddField(pnlFields, "Username *", ref y, "Username");
            _txtNamaLengkap = AddField(pnlFields, "Nama *", ref y, "Nama lengkap");

            // Role dropdown
            pnlFields.Controls.Add(MakeLabel("Role *", 0, y));
            _cmbRole = new Guna2ComboBox
            {
                Location = new Point(0, y + 20),
                Width = 360,
                Height = 36,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                BorderRadius = 6,
                BorderColor = UiTheme.Border,
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = UiTheme.FontBody
            };
            _cmbRole.Items.AddRange(new object[] { "SUPERADMIN", "SUPERVISOR", "PURCHASING", "PENERIMAAN", "VIEWER" });
            pnlFields.Controls.Add(_cmbRole);
            y += 66;

            // Akses Gudang checkboxes
            pnlFields.Controls.Add(MakeLabel("Akses Gudang", 0, y));
            y += 22;
            _chkAksesAll = MakeCheckBox("Semua Gudang", 0, y);
            _chkAksesAll.CheckedChanged += ChkAksesAll_CheckedChanged;
            pnlFields.Controls.Add(_chkAksesAll);
            y += 28;

            _chkObat = MakeCheckBox("OBAT", 18, y);
            _chkEng = MakeCheckBox("ENG", 110, y);
            _chkWh = MakeCheckBox("WH", 195, y);
            pnlFields.Controls.Add(_chkObat);
            pnlFields.Controls.Add(_chkEng);
            pnlFields.Controls.Add(_chkWh);
            y += 34;

            // Password
            _txtPassword = AddField(pnlFields, "Password", ref y, "Minimal 6 karakter");
            _txtPassword.UseSystemPasswordChar = true;

            _txtPasswordConfirm = AddField(pnlFields, "Ulangi Password", ref y, "Konfirmasi password");
            _txtPasswordConfirm.UseSystemPasswordChar = true;

            _lblPasswordHint = new Label
            {
                Location = new Point(0, y - 4),
                Size = new Size(360, 18),
                Font = UiTheme.FontSmall,
                ForeColor = UiTheme.TextMuted,
                Visible = false
            };
            pnlFields.Controls.Add(_lblPasswordHint);
            y += 6;

            _chkAktif = MakeCheckBox("Aktif", 0, y);
            _chkAktif.Checked = true;
            pnlFields.Controls.Add(_chkAktif);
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
            pnlFields.Controls.Add(_btnSimpan);

            pnlRight.Controls.Add(pnlFields);
            pnlRight.Controls.Add(pnlFormHeader);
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

        private Guna2CheckBox MakeCheckBox(string text, int x, int y)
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

        private Guna2TextBox AddField(Control parent, string label, ref int y, string placeholder = "")
        {
            parent.Controls.Add(MakeLabel(label, 0, y));
            var txt = new Guna2TextBox
            {
                AutoScaleMode = AutoScaleMode.None,
                Font = UiTheme.FontBody,
                Location = new Point(0, y + 20),
                Width = 360,
                Height = 36,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                BorderRadius = 6,
                BorderColor = UiTheme.Border,
                FocusedState = { BorderColor = UiTheme.NavyDark },
                PlaceholderText = placeholder
            };
            parent.Controls.Add(txt);
            y += 64;
            return txt;
        }

        private void ChkAksesAll_CheckedChanged(object sender, EventArgs e)
        {
            bool isAll = _chkAksesAll.Checked;
            _chkObat.Enabled = !isAll;
            _chkEng.Enabled = !isAll;
            _chkWh.Enabled = !isAll;
            if (isAll)
            {
                _chkObat.Checked = true;
                _chkEng.Checked = true;
                _chkWh.Checked = true;
            }
        }

        private void LoadGrid()
        {
            try
            {
                _sourceTable = _repo.GetAllDataTable();
                _dgvUsers.DataSource = _sourceTable;
                FormatGrid();
                ApplyFilter();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Gagal memuat data user:\n" + ex.Message,
                    "Kesalahan", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void FormatGrid()
        {
            if (_dgvUsers.Columns.Count == 0) return;
            string[] visible = { "username", "nama_lengkap", "role", "akses_gudang", "status_label" };
            foreach (DataGridViewColumn col in _dgvUsers.Columns)
                col.Visible = Array.IndexOf(visible, col.Name) >= 0;

            _dgvUsers.Columns["username"].HeaderText = "Username";
            _dgvUsers.Columns["username"].FillWeight = 90;
            _dgvUsers.Columns["nama_lengkap"].HeaderText = "Nama Lengkap";
            _dgvUsers.Columns["nama_lengkap"].FillWeight = 140;
            _dgvUsers.Columns["role"].HeaderText = "Role";
            _dgvUsers.Columns["role"].FillWeight = 90;
            _dgvUsers.Columns["akses_gudang"].HeaderText = "Akses Gudang";
            _dgvUsers.Columns["akses_gudang"].FillWeight = 85;
            _dgvUsers.Columns["status_label"].HeaderText = "Status";
            _dgvUsers.Columns["status_label"].FillWeight = 65;
        }

        private void ApplyFilter()
        {
            if (_sourceTable == null) return;
            var kw = DbHelper.EscapeRowFilterLike(_txtSearch.Text.Trim());
            _sourceTable.DefaultView.RowFilter = string.IsNullOrEmpty(kw)
                ? string.Empty
                : $"username LIKE '%{kw}%' OR nama_lengkap LIKE '%{kw}%' OR role LIKE '%{kw}%' OR akses_gudang LIKE '%{kw}%'";
        }

        private void DgvUsers_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0) return;
            var col = _dgvUsers.Columns[e.ColumnIndex].Name;
            var val = e.Value?.ToString() ?? string.Empty;

            if (col == "status_label")
            {
                e.CellStyle.ForeColor = val == "AKTIF" ? UiTheme.Emerald : UiTheme.Danger;
                e.CellStyle.Font = UiTheme.FontSmallBold;
            }
            else if (col == "role")
            {
                e.CellStyle.Font = UiTheme.FontSmallBold;
                e.CellStyle.ForeColor = val == "SUPERADMIN" ? UiTheme.NavyDark : UiTheme.Slate;
            }
        }

        private void DgvUsers_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;
            var row = _dgvUsers.Rows[e.RowIndex];
            if (row.Cells["id_user"].Value == null) return;

            int id = Convert.ToInt32(row.Cells["id_user"].Value);
            var user = _repo.GetById(id);
            if (user == null) return;

            _editingUserId = user.IdUser;
            _lblFormTitle.Text = $"Edit: {user.Username}";
            _txtUsername.Text = user.Username;
            _txtNamaLengkap.Text = user.NamaLengkap;
            _cmbRole.SelectedItem = user.Role;
            _chkAktif.Checked = user.Aktif;
            _txtPassword.Text = string.Empty;
            _txtPassword.PlaceholderText = "Kosongkan jika tidak diubah";
            _txtPasswordConfirm.Text = string.Empty;
            _btnSimpan.Text = "Simpan";

            if (string.Equals(user.AksesGudang, "ALL", StringComparison.OrdinalIgnoreCase))
            {
                _chkAksesAll.Checked = true;
            }
            else
            {
                _chkAksesAll.Checked = false;
                var tokens = (user.AksesGudang ?? string.Empty)
                    .Split(new[] { ',', ';', ' ' }, StringSplitOptions.RemoveEmptyEntries)
                    .Select(x => x.Trim().ToUpperInvariant())
                    .ToList();
                _chkObat.Checked = tokens.Contains("OBAT");
                _chkEng.Checked = tokens.Contains("ENG");
                _chkWh.Checked = tokens.Contains("WH");
            }
        }

        private void ResetForm()
        {
            _editingUserId = 0;
            _lblFormTitle.Text = "Pengguna Baru";
            _txtUsername.Text = string.Empty;
            _txtNamaLengkap.Text = string.Empty;
            _cmbRole.SelectedItem = "PURCHASING";
            _chkAksesAll.Checked = true;
            _txtPassword.Text = string.Empty;
            _txtPassword.PlaceholderText = "Minimal 6 karakter";
            _txtPasswordConfirm.Text = string.Empty;
            _chkAktif.Checked = true;
            _btnSimpan.Text = "Simpan";
            _txtUsername.Focus();
        }

        private string CollectAksesGudang()
        {
            if (_chkAksesAll.Checked) return "ALL";
            var list = new List<string>();
            if (_chkObat.Checked) list.Add("OBAT");
            if (_chkEng.Checked) list.Add("ENG");
            if (_chkWh.Checked) list.Add("WH");
            return list.Count == 0 ? "ALL" : string.Join(",", list);
        }

        private void BtnSimpan_Click(object sender, EventArgs e)
        {
            string username = _txtUsername.Text.Trim();
            string nama = _txtNamaLengkap.Text.Trim();
            string role = _cmbRole.SelectedItem?.ToString() ?? "PURCHASING";
            string pwd = _txtPassword.Text;
            string pwd2 = _txtPasswordConfirm.Text;

            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(nama))
            {
                MessageBox.Show("Username dan Nama Lengkap wajib diisi.", "Validasi",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (username.Contains(" "))
            {
                MessageBox.Show("Username tidak boleh mengandung spasi.", "Validasi",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (_editingUserId == UserSession.CurrentUser?.IdUser && !_chkAktif.Checked)
            {
                MessageBox.Show("Anda tidak dapat menonaktifkan akun yang sedang digunakan login.", "Validasi",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (_editingUserId == 0 && string.IsNullOrEmpty(pwd))
            {
                MessageBox.Show("Password wajib diisi untuk user baru.", "Validasi",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (!string.IsNullOrEmpty(pwd))
            {
                if (pwd.Length < 6)
                {
                    MessageBox.Show("Password minimal 6 karakter.", "Validasi",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                if (pwd != pwd2)
                {
                    MessageBox.Show("Konfirmasi password tidak cocok.", "Validasi",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
            }

            try
            {
                if (_repo.UsernameExists(username, _editingUserId == 0 ? (int?)null : _editingUserId))
                {
                    MessageBox.Show($"Username `{username}` sudah terdaftar. Gunakan username lain.", "Duplikat",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                var model = new UserModel
                {
                    IdUser = _editingUserId,
                    Username = username,
                    NamaLengkap = nama,
                    Role = role,
                    AksesGudang = CollectAksesGudang(),
                    Aktif = _chkAktif.Checked
                };

                _repo.Save(model, string.IsNullOrEmpty(pwd) ? null : pwd);
                MessageBox.Show("Data user berhasil disimpan.", "Sukses",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);

                LoadGrid();
                ResetForm();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Gagal menyimpan user:\n" + ex.Message,
                    "Kesalahan", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
