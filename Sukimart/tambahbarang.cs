namespace Sukimart
{
    public partial class FormTambahBarang : Form
    {
        private readonly List<Barang> daftarBarang;
        private Barang? barangEdit;

        public string KodeTersimpan { get; private set; } = "";

        public FormTambahBarang(List<Barang> daftarBarang, Barang? barangEdit)
        {
            InitializeComponent();
            UIHelper.InisialisasiForm(this);
            this.daftarBarang = daftarBarang;
            this.barangEdit = barangEdit;

            Paint += (s, e) =>
            {
                using Pen pena = new Pen(UIHelper.WarnaGarisTepi);
                e.Graphics.DrawRectangle(pena, 0, 0, ClientSize.Width - 1, ClientSize.Height - 1);
            };
            btnKelolaKategori.Click += BtnKelolaKategori_Click;
            btnSimpan.Click += BtnSimpan_Click;
            btnBatal.Click += (s, e) =>
            {
                if (!string.IsNullOrEmpty(KodeTersimpan))
                {
                    DialogResult = DialogResult.OK;
                }
                Close();
            };

            if (barangEdit == null)
            {
                // Mode tambah: isi kode otomatis (BRG001, BRG002, dst.)
                txtKode.Text = GenerasiKodeBarang(daftarBarang);
                MuatKategori("", false);
                nudHargaBeli.Value = 0;
                nudHarga.Value = 0;
                nudStokMinimum.Value = 5;
            }
            else
            {
                // Mode edit: isi semua field dari data barang yang dipilih
                Text = "Edit Produk";
                lblJudul.Text = "Edit Produk";
                btnSimpan.Text = "Simpan";
                txtKode.Text = barangEdit.Kode;
                txtKode.ReadOnly = true; // Kode tidak boleh diubah saat edit
                txtNama.Text = barangEdit.Nama;
                MuatKategori(barangEdit.Kategori, true);
                nudHargaBeli.Value = Math.Min(nudHargaBeli.Maximum, Math.Max(0, barangEdit.HargaBeli));
                nudHarga.Value = Math.Min(nudHarga.Maximum, Math.Max(0, barangEdit.Harga));
                nudStokMinimum.Value = Math.Min(nudStokMinimum.Maximum, Math.Max(0, barangEdit.StokMinimum));
                lblInfo.Text = $"Stok saat ini {barangEdit.Stok}. Ubah stok melalui menu Gudang.";
            }
        }

        /// <summary>
        /// Membuat kode barang otomatis berikutnya.
        /// Format: BRG001, BRG002, ... BRG999.
        /// Mencari nomor tertinggi dari kode yang sudah ada lalu tambah 1.
        /// </summary>
        private static string GenerasiKodeBarang(List<Barang> daftarBarang)
        {
            int nomorTertinggi = 0;

            foreach (Barang b in daftarBarang)
            {
                // Cek apakah kode berbentuk BRGxxx (3 huruf + 3 angka)
                if (b.Kode.Length == 6 && b.Kode.StartsWith("BRG", StringComparison.OrdinalIgnoreCase))
                {
                    string bagianAngka = b.Kode.Substring(3);
                    if (int.TryParse(bagianAngka, out int nomor) && nomor > nomorTertinggi)
                    {
                        nomorTertinggi = nomor;
                    }
                }
            }

            // Format: BRG001, BRG002, dst.
            return "BRG" + (nomorTertinggi + 1).ToString("D3");
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.Escape)
            {
                if (!string.IsNullOrEmpty(KodeTersimpan))
                {
                    DialogResult = DialogResult.OK;
                }
                Close();
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        private void MuatKategori(string kategoriPilihan, bool tambahJikaTidakAda)
        {
            List<string> daftarKategori;
            try
            {
                daftarKategori = PenyimpananData.BacaKategori();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Gagal membaca data kategori: " + ex.Message, "Kesalahan", MessageBoxButtons.OK, MessageBoxIcon.Error);
                daftarKategori = new List<string> { "Lainnya" };
            }

            cmbKategori.Items.Clear();
            foreach (string kategori in daftarKategori)
            {
                cmbKategori.Items.Add(kategori);
            }

            if (tambahJikaTidakAda && !string.IsNullOrWhiteSpace(kategoriPilihan) && !cmbKategori.Items.Contains(kategoriPilihan))
            {
                cmbKategori.Items.Add(kategoriPilihan);
            }

            if (cmbKategori.Items.Contains(kategoriPilihan))
            {
                cmbKategori.SelectedItem = kategoriPilihan;
            }
            else if (cmbKategori.Items.Count > 0)
            {
                cmbKategori.SelectedIndex = 0;
            }
        }

        private void BtnKelolaKategori_Click(object? sender, EventArgs e)
        {
            string kategoriSekarang = cmbKategori.SelectedItem?.ToString() ?? "";
            using (FormKelolaKategori formKategori = new FormKelolaKategori(kategoriSekarang))
            {
                formKategori.ShowDialog(this);
            }

            SegarkanBarang();
            MuatKategori(kategoriSekarang, false);
            if (barangEdit != null && cmbKategori.SelectedItem?.ToString() != kategoriSekarang)
            {
                MuatKategori(barangEdit.Kategori, true);
            }
        }

        private void SegarkanBarang()
        {
            try
            {
                List<Barang> terbaru = PenyimpananData.BacaBarang();
                string? kodeEdit = barangEdit?.Kode;
                daftarBarang.Clear();
                daftarBarang.AddRange(terbaru);
                if (kodeEdit != null)
                {
                    barangEdit = daftarBarang.FirstOrDefault(b => b.Kode == kodeEdit);
                    if (barangEdit == null)
                    {
                        MessageBox.Show("Barang ini sudah tidak ada di katalog.", "Peringatan", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        Close();
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Gagal membaca ulang data barang: " + ex.Message, "Kesalahan", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnSimpan_Click(object? sender, EventArgs e)
        {
            string kode = txtKode.Text.Trim();
            string nama = txtNama.Text.Trim();
            string kategori = cmbKategori.SelectedItem?.ToString() ?? "Lainnya";
            int hargaBeli = (int)nudHargaBeli.Value;
            int hargaJual = (int)nudHarga.Value;
            int stokMinimum = (int)nudStokMinimum.Value;

            if (string.IsNullOrWhiteSpace(kode))
            {
                Peringatan("Kode barang wajib diisi.", txtKode);
                return;
            }

            if (string.IsNullOrWhiteSpace(nama))
            {
                Peringatan("Nama barang wajib diisi.", txtNama);
                return;
            }

            bool kodeDipakai = daftarBarang.Any(b => b != barangEdit && b.Kode.Equals(kode, StringComparison.OrdinalIgnoreCase));
            if (kodeDipakai)
            {
                Peringatan($"Kode barang '{kode}' sudah digunakan. Gunakan kode lain.", txtKode);
                txtKode.SelectAll();
                return;
            }

            if (string.IsNullOrWhiteSpace(nudHargaBeli.Text) || hargaBeli <= 0)
            {
                Peringatan("Harga beli wajib diisi dan harus lebih dari 0.", nudHargaBeli);
                nudHargaBeli.Select(0, nudHargaBeli.Text.Length);
                return;
            }

            if (string.IsNullOrWhiteSpace(nudHarga.Text) || hargaJual <= 0)
            {
                Peringatan("Harga jual harus lebih dari 0.", nudHarga);
                nudHarga.Select(0, nudHarga.Text.Length);
                return;
            }

            if (hargaJual < hargaBeli)
            {
                Peringatan("Harga jual tidak boleh lebih kecil dari harga beli.", nudHarga);
                nudHarga.Select(0, nudHarga.Text.Length);
                return;
            }

            if (barangEdit == null)
            {
                TambahBarang(kode, nama, kategori, hargaBeli, hargaJual, stokMinimum);
            }
            else
            {
                UbahBarang(barangEdit, kode, nama, kategori, hargaBeli, hargaJual, stokMinimum);
            }
        }

        private void TambahBarang(string kode, string nama, string kategori, int hargaBeli, int hargaJual, int stokMinimum)
        {
            Barang baru = new Barang
            {
                Kode = kode,
                Nama = nama,
                Kategori = kategori,
                HargaBeli = hargaBeli,
                Harga = hargaJual,
                Stok = 0,
                StokMinimum = stokMinimum
            };

            daftarBarang.Add(baru);
            try
            {
                PenyimpananData.SimpanBarang(daftarBarang);
                PenyimpananData.CatatAktivitas(
                    Navigasi.PenggunaAktif,
                    "Tambah Barang",
                    $"Menambahkan barang baru '{nama}' ({kode}) | Kategori: {kategori} | Harga Beli: Rp {hargaBeli:N0} | Harga Jual: Rp {hargaJual:N0} | Stok Minimum: {stokMinimum}."
                );
            }
            catch (Exception ex)
            {
                daftarBarang.Remove(baru);
                MessageBox.Show("Gagal menyimpan data barang: " + ex.Message, "Kesalahan", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            MessageBox.Show($"Barang '{nama}' berhasil ditambahkan. Isi stoknya melalui menu Gudang.", "Berhasil", MessageBoxButtons.OK, MessageBoxIcon.Information);
            KodeTersimpan = kode;

            txtKode.Text = GenerasiKodeBarang(daftarBarang);
            txtNama.Clear();
            nudHargaBeli.Value = 0;
            nudHarga.Value = 0;
            nudStokMinimum.Value = 5;
            txtNama.Focus();
        }

        private void UbahBarang(Barang barang, string kode, string nama, string kategori, int hargaBeli, int hargaJual, int stokMinimum)
        {
            string kodeLama = barang.Kode;
            string namaLama = barang.Nama;
            string kategoriLama = barang.Kategori;
            int hargaBeliLama = barang.HargaBeli;
            int hargaJualLama = barang.Harga;
            int stokMinimumLama = barang.StokMinimum;

            barang.Kode = kode;
            barang.Nama = nama;
            barang.Kategori = kategori;
            barang.HargaBeli = hargaBeli;
            barang.Harga = hargaJual;
            barang.StokMinimum = stokMinimum;

            try
            {
                PenyimpananData.SimpanBarang(daftarBarang);

                List<string> perubahan = new List<string>();
                if (namaLama != nama) perubahan.Add($"Nama: '{namaLama}' -> '{nama}'");
                if (kategoriLama != kategori) perubahan.Add($"Kategori: '{kategoriLama}' -> '{kategori}'");
                if (hargaBeliLama != hargaBeli) perubahan.Add($"Harga Beli: Rp {hargaBeliLama:N0} -> Rp {hargaBeli:N0}");
                if (hargaJualLama != hargaJual) perubahan.Add($"Harga Jual: Rp {hargaJualLama:N0} -> Rp {hargaJual:N0}");
                if (stokMinimumLama != stokMinimum) perubahan.Add($"Stok Min: {stokMinimumLama} -> {stokMinimum}");
                string detail = perubahan.Count > 0 ? string.Join(", ", perubahan) : "Data diperbarui tanpa perubahan atribut";

                PenyimpananData.CatatAktivitas(
                    Navigasi.PenggunaAktif,
                    "Ubah Barang",
                    $"Memperbarui data barang '{nama}' ({kode}): {detail}."
                );
            }
            catch (Exception ex)
            {
                barang.Kode = kodeLama;
                barang.Nama = namaLama;
                barang.Kategori = kategoriLama;
                barang.HargaBeli = hargaBeliLama;
                barang.Harga = hargaJualLama;
                barang.StokMinimum = stokMinimumLama;
                MessageBox.Show("Gagal memperbarui data barang: " + ex.Message, "Kesalahan", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            MessageBox.Show($"Data barang '{nama}' berhasil diperbarui.", "Berhasil", MessageBoxButtons.OK, MessageBoxIcon.Information);
            KodeTersimpan = kode;
            DialogResult = DialogResult.OK;
        }

        private static void Peringatan(string pesan, Control kontrol)
        {
            MessageBox.Show(pesan, "Peringatan", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            kontrol.Focus();
        }
    }
}
