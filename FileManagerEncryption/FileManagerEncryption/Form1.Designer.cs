using System.Drawing;
using System.Windows.Forms;

namespace FileManagerEncryption
{
    partial class Form1
    {
        private System.ComponentModel.IContainer components = null;

        private TextBox txtPath, txtPassword;
        private Button btnBrowse, btnUp, btnNewFolder, btnCopy, btnDelete, btnEncrypt, btnDecrypt;
        private ListView lvFiles;
        private Label lblStatus, lblPassword;

        protected override void Dispose(bool disposing)
        {
            if (disposing && components != null) components.Dispose();
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            var pnlPath = new TableLayoutPanel { Dock = DockStyle.Top, Height = 40, ColumnCount = 3, RowCount = 1, Padding = new Padding(5) };
            pnlPath.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            pnlPath.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            pnlPath.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

            btnUp = new Button { Text = "↑ Yuxarı", AutoSize = true };
            txtPath = new TextBox { ReadOnly = true, Dock = DockStyle.Fill };
            btnBrowse = new Button { Text = "Qovluq seç...", AutoSize = true };
            pnlPath.Controls.Add(btnUp, 0, 0);
            pnlPath.Controls.Add(txtPath, 1, 0);
            pnlPath.Controls.Add(btnBrowse, 2, 0);

            var pnlActions = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(5) };
            btnNewFolder = new Button { Text = "Yeni qovluq", AutoSize = true };
            btnCopy = new Button { Text = "Kopyala", AutoSize = true };
            btnDelete = new Button { Text = "Sil", AutoSize = true };
            lblPassword = new Label { Text = "Şifrə:", AutoSize = true, Margin = new Padding(20, 8, 3, 0) };
            txtPassword = new TextBox { Width = 160, UseSystemPasswordChar = true, Margin = new Padding(3, 5, 3, 3) };
            btnEncrypt = new Button { Text = "Şifrələ", AutoSize = true };
            btnDecrypt = new Button { Text = "Deşifrələ", AutoSize = true };
            pnlActions.Controls.AddRange(new Control[] { btnNewFolder, btnCopy, btnDelete, lblPassword, txtPassword, btnEncrypt, btnDecrypt });

            lvFiles = new ListView { Dock = DockStyle.Fill, MultiSelect = false };
            lblStatus = new Label { Dock = DockStyle.Bottom, Height = 26, Text = "Hazır", TextAlign = ContentAlignment.MiddleLeft };

            SuspendLayout();
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            ClientSize = new Size(800, 500);
            MinimumSize = new Size(700, 400);
            StartPosition = FormStartPosition.CenterScreen;
            Text = "Fayl Meneceri və Şifrələmə";

            // Sıra vacibdir: Fill birinci əlavə olunur
            Controls.Add(lvFiles);
            Controls.Add(lblStatus);
            Controls.Add(pnlActions);
            Controls.Add(pnlPath);
            ResumeLayout(false);
            PerformLayout();
        }
    }
}
