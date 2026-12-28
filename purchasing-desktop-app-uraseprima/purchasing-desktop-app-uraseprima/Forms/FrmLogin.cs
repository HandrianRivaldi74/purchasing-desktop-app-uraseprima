using System;
using System.Drawing;
using System.Windows.Forms;
using Guna.UI2.WinForms;
using PurchasingUP.Core;
using PurchasingUP.Repositories;

namespace PurchasingUP.Forms
{
    public class FrmLogin : Form
    {
        private readonly UserRepository _userRepo = new UserRepository();

        private Guna2TextBox _txtUsername;
        private Guna2TextBox _txtPassword;
        private Label _lblTogglePwd;
        private Guna2Button _btnLogin;
        private Panel _pnlErrorBanner;
        private Label _lblError;
        private Label _lblServerInfo;
        private PictureBox _picLogo;
        private bool _passwordVisible;
        private Guna2BorderlessForm _borderless;
        private Guna2DragControl _dragHeader;
        private Guna2DragControl _dragLogo;
        private Guna2DragControl _dragSub;

        public FrmLogin()
        {
            InitializeUi();
            RefreshServerInfo();
        }

        private void InitializeUi()
        {
            AutoScaleMode = AutoScaleMode.None;
            Text = "Purchasing_UP — PT. Urase Prima";
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.None;
            Size = new Size(420, 492);
            BackColor = UiTheme.CardBg;
            Font = UiTheme.FontBody;
            DoubleBuffered = true;
            UiTheme.ApplyFormIcon(this);

            // Clean borderless corporate card with native subtle drop shadow
            _borderless = new Guna2BorderlessForm
            {
                ContainerControl = this,
                BorderRadius = 8,
                HasFormShadow = true,
                ResizeForm = false
            };

            // Gunakan TableLayoutPanel 3 baris agar layout 100% presisi & anti-overlap
            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 3,
                BackColor = UiTheme.CardBg,
                Margin = new Padding(0),
                Padding = new Padding(0)
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 138F)); // Header Brand
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));  // Form Body
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 46F));  // Footer DB Status
            Controls.Add(layout);

            // ==================== 1. HEADER BRAND ====================
            var pnlHeader = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = UiTheme.NavyDark,
                Margin = new Padding(0)
            };
            layout.Controls.Add(pnlHeader, 0, 0);

            // Drag support pada header
            _dragHeader = new Guna2DragControl { TargetControl = pnlHeader };

            // Window control buttons (Minimize & Close) yang halus di kanan atas
            var btnClose = new Button
            {
                Text = "✕",
                Size = new Size(34, 30),
                Location = new Point(380, 6),
                FlatStyle = FlatStyle.Flat,
                ForeColor = ColorTranslator.FromHtml("#94A3B8"),
                BackColor = Color.Transparent,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Regular),
                Cursor = Cursors.Hand,
                TabStop = false
            };
            btnClose.FlatAppearance.BorderSize = 0;
            btnClose.FlatAppearance.MouseOverBackColor = UiTheme.Danger;
            btnClose.MouseEnter += (s, e) => btnClose.ForeColor = Color.White;
            btnClose.MouseLeave += (s, e) => btnClose.ForeColor = ColorTranslator.FromHtml("#94A3B8");
            btnClose.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };
            pnlHeader.Controls.Add(btnClose);

            var btnMin = new Button
            {
                Text = "—",
                Size = new Size(34, 30),
                Location = new Point(346, 6),
                FlatStyle = FlatStyle.Flat,
                ForeColor = ColorTranslator.FromHtml("#94A3B8"),
                BackColor = Color.Transparent,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                Cursor = Cursors.Hand,
                TabStop = false
            };
            btnMin.FlatAppearance.BorderSize = 0;
            btnMin.FlatAppearance.MouseOverBackColor = UiTheme.NavyHover;
            btnMin.MouseEnter += (s, e) => btnMin.ForeColor = Color.White;
            btnMin.MouseLeave += (s, e) => btnMin.ForeColor = ColorTranslator.FromHtml("#94A3B8");
            btnMin.Click += (s, e) => WindowState = FormWindowState.Minimized;
            pnlHeader.Controls.Add(btnMin);

            // Logo resmi PT. Urase Prima
            var logoImg = UiTheme.LoadBrandLogo(whiteVariant: true);
            if (logoImg != null)
            {
                _picLogo = new PictureBox
                {
                    Image = logoImg,
                    SizeMode = PictureBoxSizeMode.Zoom,
                    Size = new Size(195, 58),
                    Location = new Point(36, 30),
                    BackColor = Color.Transparent
                };
                _dragLogo = new Guna2DragControl { TargetControl = _picLogo };
                pnlHeader.Controls.Add(_picLogo);
            }
            else
            {
                var lblFallbackLogo = new Label
                {
                    Text = "PT. URASE PRIMA",
                    Font = new Font("Century Gothic", 16f, FontStyle.Bold),
                    ForeColor = Color.White,
                    AutoSize = true,
                    Location = new Point(36, 40),
                    UseMnemonic = false
                };
                pnlHeader.Controls.Add(lblFallbackLogo);
            }

            var lblAppSub = new Label
            {
                Text = "Purchasing  ·  Obat · Engineering · Warehouse",
                Font = UiTheme.FontSmall,
                ForeColor = ColorTranslator.FromHtml("#CBD5E1"),
                AutoSize = true,
                Location = new Point(36, 96),
                UseMnemonic = false
            };
            _dragSub = new Guna2DragControl { TargetControl = lblAppSub };
            pnlHeader.Controls.Add(lblAppSub);

            // Garis pemisah tipis di dasar header (aksen halus 3px)
            var pnlHeaderDivider = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 3,
                BackColor = UiTheme.Emerald
            };
            pnlHeader.Controls.Add(pnlHeaderDivider);

            // ==================== 2. FORM BODY ====================
            var pnlBody = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = UiTheme.CardBg,
                Margin = new Padding(0)
            };
            layout.Controls.Add(pnlBody, 0, 1);

            const int padX = 34;
            const int fieldWidth = 352;

            var lblTitle = new Label
            {
                Text = "Masuk",
                Font = UiTheme.FontPageTitle,
                ForeColor = UiTheme.TextPrimary,
                AutoSize = true,
                Location = new Point(padX, 22),
                UseMnemonic = false
            };
            pnlBody.Controls.Add(lblTitle);

            // Username
            var lblUser = new Label
            {
                Text = "Username",
                Font = UiTheme.FontSmallBold,
                ForeColor = UiTheme.TextSecondary,
                AutoSize = true,
                Location = new Point(padX, 64)
            };
            pnlBody.Controls.Add(lblUser);

            _txtUsername = new Guna2TextBox
            {
                AutoScaleMode = AutoScaleMode.None,
                Font = UiTheme.CreateFont(UiTheme.UiFontFamily, 10f),
                Location = new Point(padX, 86),
                Size = new Size(fieldWidth, 40),
                BorderRadius = 6,
                BorderColor = ColorTranslator.FromHtml("#CBD5E1"),
                HoverState = { BorderColor = UiTheme.Slate },
                FocusedState = { BorderColor = UiTheme.NavyDark },
                FillColor = Color.White,
                PlaceholderText = "Username",
                PlaceholderForeColor = ColorTranslator.FromHtml("#94A3B8"),
                ForeColor = UiTheme.TextPrimary,
                TextOffset = new Point(6, 0),
                TabIndex = 0
            };
            pnlBody.Controls.Add(_txtUsername);

            // Password + inline toggle link
            var lblPass = new Label
            {
                Text = "Password",
                Font = UiTheme.FontSmallBold,
                ForeColor = UiTheme.TextSecondary,
                AutoSize = true,
                Location = new Point(padX, 144)
            };
            pnlBody.Controls.Add(lblPass);

            _lblTogglePwd = new Label
            {
                Text = "Tampilkan",
                Font = UiTheme.FontSmallBold,
                ForeColor = UiTheme.Slate,
                AutoSize = true,
                Cursor = Cursors.Hand,
                Top = 144
            };
            _lblTogglePwd.Click += (s, e) => TogglePasswordVisibility();
            pnlBody.Controls.Add(_lblTogglePwd);
            _lblTogglePwd.Left = padX + fieldWidth - _lblTogglePwd.PreferredWidth;

            _txtPassword = new Guna2TextBox
            {
                AutoScaleMode = AutoScaleMode.None,
                Font = UiTheme.CreateFont(UiTheme.UiFontFamily, 10f),
                Location = new Point(padX, 166),
                Size = new Size(fieldWidth, 40),
                BorderRadius = 6,
                BorderColor = ColorTranslator.FromHtml("#CBD5E1"),
                HoverState = { BorderColor = UiTheme.Slate },
                FocusedState = { BorderColor = UiTheme.NavyDark },
                FillColor = Color.White,
                PlaceholderText = "Password",
                PlaceholderForeColor = ColorTranslator.FromHtml("#94A3B8"),
                UseSystemPasswordChar = true,
                ForeColor = UiTheme.TextPrimary,
                TextOffset = new Point(6, 0),
                TabIndex = 1
            };
            pnlBody.Controls.Add(_txtPassword);

            // Inline Error Banner (tersembunyi bila tidak ada error)
            _pnlErrorBanner = new Panel
            {
                Location = new Point(padX, 218),
                Size = new Size(fieldWidth, 34),
                BackColor = ColorTranslator.FromHtml("#FEF2F2"),
                Visible = false
            };
            _pnlErrorBanner.Paint += (s, e) =>
            {
                using (var pen = new Pen(ColorTranslator.FromHtml("#FECACA"), 1))
                    e.Graphics.DrawRectangle(pen, 0, 0, _pnlErrorBanner.Width - 1, _pnlErrorBanner.Height - 1);
            };

            _lblError = new Label
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(10, 4, 10, 4),
                Font = UiTheme.FontSmall,
                ForeColor = ColorTranslator.FromHtml("#B91C1C"),
                TextAlign = ContentAlignment.MiddleLeft,
                UseMnemonic = false
            };
            _pnlErrorBanner.Controls.Add(_lblError);
            pnlBody.Controls.Add(_pnlErrorBanner);

            // Primary Submit Button
            _btnLogin = new Guna2Button
            {
                Text = "Masuk",
                Location = new Point(padX, 228),
                Size = new Size(fieldWidth, 42),
                BorderRadius = 6,
                FillColor = UiTheme.NavyDark,
                HoverState = { FillColor = UiTheme.Slate },
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 10f, FontStyle.Bold),
                Cursor = Cursors.Hand,
                TabIndex = 2
            };
            _btnLogin.Click += BtnLogin_Click;
            pnlBody.Controls.Add(_btnLogin);

            // ==================== 3. FOOTER STATUS BAR ====================
            var pnlFooter = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = ColorTranslator.FromHtml("#F8FAFC"),
                Margin = new Padding(0)
            };
            pnlFooter.Paint += (s, e) =>
            {
                using (var pen = new Pen(UiTheme.Border, 1))
                    e.Graphics.DrawLine(pen, 0, 0, pnlFooter.Width, 0);
            };
            layout.Controls.Add(pnlFooter, 0, 2);

            var pnlDot = new Panel
            {
                BackColor = UiTheme.Emerald,
                Location = new Point(padX, 20),
                Size = new Size(8, 8)
            };
            pnlFooter.Controls.Add(pnlDot);

            _lblServerInfo = new Label
            {
                Font = UiTheme.FontMono,
                ForeColor = UiTheme.TextMuted,
                AutoSize = true,
                Location = new Point(padX + 14, 16),
                UseMnemonic = false
            };
            pnlFooter.Controls.Add(_lblServerInfo);

            var lnkDbConfig = new LinkLabel
            {
                Text = "Atur Koneksi DB",
                Font = UiTheme.FontSmallBold,
                LinkColor = UiTheme.NavyDark,
                ActiveLinkColor = UiTheme.Emerald,
                LinkBehavior = LinkBehavior.HoverUnderline,
                AutoSize = true,
                Top = 16,
                TabStop = false
            };
            lnkDbConfig.Click += (s, e) => OpenDbConfig();
            pnlFooter.Controls.Add(lnkDbConfig);
            lnkDbConfig.Left = padX + fieldWidth - lnkDbConfig.PreferredWidth;

            // Border luar halus 1px pada form
            Paint += (s, e) =>
            {
                using (var pen = new Pen(ColorTranslator.FromHtml("#CBD5E1"), 1))
                    e.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
            };

            AcceptButton = _btnLogin;
            KeyPreview = true;
            KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Escape)
                {
                    DialogResult = DialogResult.Cancel;
                    Close();
                }
            };
            Shown += (s, e) => _txtUsername.Focus();
        }

        private void TogglePasswordVisibility()
        {
            _passwordVisible = !_passwordVisible;
            _txtPassword.UseSystemPasswordChar = !_passwordVisible;
            _lblTogglePwd.Text = _passwordVisible ? "Sembunyikan" : "Tampilkan";
            _lblTogglePwd.Left = 34 + 352 - _lblTogglePwd.PreferredWidth;
        }

        private void ShowError(string message)
        {
            if (string.IsNullOrWhiteSpace(message))
            {
                _pnlErrorBanner.Visible = false;
                _lblError.Text = string.Empty;
                _btnLogin.Top = 228;
            }
            else
            {
                _lblError.Text = message;
                _pnlErrorBanner.Visible = true;
                _btnLogin.Top = 262;
            }
        }

        private void RefreshServerInfo()
        {
            var cfg = AppConfigManager.Current;
            _lblServerInfo.Text = $"{cfg.Server}:{cfg.Port} / {cfg.Database}";
        }

        private void OpenDbConfig()
        {
            using (var dlg = new FrmDbConfig())
            {
                dlg.ShowDialog(this);
                RefreshServerInfo();
                ShowError(null);
            }
        }

        private void BtnLogin_Click(object sender, EventArgs e)
        {
            ShowError(null);
            string username = _txtUsername.Text.Trim();
            string password = _txtPassword.Text;

            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrEmpty(password))
            {
                ShowError("Username dan password wajib diisi.");
                if (string.IsNullOrWhiteSpace(username)) _txtUsername.Focus();
                else _txtPassword.Focus();
                return;
            }

            _btnLogin.Enabled = false;
            _btnLogin.Text = "Memeriksa...";
            Cursor = Cursors.WaitCursor;

            try
            {
                // Auto-seed admin default jika pur_user masih kosong
                DbHelper.EnsureDefaultAdminUser();

                var user = _userRepo.Authenticate(username, password, out string err);
                if (user == null)
                {
                    ShowError(err);
                    _txtPassword.SelectAll();
                    _txtPassword.Focus();
                    return;
                }

                UserSession.Login(user);
                AuditService.Log("LOGIN", null, user.Username,
                    $"Login sebagai {user.Role}");

                DialogResult = DialogResult.OK;
                Close();
            }
            catch (Exception ex)
            {
                ShowError("Koneksi database bermasalah. Klik 'Atur Koneksi DB'.");

                var openCfg = MessageBox.Show(
                    "Tidak dapat terhubung ke database `purchasing`.\n\nDetail: " + ex.Message +
                    "\n\nBuka Pengaturan Koneksi / Inisialisasi Database sekarang?",
                    "Koneksi Database Bermasalah",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning);

                if (openCfg == DialogResult.Yes)
                {
                    OpenDbConfig();
                }
            }
            finally
            {
                Cursor = Cursors.Default;
                _btnLogin.Text = "Masuk";
                _btnLogin.Enabled = true;
            }
        }
    }
}
