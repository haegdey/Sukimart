using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using Sukimart;

namespace DummyDataGenerator
{
    internal static class Program
    {
        private const string AkunAdmin = "hegdyadmin";
        private const string AkunGudang = "haegdey";
        private const string AkunKasir = "rusdikasir";
        private const string SandiWajib = "suki67";

        private static readonly JsonSerializerOptions OpsiJson = new JsonSerializerOptions
        {
            WriteIndented = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            PropertyNameCaseInsensitive = true
        };

        private static readonly string[] FileOperasional =
        {
            "barang.json",
            "transaksi.json",
            "detail_transaksi.json",
            "barang_masuk.json",
            "barang_keluar.json",
            "riwayat_stok.json",
            "sesi_opname.json",
            "log_aktivitas.json"
        };

        private sealed class DatasetDummy
        {
            public List<Barang> Barang { get; } = new();
            public List<Transaksi> Transaksi { get; } = new();
            public List<DetailTransaksi> DetailTransaksi { get; } = new();
            public List<BarangMasuk> BarangMasuk { get; } = new();
            public List<BarangKeluar> BarangKeluar { get; } = new();
            public List<RiwayatStok> RiwayatStok { get; } = new();
            public List<SesiOpname> SesiOpname { get; } = new();
            public List<Aktivitas> Aktivitas { get; } = new();
        }

        private static int Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;
            Console.WriteLine("=== SukiMart Dummy Data Generator (Mode: REPLACE, 30 Hari) ===");

            string dataDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Sukimart", "Data");

            if (!Directory.Exists(dataDir))
            {
                Console.Error.WriteLine($"GAGAL: Folder data operasional tidak ditemukan: {dataDir}");
                return 1;
            }

            try
            {
                // 1. Verifikasi 3 akun wajib (tanpa mengubah pengguna.json)
                VerifikasiAkun(dataDir);

                // 2. Baca kategori yang tersedia (tanpa mengubah kategori.json)
                List<string> kategoriTersedia = BacaKategori(dataDir);
                Console.WriteLine($"Kategori tersedia ({kategoriTersedia.Count}): {string.Join(", ", kategoriTersedia)}");

                // 3. Bangun dataset sementara di memori
                DateTime hariAkhir = DateTime.Today;
                DateTime hariAwal = hariAkhir.AddDays(-29); // 30 hari kalender termasuk hari ini
                DatasetDummy dataset = BangunDataset(hariAwal, hariAkhir, kategoriTersedia);

                // 4. Validasi seluruh relasi, stok kronologis, laba, dan aturan akun sebelum menulis
                ValidasiDataset(dataset, hariAwal, hariAkhir, kategoriTersedia);
                Console.WriteLine("Validasi konsistensi (14 poin): SEMUA LOLOS.");

                // 5. Backup data saat ini lalu tulis dataset baru (REPLACE)
                string backupDir = BackupOperasional(dataDir);
                Console.WriteLine($"Backup data sebelum replace disimpan di: {backupDir}");

                TulisDataset(dataDir, dataset);
                Console.WriteLine($"Data dummy berhasil ditulis ke: {dataDir}");

                CetakRingkasan(dataset, hariAwal, hariAkhir);
                return 0;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"ERROR: {ex.Message}");
                return 1;
            }
        }

        private static void VerifikasiAkun(string dataDir)
        {
            string penggunaPath = Path.Combine(dataDir, "pengguna.json");
            if (!File.Exists(penggunaPath))
                throw new InvalidOperationException("File pengguna.json tidak ditemukan.");

            var penggunaList = JsonSerializer.Deserialize<List<Pengguna>>(File.ReadAllText(penggunaPath), OpsiJson)
                ?? throw new InvalidOperationException("Gagal membaca pengguna.json.");

            var wajib = new (string Username, string Peran)[]
            {
                (AkunAdmin, "admin"),
                (AkunGudang, "gudang"),
                (AkunKasir, "kasir")
            };

            foreach (var (username, peran) in wajib)
            {
                var u = penggunaList.FirstOrDefault(x => string.Equals(x.NamaPengguna, username, StringComparison.Ordinal));
                if (u == null)
                    throw new InvalidOperationException($"Akun wajib '{username}' tidak ditemukan di pengguna.json.");
                if (!u.Aktif)
                    throw new InvalidOperationException($"Akun wajib '{username}' berstatus nonaktif.");
                if (!string.Equals(u.Peran, peran, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException($"Peran akun '{username}' adalah '{u.Peran}', seharusnya '{peran}'.");
                if (!KeamananSandi.Cocok(u, SandiWajib))
                    throw new InvalidOperationException($"Verifikasi sandi untuk akun '{username}' gagal.");

                Console.WriteLine($"[OK] Akun terverifikasi: {u.NamaPengguna} ({u.Peran})");
            }
        }

        private static List<string> BacaKategori(string dataDir)
        {
            string katPath = Path.Combine(dataDir, "kategori.json");
            if (!File.Exists(katPath))
                throw new InvalidOperationException("File kategori.json tidak ditemukan.");

            var kategori = JsonSerializer.Deserialize<List<string>>(File.ReadAllText(katPath), OpsiJson)
                ?? throw new InvalidOperationException("Gagal membaca kategori.json.");

            if (kategori.Count == 0)
                throw new InvalidOperationException("kategori.json kosong.");

            return kategori;
        }

        private static DatasetDummy BangunDataset(DateTime hariAwal, DateTime hariAkhir, List<string> kategoriTersedia)
        {
            var rng = new Random(20261201);
            var ds = new DatasetDummy();

            // 25 Produk retail realistis dengan variasi harga, margin, dan stok minimum
            var definisiProduk = new (string Kode, string Nama, string Kategori, int HargaBeli, int HargaJual, int StokAwal, int StokMin)[]
            {
                ("BRG001", "Indomie Goreng Original", "Makanan", 2600, 3500, 48, 12),
                ("BRG002", "Indomie Soto Mie", "Makanan", 2500, 3500, 40, 10),
                ("BRG003", "Beras Ramos 5kg", "Makanan", 62000, 72500, 14, 5),
                ("BRG004", "Minyak Goreng Bimoli 1L", "Makanan", 16500, 19500, 22, 8),
                ("BRG005", "Gula Pasir Gulaku 1kg", "Makanan", 14500, 17500, 20, 6),
                ("BRG006", "Roti Tawar Sari Roti", "Makanan", 12500, 16000, 14, 5),
                ("BRG007", "Biskuit Roma Kelapa", "Makanan", 8500, 11500, 24, 6),
                ("BRG008", "Aqua Air Mineral 600ml", "Minuman", 2400, 3500, 60, 15),
                ("BRG009", "Teh Pucuk Harum 350ml", "Minuman", 3000, 4000, 45, 12),
                ("BRG010", "Kopi Kapal Api Special 165g", "Minuman", 13000, 16500, 20, 6),
                ("BRG011", "Susu UHT Ultra Milk 1L", "Minuman", 16000, 19500, 18, 6),
                ("BRG012", "Pocari Sweat 500ml", "Minuman", 5800, 7500, 28, 8),
                ("BRG013", "Sabun Mandi Lifebuoy Cair 450ml", "Kebersihan", 19500, 24500, 16, 5),
                ("BRG014", "Shampo Sunsilk Hitam 170ml", "Kebersihan", 17000, 22000, 15, 5),
                ("BRG015", "Pasta Gigi Pepsodent 190g", "Kebersihan", 11500, 15000, 20, 6),
                ("BRG016", "Detergen Rinso Anti Noda 770g", "Kebersihan", 21000, 26500, 16, 5),
                ("BRG017", "Sabun Cuci Piring Sunlight 650ml", "Kebersihan", 12000, 15500, 22, 6),
                ("BRG018", "Facial Wash Garnier Men 100ml", "Kecantikan", 24000, 31000, 12, 4),
                ("BRG019", "Handbody Vaseline Healthy 200ml", "Kecantikan", 22000, 28500, 12, 4),
                ("BRG020", "Deodorant Rexona Roll On 45ml", "Kecantikan", 14500, 19000, 15, 5),
                ("BRG021", "Tisu Wajah Paseo 250 Sheets", "Perlengkapan", 10500, 14000, 25, 8),
                ("BRG022", "Baterai Alkaline AA Isi 2", "Perlengkapan", 11000, 15000, 18, 5),
                ("BRG023", "Kantong Sampah Hitam Pack 20", "Perlengkapan", 9500, 13000, 20, 6),
                ("BRG024", "Korek Api Gas Tokai", "Lainnya", 2200, 3500, 30, 8),
                ("BRG025", "Payung Lipat Polos", "Lainnya", 28000, 38000, 10, 4)
            };

            foreach (var p in definisiProduk)
            {
                if (!kategoriTersedia.Contains(p.Kategori, StringComparer.OrdinalIgnoreCase))
                    throw new InvalidOperationException($"Kategori '{p.Kategori}' tidak ada di kategori.json.");

                var brg = new Barang
                {
                    Kode = p.Kode,
                    Nama = p.Nama,
                    Kategori = p.Kategori,
                    HargaBeli = p.HargaBeli,
                    Harga = p.HargaJual,
                    Stok = p.StokAwal,
                    StokMinimum = p.StokMin,
                    Aktif = true
                };
                ds.Barang.Add(brg);

                // Catat Stok Awal pada hari ke-0 (hariAwal pukul 07:30)
                ds.RiwayatStok.Add(new RiwayatStok
                {
                    Tanggal = hariAwal.AddHours(7).AddMinutes(30),
                    KodeBarang = brg.Kode,
                    NamaBarang = brg.Nama,
                    Jenis = "Stok Awal",
                    Jumlah = p.StokAwal,
                    StokSebelum = 0,
                    StokSesudah = p.StokAwal,
                    Pemasok = "",
                    Keterangan = "Stok awal periode 30 hari",
                    Pengguna = AkunGudang
                });
            }

            // Log aktivitas awal admin menyiapkan katalog
            ds.Aktivitas.Add(new Aktivitas
            {
                Tanggal = hariAwal.AddHours(7).AddMinutes(10),
                NamaPengguna = AkunAdmin,
                JenisAktivitas = "Login",
                Aksi = "LOGIN: hegdyadmin (admin) masuk ke sistem."
            });
            ds.Aktivitas.Add(new Aktivitas
            {
                Tanggal = hariAwal.AddHours(7).AddMinutes(20),
                NamaPengguna = AkunAdmin,
                JenisAktivitas = "Tambah Barang",
                Aksi = "Menambahkan 25 produk katalog awal SukiMart."
            });

            // Pola jumlah transaksi harian selama 30 hari: total = 150 transaksi, bervariasi alami (naik-turun)
            int[] targetTrxHarian =
            {
                4, 5, 3, 6, 8, 7, 4,
                3, 5, 6, 4, 9, 8, 5,
                2, 4, 5, 7, 6, 4, 3,
                5, 8, 6, 4, 5, 7, 5,
                3, 4
            };
            // Jumlah targetTrxHarian = 155 transaksi -> sesuaikan beberapa hari menjadi tepat 150
            // Sum check: 4+5+3+6+8+7+4 (37) + 3+5+6+4+9+8+5 (40) + 2+4+5+7+6+4+3 (31) + 5+8+6+4+5+7+5 (40) + 3+4 (7) = 155
            targetTrxHarian[4] = 7;   // -1
            targetTrxHarian[11] = 8;  // -1
            targetTrxHarian[17] = 6;  // -1
            targetTrxHarian[22] = 7;  // -1
            targetTrxHarian[26] = 6;  // -1 => Total = 150 transaksi tepat!

            string[] daftarPemasok =
            {
                "PT Indofood Sukses Makmur",
                "PT Tirta Fresindo Jaya",
                "PT Unilever Indonesia",
                "PT Wings Surya",
                "CV Sumber Makmur",
                "PT Mayora Indah Tbk"
            };

            var alasanKeluarList = new (string Alasan, string Keterangan)[]
            {
                ("RUSAK", "Kemasan penyok saat penataan rak"),
                ("KEDALUWARSA", "Melewati batas tanggal kedaluwarsa"),
                ("DIKEMBALIKAN", "Retur ke pemasok karena cacat segel"),
                ("LAINNYA", "Kebutuhan operasional kebersihan toko")
            };

            // Hari untuk Barang Masuk (30 catatan tersebar di 30 hari)
            var hariMasuk = new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20, 21, 22, 23, 24, 25, 26, 27, 28, 29, 29 };
            // Hari untuk Barang Keluar (8 catatan)
            var hariKeluar = new[] { 3, 7, 11, 14, 18, 21, 25, 28 };
            // Hari untuk Sesi Opname (3 sesi: hari ke-8, ke-18, ke-27)
            var hariOpname = new HashSet<int> { 8, 18, 27 };

            int nomorMasuk = 1;
            int nomorKeluar = 1;
            int nomorOpname = 1;
            int trxCounterDetik = 1;

            // Produk terlaris (bobot lebih tinggi) agar grafik dan Top 5 terlihat realistis
            string[] produkPopuler = { "BRG001", "BRG008", "BRG009", "BRG002", "BRG004", "BRG012", "BRG021" };

            for (int dayOffset = 0; dayOffset < 30; dayOffset++)
            {
                DateTime tanggalHari = hariAwal.AddDays(dayOffset);
                bool adalahHariIni = tanggalHari.Date == hariAkhir.Date;
                DateTime batasMaksHariIni = adalahHariIni ? DateTime.Now.AddMinutes(-5) : tanggalHari.AddHours(21);
                if (batasMaksHariIni < tanggalHari.AddHours(8))
                    batasMaksHariIni = tanggalHari.AddHours(8).AddMinutes(30);

                // 1. Barang Masuk pada hari ini (pagi 08:00-08:20, sebelum transaksi)
                int jumlahMasukHariIni = hariMasuk.Count(h => h == dayOffset);
                DateTime waktuTerakhirHariIni = tanggalHari.AddHours(8);
                for (int m = 0; m < jumlahMasukHariIni; m++)
                {
                    // Pilih barang dengan stok terendah agar stok tetap terjaga
                    var kandidat = ds.Barang
                        .OrderBy(b => b.Stok)
                        .ThenBy(_ => rng.Next())
                        .Take(5)
                        .ToList();
                    var brg = kandidat[rng.Next(kandidat.Count)];
                    int qtyMasuk = rng.Next(12, 26);
                    string pemasok = daftarPemasok[rng.Next(daftarPemasok.Length)];
                    DateTime waktuMasuk = HitungWaktuAman(tanggalHari, 8, 5 + m * 10, batasMaksHariIni);
                    if (waktuMasuk <= waktuTerakhirHariIni) waktuMasuk = waktuTerakhirHariIni.AddMinutes(1);
                    waktuTerakhirHariIni = waktuMasuk;

                    string idMasuk = $"MSK{nomorMasuk:D3}";
                    nomorMasuk++;

                    int stokSebelum = brg.Stok;
                    brg.Stok += qtyMasuk;
                    int stokSesudah = brg.Stok;

                    ds.BarangMasuk.Add(new BarangMasuk
                    {
                        Id = idMasuk,
                        Tanggal = waktuMasuk,
                        KodeBarang = brg.Kode,
                        NamaBarang = brg.Nama,
                        Jumlah = qtyMasuk,
                        Pemasok = pemasok,
                        Petugas = AkunGudang,
                        Keterangan = $"Restock rutin dari {pemasok}"
                    });

                    ds.RiwayatStok.Add(new RiwayatStok
                    {
                        Tanggal = waktuMasuk,
                        KodeBarang = brg.Kode,
                        NamaBarang = brg.Nama,
                        Jenis = "MASUK",
                        Jumlah = qtyMasuk,
                        StokSebelum = stokSebelum,
                        StokSesudah = stokSesudah,
                        Pemasok = pemasok,
                        Keterangan = $"Restock rutin dari {pemasok}",
                        Pengguna = AkunGudang
                    });

                    // Catat sebagian besar stok masuk ke log aktivitas (agar total log tetap 50-80)
                    if (nomorMasuk % 2 == 0)
                    {
                        ds.Aktivitas.Add(new Aktivitas
                        {
                            Tanggal = waktuMasuk,
                            NamaPengguna = AkunGudang,
                            JenisAktivitas = "Stok Masuk",
                            Aksi = $"MASUK {idMasuk}: '{brg.Nama}' ({brg.Kode}) masuk sejumlah +{qtyMasuk} dari '{pemasok}'. Stok: {stokSebelum} -> {stokSesudah}."
                        });
                    }
                }

                // 2. Transaksi Penjualan pada hari ini (setelah barang masuk, sebelum barang keluar & opname)
                int jumlahTrx = targetTrxHarian[dayOffset];
                DateTime batasTrx = adalahHariIni ? batasMaksHariIni.AddMinutes(-20) : tanggalHari.AddHours(19).AddMinutes(30);
                if (batasTrx <= waktuTerakhirHariIni) batasTrx = waktuTerakhirHariIni.AddMinutes(30);
                for (int t = 0; t < jumlahTrx; t++)
                {
                    DateTime waktuTrx = HitungWaktuTransaksi(tanggalHari, t, jumlahTrx, batasTrx, ref trxCounterDetik);
                    if (waktuTrx <= waktuTerakhirHariIni) waktuTrx = waktuTerakhirHariIni.AddSeconds(15);
                    waktuTerakhirHariIni = waktuTrx;
                    string idTrx = $"TRX-{waktuTrx:yyyyMMdd-HHmmssfff}";

                    // Pastikan ID transaksi unik
                    while (ds.Transaksi.Any(x => x.Id == idTrx))
                    {
                        waktuTrx = waktuTrx.AddMilliseconds(17);
                        idTrx = $"TRX-{waktuTrx:yyyyMMdd-HHmmssfff}";
                    }

                    // Pilih 1..4 item berbeda yang stoknya >= 1
                    int jumlahJenis = rng.Next(1, 5);
                    var barangTersedia = ds.Barang.Where(b => b.Stok > 0).ToList();
                    if (barangTersedia.Count == 0) break;

                    var itemTerpilih = new List<Barang>();
                    for (int k = 0; k < jumlahJenis && barangTersedia.Count > 0; k++)
                    {
                        Barang pilih;
                        if (rng.NextDouble() < 0.55)
                        {
                            var populerTersedia = barangTersedia.Where(b => produkPopuler.Contains(b.Kode)).ToList();
                            pilih = populerTersedia.Count > 0
                                ? populerTersedia[rng.Next(populerTersedia.Count)]
                                : barangTersedia[rng.Next(barangTersedia.Count)];
                        }
                        else
                        {
                            pilih = barangTersedia[rng.Next(barangTersedia.Count)];
                        }
                        itemTerpilih.Add(pilih);
                        barangTersedia.Remove(pilih);
                    }

                    var rincianTrx = new List<DetailTransaksi>();
                    int totalTrx = 0;

                    foreach (var brg in itemTerpilih)
                    {
                        int maksQty = Math.Min(4, brg.Stok);
                        int qty = rng.Next(1, maksQty + 1);
                        int subtotal = brg.Harga * qty;
                        totalTrx += subtotal;

                        int stokSebelum = brg.Stok;
                        brg.Stok -= qty;
                        int stokSesudah = brg.Stok;

                        rincianTrx.Add(new DetailTransaksi
                        {
                            Tanggal = waktuTrx,
                            IdTransaksi = idTrx,
                            KodeBarang = brg.Kode,
                            NamaBarang = brg.Nama,
                            HargaBeli = brg.HargaBeli,
                            Harga = brg.Harga,
                            Jumlah = qty,
                            Subtotal = subtotal
                        });

                        ds.RiwayatStok.Add(new RiwayatStok
                        {
                            Tanggal = waktuTrx,
                            KodeBarang = brg.Kode,
                            NamaBarang = brg.Nama,
                            Jenis = "TERJUAL",
                            Jumlah = qty,
                            StokSebelum = stokSebelum,
                            StokSesudah = stokSesudah,
                            Pemasok = "",
                            Keterangan = $"Penjualan {idTrx}",
                            Pengguna = AkunKasir
                        });
                    }

                    int bayar = HitungPembayaranRealistis(totalTrx, rng);
                    int kembalian = bayar - totalTrx;

                    var trx = new Transaksi
                    {
                        Id = idTrx,
                        Tanggal = waktuTrx,
                        Kasir = AkunKasir,
                        Total = totalTrx,
                        Bayar = bayar,
                        Kembalian = kembalian
                    };
                    ds.Transaksi.Add(trx);
                    ds.DetailTransaksi.AddRange(rincianTrx);

                    // Log aktivitas transaksi kasir (sampling ~20 log agar total log di rentang 50-80)
                    if (ds.Transaksi.Count % 8 == 1)
                    {
                        ds.Aktivitas.Add(new Aktivitas
                        {
                            Tanggal = waktuTrx,
                            NamaPengguna = AkunKasir,
                            JenisAktivitas = "Transaksi",
                            Aksi = $"Transaksi kasir {idTrx} selesai: Total Rp {trx.Total:N0}, Bayar Rp {trx.Bayar:N0}, Kembalian Rp {trx.Kembalian:N0} ({rincianTrx.Count} jenis barang)."
                        });
                    }
                }

                // 3. Barang Keluar pada hari terjadwal
                if (hariKeluar.Contains(dayOffset))
                {
                    var kandidatKeluar = ds.Barang.Where(b => b.Stok >= 4).OrderByDescending(b => b.Stok).Take(10).ToList();
                    if (kandidatKeluar.Count > 0)
                    {
                        var brg = kandidatKeluar[rng.Next(kandidatKeluar.Count)];
                        int qtyKeluar = rng.Next(1, Math.Min(4, brg.Stok));
                        var (alasan, ket) = alasanKeluarList[nomorKeluar % alasanKeluarList.Length];
                        DateTime waktuKeluar = waktuTerakhirHariIni.AddMinutes(5);
                        if (waktuKeluar > batasMaksHariIni) waktuKeluar = batasMaksHariIni;
                        if (waktuKeluar <= waktuTerakhirHariIni) waktuKeluar = waktuTerakhirHariIni.AddSeconds(10);
                        waktuTerakhirHariIni = waktuKeluar;
                        string idKeluar = $"KLR{nomorKeluar:D3}";
                        nomorKeluar++;

                        int stokSebelum = brg.Stok;
                        brg.Stok -= qtyKeluar;
                        int stokSesudah = brg.Stok;

                        ds.BarangKeluar.Add(new BarangKeluar
                        {
                            Id = idKeluar,
                            Tanggal = waktuKeluar,
                            KodeBarang = brg.Kode,
                            NamaBarang = brg.Nama,
                            Jumlah = qtyKeluar,
                            Alasan = alasan,
                            Keterangan = ket,
                            Petugas = AkunGudang
                        });

                        ds.RiwayatStok.Add(new RiwayatStok
                        {
                            Tanggal = waktuKeluar,
                            KodeBarang = brg.Kode,
                            NamaBarang = brg.Nama,
                            Jenis = "KELUAR",
                            Jumlah = qtyKeluar,
                            StokSebelum = stokSebelum,
                            StokSesudah = stokSesudah,
                            Pemasok = "",
                            Keterangan = $"{alasan} \u2022 {ket}",
                            Pengguna = AkunGudang
                        });

                        ds.Aktivitas.Add(new Aktivitas
                        {
                            Tanggal = waktuKeluar,
                            NamaPengguna = AkunGudang,
                            JenisAktivitas = "Stok Keluar",
                            Aksi = $"KELUAR {idKeluar}: '{brg.Nama}' ({brg.Kode}) keluar sejumlah -{qtyKeluar}. Alasan: '{alasan}'. Stok: {stokSebelum} -> {stokSesudah}."
                        });
                    }
                }

                // 4. Sesi Opname (3 sesi sepanjang 30 hari, setelah transaksi & barang keluar)
                if (hariOpname.Contains(dayOffset))
                {
                    DateTime waktuBuat = waktuTerakhirHariIni.AddMinutes(5);
                    DateTime waktuAjukan = waktuBuat.AddMinutes(15);
                    DateTime waktuSetuju = waktuAjukan.AddMinutes(15);
                    waktuTerakhirHariIni = waktuSetuju;
                    string idOpn = $"OPN-{tanggalHari:yyyyMMdd}-{nomorOpname:D3}";
                    nomorOpname++;

                    var sesi = new SesiOpname
                    {
                        Id = idOpn,
                        TanggalDibuat = waktuBuat,
                        DibuatOleh = AkunGudang,
                        Status = "Disetujui",
                        TanggalDiajukan = waktuAjukan,
                        TanggalDisetujui = waktuSetuju,
                        DisetujuiOleh = AkunAdmin
                    };

                    // Pilih 3 produk untuk memiliki selisih kecil yang realistis
                    var indeksSelisih = new HashSet<int> { (dayOffset + 1) % 25, (dayOffset + 7) % 25, (dayOffset + 14) % 25 };
                    int jumlahPenyesuaian = 0;

                    for (int idx = 0; idx < ds.Barang.Count; idx++)
                    {
                        var brg = ds.Barang[idx];
                        int stokSistem = brg.Stok;
                        int delta = 0;
                        string ketItem = "Sesuai dengan hitungan fisik";

                        if (indeksSelisih.Contains(idx) && stokSistem >= 3)
                        {
                            delta = (idx % 2 == 0) ? -1 : 1;
                            ketItem = delta < 0 ? "Selisih kurang saat hitung fisik rak" : "Ditemukan stok tambahan di gudang belakang";
                        }

                        int stokFisik = stokSistem + delta;
                        sesi.Items.Add(new ItemOpname
                        {
                            KodeBarang = brg.Kode,
                            NamaBarang = brg.Nama,
                            StokSistem = stokSistem,
                            StokFisik = stokFisik,
                            SudahDihitung = true,
                            Selisih = delta,
                            Keterangan = ketItem
                        });

                        if (delta != 0)
                        {
                            brg.Stok = stokFisik;
                            jumlahPenyesuaian++;

                            ds.RiwayatStok.Add(new RiwayatStok
                            {
                                Tanggal = waktuSetuju,
                                KodeBarang = brg.Kode,
                                NamaBarang = brg.Nama,
                                Jenis = "Penyesuaian Opname",
                                Jumlah = Math.Abs(delta),
                                StokSebelum = stokSistem,
                                StokSesudah = stokFisik,
                                Pemasok = "",
                                Keterangan = $"Penyesuaian stok berdasarkan Opname {sesi.Id}",
                                Pengguna = AkunAdmin
                            });
                        }
                    }

                    sesi.RiwayatStatus.Add(new RiwayatStatusOpname
                    {
                        Waktu = waktuBuat,
                        Status = "Draft",
                        Oleh = AkunGudang,
                        Catatan = $"Sesi opname dibuat dengan {sesi.Items.Count} produk aktif."
                    });
                    sesi.RiwayatStatus.Add(new RiwayatStatusOpname
                    {
                        Waktu = waktuAjukan,
                        Status = "Menunggu Persetujuan",
                        Oleh = AkunGudang,
                        Catatan = "Hasil perhitungan fisik diajukan untuk persetujuan Admin."
                    });
                    sesi.RiwayatStatus.Add(new RiwayatStatusOpname
                    {
                        Waktu = waktuSetuju,
                        Status = "Disetujui",
                        Oleh = AkunAdmin,
                        Catatan = $"Sesi opname disetujui. {jumlahPenyesuaian} produk mengalami penyesuaian stok."
                    });

                    ds.SesiOpname.Add(sesi);

                    ds.Aktivitas.Add(new Aktivitas
                    {
                        Tanggal = waktuBuat,
                        NamaPengguna = AkunGudang,
                        JenisAktivitas = "Stok Opname",
                        Aksi = $"Membuat sesi opname {sesi.Id} dengan {sesi.Items.Count} produk aktif."
                    });
                    ds.Aktivitas.Add(new Aktivitas
                    {
                        Tanggal = waktuSetuju,
                        NamaPengguna = AkunAdmin,
                        JenisAktivitas = "Stok Opname",
                        Aksi = $"Menyetujui sesi opname {sesi.Id} ({sesi.Items.Count} produk diperiksa, {jumlahPenyesuaian} produk disesuaikan)."
                    });
                }

                // 5. Log Login/Logout berkala untuk ketiga akun agar total log 50-80 catatan
                if (dayOffset % 6 == 0)
                {
                    ds.Aktivitas.Add(new Aktivitas
                    {
                        Tanggal = HitungWaktuAman(tanggalHari, 7, 50, batasMaksHariIni),
                        NamaPengguna = AkunKasir,
                        JenisAktivitas = "Login",
                        Aksi = "LOGIN: rusdikasir (kasir) masuk ke sistem."
                    });
                    ds.Aktivitas.Add(new Aktivitas
                    {
                        Tanggal = HitungWaktuAman(tanggalHari, 8, 5, batasMaksHariIni),
                        NamaPengguna = AkunGudang,
                        JenisAktivitas = "Login",
                        Aksi = "LOGIN: haegdey (gudang) masuk ke sistem."
                    });
                    if (!adalahHariIni)
                    {
                        ds.Aktivitas.Add(new Aktivitas
                        {
                            Tanggal = HitungWaktuAman(tanggalHari, 21, 5, batasMaksHariIni),
                            NamaPengguna = AkunKasir,
                            JenisAktivitas = "Logout",
                            Aksi = "LOGOUT: rusdikasir (kasir) keluar dari sistem."
                        });
                    }
                }

                if (dayOffset == 12)
                {
                    var brgUbah = ds.Barang[0];
                    ds.Aktivitas.Add(new Aktivitas
                    {
                        Tanggal = HitungWaktuAman(tanggalHari, 11, 20, batasMaksHariIni),
                        NamaPengguna = AkunAdmin,
                        JenisAktivitas = "Ubah Barang",
                        Aksi = $"Memperbarui informasi produk '{brgUbah.Nama}' ({brgUbah.Kode})."
                    });
                }
            }

            // Pastikan variasi status stok akhir: ada beberapa produk dengan status Stok Minimum untuk Laporan Inventaris
            // Tanpa memanipulasi stok secara langsung, kita cukup memeriksa atau menyisakan stok alami.
            // Urutkan log aktivitas & riwayat secara kronologis
            ds.Aktivitas.Sort((a, b) => a.Tanggal.CompareTo(b.Tanggal));
            ds.RiwayatStok.Sort((a, b) => a.Tanggal.CompareTo(b.Tanggal));

            return ds;
        }

        private static DateTime HitungWaktuAman(DateTime tanggalHari, int jam, int menit, DateTime batasMaks)
        {
            DateTime kandidat = tanggalHari.AddHours(jam).AddMinutes(menit);
            return kandidat > batasMaks ? batasMaks : kandidat;
        }

        private static DateTime HitungWaktuTransaksi(DateTime tanggalHari, int index, int totalHariIni, DateTime batasMaks, ref int counterDetik)
        {
            // Sebarkan jam transaksi antara 08:30 hingga 20:30 (atau batasMaks pada hari ini)
            DateTime mulai = tanggalHari.AddHours(8).AddMinutes(30);
            DateTime selesai = batasMaks < mulai.AddMinutes(30) ? mulai.AddMinutes(30) : batasMaks;
            double totalMenit = Math.Max(10, (selesai - mulai).TotalMinutes);
            double offsetMenit = totalMenit * (index + 0.5) / Math.Max(1, totalHariIni);
            counterDetik = (counterDetik + 13) % 59;
            DateTime hasil = mulai.AddMinutes(offsetMenit).AddSeconds(counterDetik);
            return hasil > batasMaks ? batasMaks : hasil;
        }

        private static int HitungPembayaranRealistis(int total, Random rng)
        {
            if (rng.NextDouble() < 0.35) return total; // Uang pas
            int[] pecahan = { 5000, 10000, 20000, 50000, 100000 };
            foreach (int p in pecahan)
            {
                if (p >= total) return p;
            }
            return ((total + 9999) / 10000) * 10000;
        }

        private static void ValidasiDataset(DatasetDummy ds, DateTime hariAwal, DateTime hariAkhir, List<string> kategoriTersedia)
        {
            var akunSah = new HashSet<string>(StringComparer.Ordinal) { AkunAdmin, AkunGudang, AkunKasir };

            // 1. Semua ID unik
            if (ds.Barang.Select(b => b.Kode).Distinct(StringComparer.OrdinalIgnoreCase).Count() != ds.Barang.Count)
                throw new InvalidOperationException("Validasi gagal: Kode barang duplikat.");
            if (ds.Transaksi.Select(t => t.Id).Distinct(StringComparer.OrdinalIgnoreCase).Count() != ds.Transaksi.Count)
                throw new InvalidOperationException("Validasi gagal: ID transaksi duplikat.");
            if (ds.BarangMasuk.Select(m => m.Id).Distinct(StringComparer.OrdinalIgnoreCase).Count() != ds.BarangMasuk.Count)
                throw new InvalidOperationException("Validasi gagal: ID barang masuk duplikat.");
            if (ds.BarangKeluar.Select(k => k.Id).Distinct(StringComparer.OrdinalIgnoreCase).Count() != ds.BarangKeluar.Count)
                throw new InvalidOperationException("Validasi gagal: ID barang keluar duplikat.");
            if (ds.SesiOpname.Select(s => s.Id).Distinct(StringComparer.OrdinalIgnoreCase).Count() != ds.SesiOpname.Count)
                throw new InvalidOperationException("Validasi gagal: ID sesi opname duplikat.");

            var mapBarang = ds.Barang.ToDictionary(b => b.Kode, StringComparer.OrdinalIgnoreCase);
            var mapTrx = ds.Transaksi.ToDictionary(t => t.Id, StringComparer.OrdinalIgnoreCase);

            // 2 & 3 & 10 & 11. Detail transaksi, induk, produk, laba, total, kembalian
            foreach (var d in ds.DetailTransaksi)
            {
                if (!mapTrx.ContainsKey(d.IdTransaksi))
                    throw new InvalidOperationException($"Validasi gagal: Detail transaksi mengacu ke ID tidak dikenal {d.IdTransaksi}.");
                if (!mapBarang.ContainsKey(d.KodeBarang))
                    throw new InvalidOperationException($"Validasi gagal: Detail transaksi mengacu ke barang tidak dikenal {d.KodeBarang}.");
                if (d.HargaBeli <= 0 || d.Harga <= d.HargaBeli)
                    throw new InvalidOperationException($"Validasi gagal: Harga beli/jual tidak valid pada {d.KodeBarang}.");
                if (d.Subtotal != d.Harga * d.Jumlah)
                    throw new InvalidOperationException($"Validasi gagal: Subtotal tidak cocok pada {d.IdTransaksi}.");
            }

            foreach (var t in ds.Transaksi)
            {
                int sumDetail = ds.DetailTransaksi.Where(d => d.IdTransaksi == t.Id).Sum(d => d.Subtotal);
                if (t.Total != sumDetail)
                    throw new InvalidOperationException($"Validasi gagal: Total transaksi {t.Id} ({t.Total}) != jumlah detail ({sumDetail}).");
                if (t.Bayar < t.Total || t.Kembalian != t.Bayar - t.Total)
                    throw new InvalidOperationException($"Validasi gagal: Pembayaran/kembalian tidak valid pada {t.Id}.");
                if (!akunSah.Contains(t.Kasir))
                    throw new InvalidOperationException($"Validasi gagal: Akun kasir tidak sah '{t.Kasir}'.");
            }

            // 4, 5, 6, 7, 8, 9. Rantai kronologis RiwayatStok dan kecocokan stok akhir
            foreach (var b in ds.Barang)
            {
                if (!kategoriTersedia.Contains(b.Kategori, StringComparer.OrdinalIgnoreCase))
                    throw new InvalidOperationException($"Validasi gagal: Kategori '{b.Kategori}' tidak ada.");

                var riwayatBrg = ds.RiwayatStok
                    .Where(r => r.KodeBarang.Equals(b.Kode, StringComparison.OrdinalIgnoreCase))
                    .OrderBy(r => r.Tanggal)
                    .ToList();

                if (riwayatBrg.Count == 0 || riwayatBrg[0].StokSebelum != 0)
                    throw new InvalidOperationException($"Validasi gagal: Riwayat stok awal tidak valid untuk {b.Kode}.");

                int stokBerjalan = 0;
                foreach (var r in riwayatBrg)
                {
                    if (r.StokSebelum != stokBerjalan)
                        throw new InvalidOperationException($"Validasi gagal: Rantai StokSebelum terputus pada {b.Kode} ({r.Jenis} {r.Tanggal}).");

                    if (r.Jenis == "Stok Awal" || r.Jenis == "MASUK")
                    {
                        if (r.StokSesudah != r.StokSebelum + r.Jumlah)
                            throw new InvalidOperationException($"Validasi gagal: Penambahan stok salah pada {b.Kode}.");
                    }
                    else if (r.Jenis == "KELUAR" || r.Jenis == "TERJUAL")
                    {
                        if (r.StokSesudah != r.StokSebelum - r.Jumlah || r.StokSesudah < 0)
                            throw new InvalidOperationException($"Validasi gagal: Pengurangan stok salah pada {b.Kode}.");
                    }
                    else if (r.Jenis == "Penyesuaian Opname")
                    {
                        if (Math.Abs(r.StokSesudah - r.StokSebelum) != r.Jumlah)
                            throw new InvalidOperationException($"Validasi gagal: Selisih opname salah pada {b.Kode}.");
                    }
                    else
                    {
                        throw new InvalidOperationException($"Validasi gagal: Jenis riwayat stok tidak dikenal '{r.Jenis}'.");
                    }

                    if (!akunSah.Contains(r.Pengguna))
                        throw new InvalidOperationException($"Validasi gagal: Pengguna riwayat stok tidak sah '{r.Pengguna}'.");

                    stokBerjalan = r.StokSesudah;
                }

                if (stokBerjalan != b.Stok)
                    throw new InvalidOperationException($"Validasi gagal: Stok akhir {b.Kode} ({b.Stok}) != hasil riwayat ({stokBerjalan}).");
            }

            // 12 & 13. Cek akun dan rentang tanggal 30 hari
            DateTime batasAkhir = DateTime.Now.AddMinutes(1);
            foreach (var m in ds.BarangMasuk)
            {
                if (!akunSah.Contains(m.Petugas) || m.Tanggal < hariAwal || m.Tanggal > batasAkhir)
                    throw new InvalidOperationException($"Validasi gagal pada BarangMasuk {m.Id}.");
            }
            foreach (var k in ds.BarangKeluar)
            {
                if (!akunSah.Contains(k.Petugas) || k.Tanggal < hariAwal || k.Tanggal > batasAkhir)
                    throw new InvalidOperationException($"Validasi gagal pada BarangKeluar {k.Id}.");
            }
            foreach (var a in ds.Aktivitas)
            {
                if (!akunSah.Contains(a.NamaPengguna) || a.Tanggal < hariAwal || a.Tanggal > batasAkhir)
                    throw new InvalidOperationException($"Validasi gagal pada Aktivitas {a.Aksi}.");
            }

            // 14. Round-trip JSON valid
            _ = JsonSerializer.Deserialize<List<Barang>>(JsonSerializer.Serialize(ds.Barang, OpsiJson), OpsiJson);
            _ = JsonSerializer.Deserialize<List<Transaksi>>(JsonSerializer.Serialize(ds.Transaksi, OpsiJson), OpsiJson);
            _ = JsonSerializer.Deserialize<List<DetailTransaksi>>(JsonSerializer.Serialize(ds.DetailTransaksi, OpsiJson), OpsiJson);
            _ = JsonSerializer.Deserialize<List<BarangMasuk>>(JsonSerializer.Serialize(ds.BarangMasuk, OpsiJson), OpsiJson);
            _ = JsonSerializer.Deserialize<List<BarangKeluar>>(JsonSerializer.Serialize(ds.BarangKeluar, OpsiJson), OpsiJson);
            _ = JsonSerializer.Deserialize<List<RiwayatStok>>(JsonSerializer.Serialize(ds.RiwayatStok, OpsiJson), OpsiJson);
            _ = JsonSerializer.Deserialize<List<SesiOpname>>(JsonSerializer.Serialize(ds.SesiOpname, OpsiJson), OpsiJson);
            _ = JsonSerializer.Deserialize<List<Aktivitas>>(JsonSerializer.Serialize(ds.Aktivitas, OpsiJson), OpsiJson);
        }

        private static string BackupOperasional(string dataDir)
        {
            string parent = Directory.GetParent(dataDir)?.FullName ?? dataDir;
            string backupDir = Path.Combine(parent, $"Data_Backup_Gen_{DateTime.Now:yyyyMMdd_HHmmss}");
            Directory.CreateDirectory(backupDir);

            foreach (string file in FileOperasional)
            {
                string src = Path.Combine(dataDir, file);
                if (File.Exists(src))
                {
                    File.Copy(src, Path.Combine(backupDir, file), overwrite: true);
                }
            }

            return backupDir;
        }

        private static void TulisDataset(string dataDir, DatasetDummy ds)
        {
            SimpanAtomik(Path.Combine(dataDir, "barang.json"), ds.Barang);
            SimpanAtomik(Path.Combine(dataDir, "transaksi.json"), ds.Transaksi);
            SimpanAtomik(Path.Combine(dataDir, "detail_transaksi.json"), ds.DetailTransaksi);
            SimpanAtomik(Path.Combine(dataDir, "barang_masuk.json"), ds.BarangMasuk);
            SimpanAtomik(Path.Combine(dataDir, "barang_keluar.json"), ds.BarangKeluar);
            SimpanAtomik(Path.Combine(dataDir, "riwayat_stok.json"), ds.RiwayatStok);
            SimpanAtomik(Path.Combine(dataDir, "sesi_opname.json"), ds.SesiOpname);
            SimpanAtomik(Path.Combine(dataDir, "log_aktivitas.json"), ds.Aktivitas);
        }

        private static void SimpanAtomik<T>(string lokasi, List<T> data)
        {
            string tmp = lokasi + ".tmp";
            File.WriteAllText(tmp, JsonSerializer.Serialize(data, OpsiJson), new UTF8Encoding(false));
            File.Move(tmp, lokasi, true);
        }

        private static void CetakRingkasan(DatasetDummy ds, DateTime hariAwal, DateTime hariAkhir)
        {
            int stokAman = ds.Barang.Count(b => b.Stok > b.StokMinimum);
            int stokMin = ds.Barang.Count(b => b.Stok > 0 && b.Stok <= b.StokMinimum);
            int stokHabis = ds.Barang.Count(b => b.Stok == 0);
            long totalOmzet = ds.Transaksi.Sum(t => (long)t.Total);
            long totalModal = ds.DetailTransaksi.Sum(d => (long)d.HargaBeli * d.Jumlah);
            long totalLaba = totalOmzet - totalModal;

            Console.WriteLine();
            Console.WriteLine("--- RINGKASAN DATA DUMMY ---");
            Console.WriteLine($"Periode        : {hariAwal:dd-MM-yyyy} s/d {hariAkhir:dd-MM-yyyy} (30 hari)");
            Console.WriteLine($"Produk         : {ds.Barang.Count} (Aman: {stokAman}, Minimum: {stokMin}, Habis: {stokHabis})");
            Console.WriteLine($"Transaksi      : {ds.Transaksi.Count} (Detail: {ds.DetailTransaksi.Count})");
            Console.WriteLine($"Total Omzet    : Rp {totalOmzet:N0} | Modal: Rp {totalModal:N0} | Laba Kotor: Rp {totalLaba:N0}");
            Console.WriteLine($"Barang Masuk   : {ds.BarangMasuk.Count}");
            Console.WriteLine($"Barang Keluar  : {ds.BarangKeluar.Count}");
            Console.WriteLine($"Sesi Opname    : {ds.SesiOpname.Count}");
            Console.WriteLine($"Riwayat Stok   : {ds.RiwayatStok.Count}");
            Console.WriteLine($"Log Aktivitas  : {ds.Aktivitas.Count}");
        }
    }
}
