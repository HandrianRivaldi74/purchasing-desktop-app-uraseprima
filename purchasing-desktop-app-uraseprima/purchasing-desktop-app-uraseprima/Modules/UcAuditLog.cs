using System;
using System.Drawing;
using System.Windows.Forms;
using Guna.UI2.WinForms;
using PurchasingUP.Core;
using PurchasingUP.Repositories;

namespace PurchasingUP.Modules
{
    public class UcAuditLog : UserControl
    {
        private readonly AuditLogRepository _repo = new AuditLogRepository();

        private DateTimePicker _dtpDari;
        private DateTimePicker _dtpSampai;
        private Guna2ComboBox _cmbAksi;
        private Guna2ComboBox _cmbGudang;
        private Guna2TextBox _txtKeyword;
        private DataGridView _dgvLogs;
        private Label _lblCount;

        public UcAuditLog()
        {
            InitializeUi();
            LoadFilterChoices();
            LoadLogs();
        }

        private void InitializeUi()
        {
            BackColor = UiTheme.Canvas;
            Font = UiTheme.FontBody;

            var card = UiTheme.CreateCardPanel();
            card.Dock = DockStyle.Fill;
            Controls.Add(card);

            // Filter bar
            var pnlFilter = new Panel { Dock = DockStyle.Top, Height = 64 };

            pnlFilter.Controls.Add(MakeLabel("Dari", 0, 2));
            _dtpDari = new DateTimePicker
            {
                Location = new Point(0, 22),
                Size = new Size(125, 34),
                Format = DateTimePickerFormat.Short,
                Value = DateTime.Today.AddDays(-7)
            };
            pnlFilter.Controls.Add(_dtpDari);

            pnlFilter.Controls.Add(MakeLabel("Sampai", 136, 2));
            _dtpSampai = new DateTimePicker
            {
                Location = new Point(136, 22),
                Size = new Size(125, 34),
                Format = DateTimePickerFormat.Short,
                Value = DateTime.Today
            };
            pnlFilter.Controls.Add(_dtpSampai);

            pnlFilter.Controls.Add(MakeLabel("Aksi", 274, 2));
            _cmbAksi = new Guna2ComboBox
            {
                Location = new Point(274, 20),
                Size = new Size(165, 34),
                BorderRadius = 6,
                BorderColor = UiTheme.Border,
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = UiTheme.FontSmall
            };
            pnlFilter.Controls.Add(_cmbAksi);

            pnlFilter.Controls.Add(MakeLabel("Gudang", 450, 2));
            _cmbGudang = new Guna2ComboBox
            {
                Location = new Point(450, 20),
                Size = new Size(105, 34),
                BorderRadius = 6,
                BorderColor = UiTheme.Border,
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = UiTheme.FontSmall
            };
            _cmbGudang.Items.AddRange(new object[] { "SEMUA", "OBAT", "ENG", "WH" });
            _cmbGudang.SelectedIndex = 0;
            pnlFilter.Controls.Add(_cmbGudang);

            pnlFilter.Controls.Add(MakeLabel("Cari", 566, 2));
            _txtKeyword = new Guna2TextBox
            {
                AutoScaleMode = AutoScaleMode.None,
                Font = UiTheme.FontSmall,
                Location = new Point(566, 20),
                Size = new Size(210, 34),
                BorderRadius = 6,
                BorderColor = UiTheme.Border,
                PlaceholderText = "User, dokumen, keterangan..."
            };
            _txtKeyword.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) LoadLogs(); };
            pnlFilter.Controls.Add(_txtKeyword);

            var btnTampil = new Guna2Button
            {
                Text = "Cari",
                Location = new Point(786, 20),
                Size = new Size(88, 34),
                BorderRadius = 6,
                FillColor = UiTheme.Emerald,
                ForeColor = Color.White,
                Font = UiTheme.FontSmallBold,
                Cursor = Cursors.Hand
            };
            btnTampil.Click += (s, e) => LoadLogs();
            pnlFilter.Controls.Add(btnTampil);

            _lblCount = new Label
            {
                Dock = DockStyle.Bottom,
                Height = 26,
                Font = UiTheme.FontSmall,
                ForeColor = UiTheme.TextMuted,
                TextAlign = ContentAlignment.MiddleLeft
            };

            _dgvLogs = new DataGridView { Dock = DockStyle.Fill };
            UiTheme.StyleDataGridView(_dgvLogs);

            card.Controls.Add(_dgvLogs);
            card.Controls.Add(pnlFilter);
            card.Controls.Add(_lblCount);
            _dgvLogs.BringToFront();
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

        private void LoadFilterChoices()
        {
            try
            {
                _cmbAksi.Items.Clear();
                foreach (var a in _repo.GetDistinctAksi())
                    _cmbAksi.Items.Add(a);

                if (_cmbAksi.Items.Count > 0)
                    _cmbAksi.SelectedIndex = 0;
            }
            catch
            {
                _cmbAksi.Items.Add("SEMUA");
                _cmbAksi.SelectedIndex = 0;
            }
        }

        private void LoadLogs()
        {
            try
            {
                var dt = _repo.GetLogs(
                    _dtpDari.Value.Date,
                    _dtpSampai.Value.Date,
                    _cmbAksi.SelectedItem?.ToString(),
                    _cmbGudang.SelectedItem?.ToString(),
                    _txtKeyword.Text.Trim(),
                    limit: 500);

                _dgvLogs.DataSource = dt;
                FormatGrid();
                _lblCount.Text = $"{dt.Rows.Count:N0} data";
            }
            catch (Exception ex)
            {
                MessageBox.Show("Gagal memuat riwayat:\n" + ex.Message,
                    "Kesalahan", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void FormatGrid()
        {
            if (_dgvLogs.Columns.Count == 0) return;

            if (_dgvLogs.Columns.Contains("id_log"))
                _dgvLogs.Columns["id_log"].Visible = false;

            SetCol("waktu_str", "Waktu", 115);
            SetCol("username", "User", 85);
            SetCol("aksi", "Aksi", 130);
            SetCol("asal_gudang", "Gudang", 65);
            SetCol("no_dokumen", "Dokumen", 110);
            SetCol("ringkasan", "Keterangan", 280);
        }

        private void SetCol(string name, string header, int weight)
        {
            if (!_dgvLogs.Columns.Contains(name)) return;
            _dgvLogs.Columns[name].HeaderText = header;
            _dgvLogs.Columns[name].FillWeight = weight;
        }
    }
}
