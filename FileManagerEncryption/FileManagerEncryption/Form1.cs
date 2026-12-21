using System;
using System.IO;
using System.Security.Cryptography;
using System.Windows.Forms;

namespace FileManagerEncryption
{
    public partial class Form1 : Form
    {
        // .enc formatı: salt(16) + IV(16) + şifrəli məlumat + HMAC(32)
        private const int SaltSize = 16, IvSize = 16, MacSize = 32, Iterations = 600000;

        public Form1()
        {
            InitializeComponent();
            SetupListView();
            SetupEvents();
        }

        private void SetupListView()
        {
            lvFiles.View = View.Details;
            lvFiles.FullRowSelect = true;
            lvFiles.GridLines = true;
            lvFiles.Columns.Add("Ad", 360);
            lvFiles.Columns.Add("Növ", 100);
            lvFiles.Columns.Add("Ölçü", 100);
            lvFiles.Columns.Add("Dəyişdirilmə tarixi", 160);
        }

        private void SetupEvents()
        {
            btnBrowse.Click += (s, e) =>
            {
                using (var fbd = new FolderBrowserDialog())
                    if (fbd.ShowDialog() == DialogResult.OK) LoadDirectory(fbd.SelectedPath);
            };
            btnUp.Click += (s, e) =>
            {
                if (txtPath.Text == "") return;
                var parent = Directory.GetParent(txtPath.Text);
                if (parent != null) LoadDirectory(parent.FullName);
            };
            lvFiles.DoubleClick += (s, e) =>
            {
                string path = SelectedPath();
                if (path != null && Directory.Exists(path)) LoadDirectory(path);
            };
            btnNewFolder.Click += (s, e) => NewFolder();
            btnCopy.Click += (s, e) => CopySelected();
            btnDelete.Click += (s, e) => DeleteSelected();
            btnEncrypt.Click += (s, e) => Crypt(true);
            btnDecrypt.Click += (s, e) => Crypt(false);
        }

        private string SelectedPath()
        {
            return lvFiles.SelectedItems.Count == 0 ? null : (string)lvFiles.SelectedItems[0].Tag;
        }

        private void LoadDirectory(string path)
        {
            if (!Directory.Exists(path)) return;
            lvFiles.Items.Clear();
            txtPath.Text = path;

            try
            {
                foreach (var di in new DirectoryInfo(path).GetDirectories())
                    AddItem(di, "Qovluq", "-");
                foreach (var fi in new DirectoryInfo(path).GetFiles())
                    AddItem(fi, fi.Extension.ToUpper(), $"{fi.Length / 1024.0:F1} KB");
                lblStatus.Text = $"Cəmi element: {lvFiles.Items.Count}";
            }
            catch (Exception ex)
            {
                ShowError(ex.Message);
            }
        }

        private void AddItem(FileSystemInfo info, string type, string size)
        {
            var item = new ListViewItem(new[] { info.Name, type, size, info.LastWriteTime.ToString("dd.MM.yyyy HH:mm") });
            item.Tag = info.FullName;
            lvFiles.Items.Add(item);
        }

        private void NewFolder()
        {
            if (txtPath.Text == "") return;
            Run(() => Directory.CreateDirectory(
                Path.Combine(txtPath.Text, "Yeni_Qovluq_" + DateTime.Now.ToString("HHmmss"))),
                "Yeni qovluq yaradıldı.");
        }

        private void CopySelected()
        {
            string source = SelectedPath();
            if (source == null || !File.Exists(source)) return;

            string stem = Path.Combine(Path.GetDirectoryName(source), Path.GetFileNameWithoutExtension(source) + "_copy");
            string ext = Path.GetExtension(source);
            string dest = stem + ext;
            for (int i = 2; File.Exists(dest); i++) dest = stem + i + ext;

            Run(() => File.Copy(source, dest), "Fayl kopyalandı.");
        }

        private void DeleteSelected()
        {
            string target = SelectedPath();
            if (target == null) return;
            if (MessageBox.Show($"\"{Path.GetFileName(target)}\" silinsin? Geri qaytarmaq mümkün olmayacaq.",
                "Təsdiq", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;

            Run(() =>
            {
                if (File.Exists(target)) File.Delete(target);
                else Directory.Delete(target, true);
            }, "Element silindi.");
        }

        private void Crypt(bool encrypt)
        {
            string input = SelectedPath();
            if (input == null || !File.Exists(input)) { ShowError("Fayl seçin."); return; }
            if (txtPassword.Text == "") { ShowError("Şifrə daxil edin."); return; }
            if (!encrypt && !input.EndsWith(".enc", StringComparison.OrdinalIgnoreCase))
            {
                ShowError("Yalnız .enc faylları deşifrələnə bilər.");
                return;
            }

            string output = encrypt ? input + ".enc" : input.Substring(0, input.Length - 4);
            if (File.Exists(output) && MessageBox.Show($"\"{Path.GetFileName(output)}\" artıq mövcuddur. Üzərinə yazılsın?",
                "Təsdiq", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;

            // Əvvəlcə müvəqqəti fayla yazılır ki, xəta olsa mövcud fayl korlanmasın
            string temp = output + "." + Guid.NewGuid().ToString("N") + ".tmp";
            Run(() =>
            {
                try
                {
                    if (encrypt) EncryptFile(input, temp, txtPassword.Text);
                    else DecryptFile(input, temp, txtPassword.Text);

                    if (File.Exists(output)) File.Delete(output);
                    File.Move(temp, output);
                }
                finally
                {
                    if (File.Exists(temp)) File.Delete(temp);
                }
            }, encrypt ? "Fayl şifrələndi." : "Fayl deşifrələndi.");
        }

        private void Run(Action action, string success)
        {
            try
            {
                UseWaitCursor = true;
                action();
                LoadDirectory(txtPath.Text);
                lblStatus.Text = success;
            }
            catch (Exception ex)
            {
                ShowError(ex.Message);
            }
            finally
            {
                UseWaitCursor = false;
            }
        }

        private static void ShowError(string message)
        {
            MessageBox.Show(message, "Xəta", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }

        private static void DeriveKeys(string password, byte[] salt, out byte[] aesKey, out byte[] macKey)
        {
            byte[] keys = Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA256, 64);
            aesKey = keys[..32];
            macKey = keys[32..];
        }

        private static byte[] ComputeMac(Stream stream, long length, byte[] key)
        {
            stream.Position = 0;
            var buffer = new byte[81920];
            using (var hmac = IncrementalHash.CreateHMAC(HashAlgorithmName.SHA256, key))
            {
                while (length > 0)
                {
                    int read = stream.Read(buffer, 0, (int)Math.Min(buffer.Length, length));
                    if (read == 0) throw new EndOfStreamException();
                    hmac.AppendData(buffer, 0, read);
                    length -= read;
                }
                return hmac.GetHashAndReset();
            }
        }

        private static void EncryptFile(string input, string output, string password)
        {
            byte[] salt = RandomNumberGenerator.GetBytes(SaltSize);
            DeriveKeys(password, salt, out byte[] aesKey, out byte[] macKey);

            using (var aes = Aes.Create())
            using (var fsIn = File.OpenRead(input))
            {
                aes.Key = aesKey;
                aes.GenerateIV();
                using (var fsOut = new FileStream(output, FileMode.CreateNew))
                {
                    fsOut.Write(salt, 0, salt.Length);
                    fsOut.Write(aes.IV, 0, aes.IV.Length);
                    using (var enc = aes.CreateEncryptor())
                    using (var cs = new CryptoStream(fsOut, enc, CryptoStreamMode.Write))
                        fsIn.CopyTo(cs);
                }
            }

            using (var fs = new FileStream(output, FileMode.Open))
            {
                byte[] mac = ComputeMac(fs, fs.Length, macKey);
                fs.Write(mac, 0, mac.Length);
            }
        }

        private static void DecryptFile(string input, string output, string password)
        {
            using (var fsIn = File.OpenRead(input))
            {
                long dataLength = fsIn.Length - MacSize;
                if (dataLength < SaltSize + IvSize) throw new InvalidDataException("Fayl formatı yanlışdır.");

                var salt = new byte[SaltSize];
                var iv = new byte[IvSize];
                var storedMac = new byte[MacSize];
                fsIn.ReadExactly(salt);
                fsIn.ReadExactly(iv);
                DeriveKeys(password, salt, out byte[] aesKey, out byte[] macKey);

                byte[] mac = ComputeMac(fsIn, dataLength, macKey);
                fsIn.ReadExactly(storedMac);
                int diff = 0;
                for (int i = 0; i < MacSize; i++) diff |= mac[i] ^ storedMac[i];
                if (diff != 0) throw new CryptographicException("Şifrə yanlışdır və ya fayl korlanıb.");

                fsIn.Position = SaltSize + IvSize;
                using (var aes = Aes.Create())
                using (var dec = aes.CreateDecryptor(aesKey, iv))
                using (var fsOut = new FileStream(output, FileMode.CreateNew))
                using (var cs = new CryptoStream(fsOut, dec, CryptoStreamMode.Write))
                {
                    var buffer = new byte[81920];
                    long left = dataLength - SaltSize - IvSize;
                    while (left > 0)
                    {
                        int read = fsIn.Read(buffer, 0, (int)Math.Min(buffer.Length, left));
                        if (read == 0) throw new EndOfStreamException();
                        cs.Write(buffer, 0, read);
                        left -= read;
                    }
                }
            }
        }
    }
}
