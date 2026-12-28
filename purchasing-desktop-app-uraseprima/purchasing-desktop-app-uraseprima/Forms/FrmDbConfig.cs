using System;
using System.Drawing;
using System.Windows.Forms;
using Guna.UI2.WinForms;
using PurchasingUP.Core;

namespace PurchasingUP.Forms
{
    public class FrmDbConfig : Form
    {
        private Guna2TextBox _txtServer;
        private Guna2TextBox _txtPort;
        private Guna2TextBox _txtDatabase;
        private Guna2TextBox _txtUsername;
        private Guna2TextBox _txtPassword;
        private Label _lblStatus;
        private Guna2Button _btnTest;
        private Guna2Button _btnInitDb;
        private Guna2Button _btnSave;
        private Guna2Button _btnCancel;

        public FrmDbConfig()
        {
            InitializeUi();
            LoadCurrentSettings();
        }

        private void InitializeUi()
        {
            Text = "Pengaturan Koneksi Database MariaDB";
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            Size = new Size(520, 480);
            BackColor = UiTheme.Canvas;
            Font = UiTheme.FontBody;
            UiTheme.ApplyFormIcon(this);

            // Header
            var pnlHeader = new Panel
            {
                Dock = DockStyle.Top,
                Height = 68,
                BackColor = UiTheme.NavyDark,
                Padding = new Padding(20, 12, 20, 10)
            };

            var lblTitle = new Label
            {
                Text = "Koneksi Database",
                Font = UiTheme.FontPageTitle,
                ForeColor = Color.White,
                AutoSize = true,
                Location = new Point(20, 12)
            };

            var lblSub = new Label
            {
                Text = "Pengaturan server MariaDB untuk aplikasi Purchasing",
                Font = UiTheme.FontSmall,
                ForeColor = ColorTranslator.FromHtml("#CBD5E1"),
                AutoSize = true,
                Location = new Point(22, 40)
            };

            pnlHeader.Controls.Add(lblTitle);
            pnlHeader.Controls.Add(lblSub);
            Controls.Add(pnlHeader);

            // Body card
            var pnlBody = new Panel
            {
                Location = new Point(20, 84),
                Size = new Size(464, 300),
                BackColor = UiTheme.CardBg,
                Padding = new Padding(18)
            };
            pnlBody.Paint += (s, e) =>
            {
                using (var pen = new Pen(UiTheme.Border, 1))
                    e.Graphics.DrawRectangle(pen, 0, 0, pnlBody.Width - 1, pnlBody.Height - 1);
            };
            Controls.Add(pnlBody);

            int y = 16;
            _txtServer = AddInputRow(pnlBody, "Server", y, 270);
            _txtPort = AddInputRow(pnlBody, "Port", y, 130, 305);
            y += 62;

            _txtDatabase = AddInputRow(pnlBody, "Database", y, 420);
            y += 62;

            _txtUsername = AddInputRow(pnlBody, "Username", y, 200);
            _txtPassword = AddInputRow(pnlBody, "Password", y, 205, 235);
            _txtPassword.UseSystemPasswordChar = true;
            y += 68;

            _lblStatus = new Label
            {
                Location = new Point(18, y),
                Size = new Size(428, 60),
                Font = UiTheme.FontSmall,
                ForeColor = UiTheme.TextMuted,
                UseMnemonic = false,
                Text = string.Empty
            };
            pnlBody.Controls.Add(_lblStatus);

            // Footer buttons
            _btnTest = CreateButton("Tes Koneksi", UiTheme.Slate, new Point(20, 398), new Size(110, 36));
            _btnTest.Click += BtnTest_Click;

            _btnInitDb = CreateButton("Inisialisasi DB", UiTheme.Info, new Point(138, 398), new Size(125, 36));
            _btnInitDb.Click += BtnInitDb_Click;

            _btnCancel = CreateButton("Batal", UiTheme.TextMuted, new Point(282, 398), new Size(82, 36));
            _btnCancel.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };

            _btnSave = CreateButton("Simpan", UiTheme.Emerald, new Point(372, 398), new Size(112, 36));
            _btnSave.Click += BtnSave_Click;

            Controls.Add(_btnTest);
            Controls.Add(_btnInitDb);
            Controls.Add(_btnCancel);
            Controls.Add(_btnSave);
        }

        private Guna2TextBox AddInputRow(Control parent, string labelText, int top, int width, int left = 18)
        {
            var lbl = new Label
            {
                Text = labelText,
                Font = UiTheme.FontSmallBold,
                ForeColor = UiTheme.TextSecondary,
                AutoSize = true,
                Location = new Point(left, top)
            };
            parent.Controls.Add(lbl);

            var txt = new Guna2TextBox
            {
                AutoScaleMode = AutoScaleMode.None,
                Font = UiTheme.FontBody,
                Location = new Point(left, top + 20),
                Size = new Size(width, 34),
                BorderRadius = 6,
                BorderColor = UiTheme.Border,
                FocusedState = { BorderColor = UiTheme.NavyDark },
                ForeColor = UiTheme.TextPrimary
            };
            parent.Controls.Add(txt);
            return txt;
        }

        private static Guna2Button CreateButton(string text, Color fill, Point location, Size size)
        {
            return new Guna2Button
            {
                Text = text,
                FillColor = fill,
                ForeColor = Color.White,
                BorderRadius = 6,
                Font = UiTheme.FontSmallBold,
                Location = location,
                Size = size,
                Cursor = Cursors.Hand
            };
        }

        private void LoadCurrentSettings()
        {
            var cfg = AppConfigManager.Current;
            _txtServer.Text = cfg.Server;
            _txtPort.Text = cfg.Port.ToString();
            _txtDatabase.Text = cfg.Database;
            _txtUsername.Text = cfg.Username;
            _txtPassword.Text = cfg.Password;
        }

        private DbConnectionSettings CollectSettings()
        {
            if (!int.TryParse(_txtPort.Text.Trim(), out int port) || port <= 0)
                port = 3306;

            return new DbConnectionSettings
            {
                Server = _txtServer.Text.Trim(),
                Port = port,
                Database = string.IsNullOrWhiteSpace(_txtDatabase.Text) ? "purchasing" : _txtDatabase.Text.Trim(),
                Username = _txtUsername.Text.Trim(),
                Password = _txtPassword.Text
            };
        }

        private void BtnTest_Click(object sender, EventArgs e)
        {
            var cfg = CollectSettings();
            SetStatus("Menguji koneksi ke MariaDB...", UiTheme.Info);
            Cursor = Cursors.WaitCursor;

            try
            {
                if (DbHelper.TestConnection(out string version, out string err, cfg, includeDatabase: true))
                {
                    SetStatus($"Koneksi BERHASIL! Server: MariaDB {version} | Database `{cfg.Database}` siap digunakan.", UiTheme.Emerald);
                }
                else
                {
                    // Coba tes tanpa nama database untuk melihat apakah hanya DB `purchasing` yang belum dibuat
                    if (DbHelper.TestConnection(out string srvVer, out _, cfg, includeDatabase: false))
                    {
                        SetStatus($"Server MariaDB ({srvVer}) terhubung, tetapi database `{cfg.Database}` belum ditemukan.\nKlik tombol 'Inisialisasi DB' untuk membuatnya otomatis.", UiTheme.Warning);
                    }
                    else
                    {
                        SetStatus("Koneksi GAGAL: " + err, UiTheme.Danger);
                    }
                }
            }
            finally
            {
                Cursor = Cursors.Default;
            }
        }

        private void BtnInitDb_Click(object sender, EventArgs e)
        {
            var cfg = CollectSettings();
            var confirm = MessageBox.Show(
                $"Jalankan skrip DDL `Database\\001_init_purchasing.sql` ke database `{cfg.Database}` pada server {cfg.Server}:{cfg.Port}?\n\n" +
                $"Operasi ini aman (IF NOT EXISTS / INSERT IGNORE) dan akan membuat database `{cfg.Database}` (jika belum ada), seluruh tabel `pur_*`, konfigurasi 3 gudang, serta user default `admin` jika belum ada.",
                "Konfirmasi Inisialisasi Database",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (confirm != DialogResult.Yes) return;

            Cursor = Cursors.WaitCursor;
            SetStatus($"Menjalankan skrip DDL inisialisasi ke `{cfg.Database}`...", UiTheme.Info);

            try
            {
                if (DbHelper.InitializePurchasingDatabase(cfg, out string msg))
                {
                    AppConfigManager.Save(cfg);
                    SetStatus($"Inisialisasi BERHASIL! Database `{cfg.Database}` siap dipakai.", UiTheme.Emerald);
                    MessageBox.Show(msg, "Inisialisasi Berhasil", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                else
                {
                    SetStatus(msg, UiTheme.Danger);
                    MessageBox.Show(msg, "Inisialisasi Gagal", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            finally
            {
                Cursor = Cursors.Default;
            }
        }

        private void BtnSave_Click(object sender, EventArgs e)
        {
            var cfg = CollectSettings();
            if (string.IsNullOrWhiteSpace(cfg.Server) || string.IsNullOrWhiteSpace(cfg.Username))
            {
                SetStatus("Server dan Username wajib diisi.", UiTheme.Danger);
                return;
            }

            AppConfigManager.Save(cfg);
            DialogResult = DialogResult.OK;
            Close();
        }

        private void SetStatus(string text, Color color)
        {
            _lblStatus.Text = text;
            _lblStatus.ForeColor = color;
        }
    }
}
