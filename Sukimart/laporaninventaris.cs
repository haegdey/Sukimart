using System.Data;
using System.Globalization;
using System.Reflection;

namespace Sukimart
{
    public partial class FormLaporanInventaris : Form
    {
        private static readonly CultureInfo BudayaIndonesia = new CultureInfo("id-ID");
        private readonly string peran;
        private string subHalamanAktif = "jumlah"; // "jumlah" atau "riwayat"

        // Cache data
        private List<Barang> daftarBarang = new List<Barang>();
        private List<ItemMutasiStok> daftarMutasi = new List<ItemMutasiStok>();

        public FormLaporanInventaris() : this("admin") { }

        public FormLaporanInventaris(string peran)
        {
            this.peran = string.IsNullOrEmpty(peran) ? "admin" : peran;
            InitializeComponent();
            UIHelper.InisialisasiForm(this);
            AktifkanBebasFlicker();
            MaximizeBox = true;

            gridJumlahStok.AllowUserToResizeRows = false;
            gridRiwayatStok.AllowUserToResizeRows = false;

            InisialisasiKomponenKustom();
            SesuaikanPeran();
            PasangEventHandlers();

            pnlKanan.Resize += (s, e) => AturTataLetakResponsif();
            AturTataLetakResponsif();

            if (this.peran != "admin" && this.peran != "gudang")
            {
                Shown += (s, e) =>
                {
                    MessageBox.Show("Menu Laporan Inventaris hanya dapat diakses oleh Admin dan Petugas Gudang.", "Akses Ditolak", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    Navigasi.BukaDashboard(this);
                };
                return;
            }

            MuatDataSemua();
        }

        private void AktifkanBebasFlicker()
        {
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint, true);

            try
            {
                var flag = BindingFlags.SetProperty | BindingFlags.Instance | BindingFlags.NonPublic;
                typeof(Panel).InvokeMember("DoubleBuffered", flag, null, pnlKanan, new object[] { true });
                typeof(DataGridView).InvokeMember("DoubleBuffered", flag, null, gridJumlahStok, new object[] { true });
                typeof(DataGridView).InvokeMember("DoubleBuffered", flag, null, gridRiwayatStok, new object[] { true });
            }
            catch
            {
            }
        }

        private void InisialisasiKomponenKustom()
        {
            dtpMulai.Format = DateTimePickerFormat.Custom;
            dtpMulai.CustomFormat = "dd-MM-yyyy";
            dtpSelesai.Format = DateTimePickerFormat.Custom;
            dtpSelesai.CustomFormat = "dd-MM-yyyy";

            dtpMulai.Value = DateTime.Today.AddDays(-30);
            dtpSelesai.Value = DateTime.Today;

            cmbFilterStatus.SelectedIndex = 0;
            cmbJenisPergerakan.SelectedIndex = 0;

            pnlKiri.BackColor = UIHelper.WarnaPutih;
            pnlKanan.BackColor = UIHelper.WarnaLatar;
            pnlSubJumlahStok.BackColor = UIHelper.WarnaLatar;
            pnlSubRiwayatStok.BackColor = UIHelper.WarnaLatar;

            PanelKartu[] kartuKpi = { pnlCard1, pnlCard2, pnlCard3, pnlCard4 };
            foreach (PanelKartu kartu in kartuKpi)
            {
                kartu.BackColor = UIHelper.WarnaPutih;
                kartu.WarnaAksen = UIHelper.WarnaKuning;
                kartu.WarnaGaris = UIHelper.WarnaGaris;
            }

            btnLaporanInventaris.BackColor = UIHelper.WarnaKuning;
            btnLaporanInventaris.ForeColor = UIHelper.WarnaTeksUtama;
            btnLaporanInventaris.Font = FontInter.Buat(10F, FontStyle.Bold);

            btnLaporan.BackColor = UIHelper.WarnaPutih;
            btnLaporan.ForeColor = UIHelper.WarnaTeksUtama;
            btnLaporan.Font = FontInter.Buat(10F, FontStyle.Regular);

            AturTombolSub(btnSubJumlahStok, "Jumlah Stok", true);
            AturTombolSub(btnSubRiwayatStok, "Riwayat Stok", false);

            lblJudul.Font = FontInter.Buat(16F, FontStyle.Bold);
            lblCard1Judul.Font = FontInter.Buat(8.5F, FontStyle.Bold);
            lblCard2Judul.Font = FontInter.Buat(8.5F, FontStyle.Bold);
            lblCard3Judul.Font = FontInter.Buat(8.5F, FontStyle.Bold);
            lblCard4Judul.Font = FontInter.Buat(8.5F, FontStyle.Bold);

            lblCard1Nilai.Font = FontInter.Buat(16F, FontStyle.Bold);
            lblCard2Nilai.Font = FontInter.Buat(16F, FontStyle.Bold);
            lblCard3Nilai.Font = FontInter.Buat(16F, FontStyle.Bold);
            lblCard4Nilai.Font = FontInter.Buat(16F, FontStyle.Bold);

            txtCariJumlah.Font = FontInter.Buat(9.5F);
            cmbFilterStatus.Font = FontInter.Buat(9.5F);

            dtpMulai.Font = FontInter.Buat(9.5F);
            dtpSelesai.Font = FontInter.Buat(9.5F);
            lblSampai.Font = FontInter.Buat(9F);
            btnTerapkanRiwayat.Font = FontInter.Buat(9.5F, FontStyle.Bold);
            txtCariRiwayat.Font = FontInter.Buat(9.5F);
            cmbJenisPergerakan.Font = FontInter.Buat(9.5F);
            lblInfoPetunjuk.Font = FontInter.Buat(8.5F);

            gridJumlahStok.AutoGenerateColumns = false;
            colJumlahKode.DataPropertyName = "Kode";
            colJumlahNama.DataPropertyName = "Nama";
            colJumlahStok.DataPropertyName = "Stok";
            colJumlahMin.DataPropertyName = "StokMinimum";
            colJumlahStatus.DataPropertyName = "Status";

            gridRiwayatStok.AutoGenerateColumns = false;
            colRiwayatTanggal.DataPropertyName = "TanggalFormat";
            colRiwayatKode.DataPropertyName = "KodeBarang";
            colRiwayatNama.DataPropertyName = "NamaBarang";
            colRiwayatJenis.DataPropertyName = "Jenis";
            colRiwayatJumlah.DataPropertyName = "JumlahFormat";
            colRiwayatKet.DataPropertyName = "Keterangan";
            colRiwayatOleh.DataPropertyName = "Pengguna";

            colJumlahKode.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleLeft;
            colJumlahKode.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleLeft;

            colJumlahNama.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleLeft;
            colJumlahNama.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleLeft;

            colJumlahStok.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleCenter;
            colJumlahStok.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;

            colJumlahMin.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleCenter;
            colJumlahMin.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;

            colJumlahStatus.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleCenter;
            colJumlahStatus.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;

            colRiwayatJenis.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleCenter;
            colRiwayatJenis.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;

            colRiwayatJumlah.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleCenter;
            colRiwayatJumlah.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;

            gridJumlahStok.CellFormatting += GridJumlahStok_CellFormatting;
            gridRiwayatStok.CellFormatting += GridRiwayatStok_CellFormatting;
            gridJumlahStok.CellDoubleClick += GridJumlahStok_CellDoubleClick;
            gridJumlahStok.KeyDown += GridJumlahStok_KeyDown;
            gridRiwayatStok.CellDoubleClick += GridRiwayatStok_CellDoubleClick;
            gridRiwayatStok.KeyDown += GridRiwayatStok_KeyDown;
        }

        private static void AturTombolSub(Button tombol, string teks, bool aktif, int lebar = 130)
        {
            tombol.BackColor = aktif ? UIHelper.WarnaKuning : UIHelper.WarnaPutih;
            tombol.Cursor = Cursors.Hand;
            tombol.FlatAppearance.BorderColor = UIHelper.WarnaGaris;
            tombol.FlatAppearance.BorderSize = aktif ? 0 : 1;
            tombol.FlatStyle = FlatStyle.Flat;
            tombol.Font = FontInter.Buat(9.5F, aktif ? FontStyle.Bold : FontStyle.Regular);
            tombol.ForeColor = aktif ? UIHelper.WarnaTeksUtama : UIHelper.WarnaTeksSekunder;
            tombol.Size = new Size(lebar, 32);
            tombol.Text = teks;
        }

        private void SesuaikanPeran()
        {
            if (this.peran == "kasir")
            {
                btnKasir.Visible = true;
                btnRiwayat.Visible = true;
                btnGudang.Visible = false;
                btnLaporan.Visible = false;
                btnLaporanInventaris.Visible = false;
                btnPengguna.Visible = false;
                btnLogAktivitas.Visible = false;
            }
            else if (this.peran == "gudang")
            {
                btnKasir.Visible = false;
                btnRiwayat.Visible = false;
                btnGudang.Visible = true;
                btnLaporan.Visible = false;
                btnLaporanInventaris.Visible = true;
                btnPengguna.Visible = false;
                btnLogAktivitas.Visible = false;
            }
            else
            {
                btnKasir.Visible = true;
                btnRiwayat.Visible = true;
                btnGudang.Visible = true;
                btnLaporan.Visible = true;
                btnLaporanInventaris.Visible = true;
                btnPengguna.Visible = true;
                btnLogAktivitas.Visible = true;
            }

            UIHelper.SusunTombolSidebar(pnlKiri);
        }

        private void PasangEventHandlers()
        {
            btnDashboard.Click += (s, e) => Navigasi.BukaDashboard(this);
            btnKasir.Click += (s, e) => Navigasi.BukaKasir(this);
            btnKatalog.Click += (s, e) => Navigasi.BukaKatalog(this);
            btnRiwayat.Click += (s, e) => Navigasi.BukaRiwayat(this);
            btnGudang.Click += (s, e) => Navigasi.BukaGudang(this);
            btnLaporan.Click += (s, e) => Navigasi.BukaLaporanPenjualan(this);
            btnPengguna.Click += (s, e) => Navigasi.BukaPengguna(this);
            btnLogAktivitas.Click += (s, e) => Navigasi.BukaLogAktivitas(this);
            btnGantiSandi.Click += (s, e) => Navigasi.BukaGantiKataSandi(this);
            btnKeluar.Click += (s, e) => Navigasi.KonfirmasiDanKeluar(this);

            btnSubJumlahStok.Click += (s, e) => BeralihSubHalaman("jumlah");
            btnSubRiwayatStok.Click += (s, e) => BeralihSubHalaman("riwayat");

            txtCariJumlah.TextChanged += (s, e) => TerapkanFilterJumlahStok();
            cmbFilterStatus.SelectedIndexChanged += (s, e) => TerapkanFilterJumlahStok();

            btnTerapkanRiwayat.Click += (s, e) => TerapkanFilterRiwayatStok();
            txtCariRiwayat.TextChanged += (s, e) => TerapkanFilterRiwayatStok();
            cmbJenisPergerakan.SelectedIndexChanged += (s, e) => TerapkanFilterRiwayatStok();

            dtpMulai.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; TerapkanFilterRiwayatStok(); } };
            dtpSelesai.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; TerapkanFilterRiwayatStok(); } };
        }

        private void BeralihSubHalaman(string sub)
        {
            if (subHalamanAktif == sub) return;
            subHalamanAktif = sub;

            AturTombolSub(btnSubJumlahStok, "Jumlah Stok", sub == "jumlah");
            AturTombolSub(btnSubRiwayatStok, "Riwayat Stok", sub == "riwayat");

            pnlKanan.SuspendLayout();
            try
            {
                bool isJumlah = sub == "jumlah";
                pnlSubJumlahStok.Visible = isJumlah;
                pnlSubRiwayatStok.Visible = !isJumlah;

                // Kontrol Jumlah Stok
                txtCariJumlah.Visible = true;
                cmbFilterStatus.Visible = true;
                gridJumlahStok.Visible = true;
                lblInfoPetunjuk.Visible = true;

                // Kontrol Riwayat Stok
                dtpMulai.Visible = true;
                lblSampai.Visible = true;
                dtpSelesai.Visible = true;
                btnTerapkanRiwayat.Visible = true;
                txtCariRiwayat.Visible = true;
                cmbJenisPergerakan.Visible = true;
                gridRiwayatStok.Visible = true;

                AturTataLetakResponsif();

                if (isJumlah)
                {
                    TerapkanFilterJumlahStok();
                }
                else
                {
                    TerapkanFilterRiwayatStok();
                }
            }
            finally
            {
                pnlKanan.ResumeLayout();
            }
        }

        private void AturTataLetakResponsif()
        {
            int margin = 40;
            int lebarTersedia = pnlKanan.ClientSize.Width - (margin * 2);
            if (lebarTersedia < 500) return;
            int jarak = 20;
            int lebarKartu = (lebarTersedia - 3 * jarak) / 4;

            // 1. Header & Sub-Navigasi (Jumlah Stok & Riwayat Stok)
            lblJudul.Location = new Point(margin, 24);
            btnSubJumlahStok.Location = new Point(margin, 68);
            btnSubJumlahStok.Size = new Size(130, 32);
            btnSubRiwayatStok.Location = new Point(margin + 138, 68);
            btnSubRiwayatStok.Size = new Size(130, 32);

            // 2. 4 Kartu KPI
            int yCards = 112;
            int tinggiKartu = 104;
            pnlCard1.Location = new Point(margin, yCards);
            pnlCard1.Size = new Size(lebarKartu, tinggiKartu);
            pnlCard2.Location = new Point(margin + lebarKartu + jarak, yCards);
            pnlCard2.Size = new Size(lebarKartu, tinggiKartu);
            pnlCard3.Location = new Point(margin + 2 * (lebarKartu + jarak), yCards);
            pnlCard3.Size = new Size(lebarKartu, tinggiKartu);
            pnlCard4.Location = new Point(margin + 3 * (lebarKartu + jarak), yCards);
            pnlCard4.Size = new Size(lebarKartu, tinggiKartu);

            // 3. Subhalaman & Filter Section
            int ySub = yCards + tinggiKartu + 8;
            int tinggiSub = Math.Max(300, pnlKanan.ClientSize.Height - ySub);
            pnlSubJumlahStok.Location = new Point(0, ySub);
            pnlSubJumlahStok.Size = new Size(pnlKanan.ClientSize.Width, tinggiSub);
            pnlSubRiwayatStok.Location = new Point(0, ySub);
            pnlSubRiwayatStok.Size = new Size(pnlKanan.ClientSize.Width, tinggiSub);

            int yFilter = 8;
            if (subHalamanAktif == "jumlah")
            {
                txtCariJumlah.Location = new Point(margin, yFilter);
                txtCariJumlah.Size = new Size(300, 27);
                cmbFilterStatus.Location = new Point(margin + 312, yFilter);
                cmbFilterStatus.Size = new Size(160, 27);
            }
            else
            {
                dtpMulai.Location = new Point(margin, yFilter + 2);
                dtpMulai.Size = new Size(130, 27);
                lblSampai.Location = new Point(margin + 138, yFilter + 7);
                lblSampai.Size = new Size(28, 20);
                dtpSelesai.Location = new Point(margin + 172, yFilter + 2);
                dtpSelesai.Size = new Size(130, 27);
                btnTerapkanRiwayat.Location = new Point(margin + 312, yFilter);
                btnTerapkanRiwayat.Size = new Size(92, 32);

                int xSisa = margin + 416;
                int lebarSisa = lebarTersedia - 416;
                int lebarCombo = 150;
                int lebarSearch = Math.Max(200, lebarSisa - lebarCombo - 12);

                txtCariRiwayat.Location = new Point(xSisa, yFilter);
                txtCariRiwayat.Size = new Size(lebarSearch, 27);
                cmbJenisPergerakan.Location = new Point(xSisa + lebarSearch + 12, yFilter);
                cmbJenisPergerakan.Size = new Size(lebarCombo, 27);
            }

            // 4. DataGridView
            int yGrid = 56;
            int tinggiGrid = Math.Max(180, tinggiSub - yGrid - 48);

            gridJumlahStok.Location = new Point(margin, yGrid);
            gridJumlahStok.Size = new Size(lebarTersedia, tinggiGrid);

            gridRiwayatStok.Location = new Point(margin, yGrid);
            gridRiwayatStok.Size = new Size(lebarTersedia, tinggiGrid);

            lblInfoPetunjuk.Location = new Point(margin, yGrid + tinggiGrid + 10);
        }

        public void MuatDataSemua()
        {
            try
            {
                daftarBarang = PenyimpananData.BacaBarang();
                daftarMutasi = MuatSeluruhRiwayatMutasi();

                if (subHalamanAktif == "jumlah")
                {
                    TerapkanFilterJumlahStok();
                }
                else
                {
                    TerapkanFilterRiwayatStok();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Gagal memuat data inventaris: " + ex.Message, "Kesalahan", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        #region Subhalaman Jumlah Stok

        public static string TentukanStatusStok(int stok, int stokMinimum)
        {
            if (stok == 0) return "HABIS";
            if (stok < stokMinimum) return "KRITIS";
            if (stok == stokMinimum) return "MINIMUM";
            return "AMAN";
        }

        private void TerapkanFilterJumlahStok()
        {
            var dataAktif = daftarBarang.Where(b => b.Aktif).ToList();

            // Hitung 4 Kartu KPI Jumlah Stok
            int totalJenis = dataAktif.Count;
            int totalAman = dataAktif.Count(b => b.Stok > b.StokMinimum);
            int totalMinimum = dataAktif.Count(b => b.Stok == b.StokMinimum && b.StokMinimum > 0);
            int totalHabis = dataAktif.Count(b => b.Stok == 0);

            lblCard1Judul.Text = "TOTAL JENIS BARANG";
            lblCard1Nilai.Text = totalJenis.ToString("N0", BudayaIndonesia);
            lblCard1Nilai.ForeColor = UIHelper.WarnaTeksUtama;

            lblCard2Judul.Text = "STOK AMAN";
            lblCard2Nilai.Text = totalAman.ToString("N0", BudayaIndonesia);
            lblCard2Nilai.ForeColor = UIHelper.WarnaAman;

            lblCard3Judul.Text = "STOK MINIMUM";
            lblCard3Nilai.Text = totalMinimum.ToString("N0", BudayaIndonesia);
            lblCard3Nilai.ForeColor = UIHelper.WarnaMinimum;

            lblCard4Judul.Text = "STOK HABIS";
            lblCard4Nilai.Text = totalHabis.ToString("N0", BudayaIndonesia);
            lblCard4Nilai.ForeColor = UIHelper.WarnaHabis;

            // Filter Tabel
            string cari = txtCariJumlah.Text.Trim().ToLower();
            string filterStatus = cmbFilterStatus.SelectedItem?.ToString() ?? "Semua Status";

            var hasil = dataAktif.Select(b => new ItemTabelJumlahStok
            {
                Kode = b.Kode,
                Nama = b.Nama,
                Stok = b.Stok,
                StokMinimum = b.StokMinimum,
                Status = TentukanStatusStok(b.Stok, b.StokMinimum)
            }).Where(item =>
            {
                bool cocokCari = string.IsNullOrEmpty(cari) ||
                                 item.Kode.ToLower().Contains(cari) ||
                                 item.Nama.ToLower().Contains(cari);

                bool cocokStatus = true;
                if (filterStatus == "Aman") cocokStatus = item.Status == "AMAN";
                else if (filterStatus == "Minimum") cocokStatus = item.Status == "MINIMUM";
                else if (filterStatus == "Kritis") cocokStatus = item.Status == "KRITIS";
                else if (filterStatus == "Habis") cocokStatus = item.Status == "HABIS";

                return cocokCari && cocokStatus;
            }).OrderBy(item =>
            {
                // Urutan prioritas: Habis (1), Kritis (2), Minimum (3), Aman (4)
                return item.Status switch
                {
                    "HABIS" => 1,
                    "KRITIS" => 2,
                    "MINIMUM" => 3,
                    _ => 4
                };
            }).ThenBy(item => item.Nama).ToList();

            gridJumlahStok.DataSource = null;
            gridJumlahStok.DataSource = hasil;
        }

        private void GridJumlahStok_CellFormatting(object? sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0) return;

            var grid = gridJumlahStok;
            if (e.ColumnIndex == colJumlahStok.Index || e.ColumnIndex == colJumlahMin.Index)
            {
                if (e.Value is int angka)
                {
                    e.Value = angka.ToString("N0", BudayaIndonesia);
                    e.FormattingApplied = true;
                }
            }
            else if (e.ColumnIndex == colJumlahStatus.Index && e.CellStyle != null)
            {
                string status = e.Value?.ToString() ?? "";
                e.CellStyle.Font = FontInter.Buat(9.5F, FontStyle.Bold);
                switch (status)
                {
                    case "HABIS":
                        e.CellStyle.ForeColor = Color.FromArgb(220, 38, 38);
                        break;
                    case "KRITIS":
                        e.CellStyle.ForeColor = Color.FromArgb(234, 88, 12);
                        break;
                    case "MINIMUM":
                        e.CellStyle.ForeColor = Color.FromArgb(217, 119, 6);
                        break;
                    case "AMAN":
                        e.CellStyle.ForeColor = Color.FromArgb(16, 149, 102);
                        break;
                }
            }
        }

        private void GridJumlahStok_CellDoubleClick(object? sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0 && e.RowIndex < gridJumlahStok.Rows.Count)
            {
                BukaKartuStokTerpilih();
            }
        }

        private void GridJumlahStok_KeyDown(object? sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                BukaKartuStokTerpilih();
            }
        }

        private void BukaKartuStokTerpilih()
        {
            if (gridJumlahStok.CurrentRow?.DataBoundItem is ItemTabelJumlahStok item)
            {
                using FormRiwayatStok formKartu = new FormRiwayatStok(item.Kode);
                formKartu.ShowDialog(this);
                // Muat ulang data jika terjadi perubahan saat di kartu stok
                daftarBarang = PenyimpananData.BacaBarang();
                daftarMutasi = MuatSeluruhRiwayatMutasi();
                TerapkanFilterJumlahStok();
            }
        }

        #endregion

        #region Subhalaman Riwayat Stok

        private List<ItemMutasiStok> MuatSeluruhRiwayatMutasi()
        {
            List<ItemMutasiStok> hasil = new List<ItemMutasiStok>();
            HashSet<string> signatureUnik = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            // 1. Data dari RiwayatStok (tercatat dari form kasir / gudang)
            List<RiwayatStok> listRiwayat = PenyimpananData.BacaRiwayatStok();
            foreach (var r in listRiwayat)
            {
                string jenis = NormalisasiJenis(r.Jenis);
                hasil.Add(new ItemMutasiStok
                {
                    Tanggal = r.Tanggal,
                    KodeBarang = r.KodeBarang,
                    NamaBarang = r.NamaBarang,
                    Jenis = jenis,
                    Jumlah = r.Jumlah,
                    StokSebelum = r.StokSebelum,
                    StokSesudah = r.StokSesudah,
                    Keterangan = !string.IsNullOrWhiteSpace(r.Keterangan) ? r.Keterangan : "-",
                    Pengguna = !string.IsNullOrWhiteSpace(r.Pengguna) ? r.Pengguna : "-"
                });

                // Buat tanda pengenal agar tidak terduplikasi dengan data transaksi / barang masuk / barang keluar
                signatureUnik.Add($"{r.KodeBarang}_{r.Tanggal:yyyyMMddHHmmss}_{r.Jumlah}");
                if (!string.IsNullOrWhiteSpace(r.Keterangan))
                {
                    signatureUnik.Add(r.Keterangan.Trim());
                }
            }

            // 2. Data BarangMasuk jika ada catatan yang belum masuk ke RiwayatStok
            List<BarangMasuk> listMasuk = PenyimpananData.BacaBarangMasuk();
            foreach (var bm in listMasuk)
            {
                if (signatureUnik.Contains(bm.Id) || signatureUnik.Contains($"{bm.KodeBarang}_{bm.Tanggal:yyyyMMddHHmmss}_{bm.Jumlah}"))
                {
                    continue;
                }

                hasil.Add(new ItemMutasiStok
                {
                    Tanggal = bm.Tanggal,
                    KodeBarang = bm.KodeBarang,
                    NamaBarang = bm.NamaBarang,
                    Jenis = "MASUK",
                    Jumlah = bm.Jumlah,
                    Keterangan = !string.IsNullOrWhiteSpace(bm.Pemasok) ? $"{bm.Id} · {bm.Pemasok}" : bm.Id,
                    Pengguna = !string.IsNullOrWhiteSpace(bm.Petugas) ? bm.Petugas : "-"
                });
            }

            // 3. Data BarangKeluar jika ada catatan yang belum masuk ke RiwayatStok
            List<BarangKeluar> listKeluar = PenyimpananData.BacaBarangKeluar();
            foreach (var bk in listKeluar)
            {
                if (signatureUnik.Contains(bk.Id) || signatureUnik.Contains($"{bk.KodeBarang}_{bk.Tanggal:yyyyMMddHHmmss}_{bk.Jumlah}"))
                {
                    continue;
                }

                hasil.Add(new ItemMutasiStok
                {
                    Tanggal = bk.Tanggal,
                    KodeBarang = bk.KodeBarang,
                    NamaBarang = bk.NamaBarang,
                    Jenis = "KELUAR",
                    Jumlah = bk.Jumlah,
                    Keterangan = !string.IsNullOrWhiteSpace(bk.Alasan) ? $"{bk.Id} · {bk.Alasan}" : bk.Id,
                    Pengguna = !string.IsNullOrWhiteSpace(bk.Petugas) ? bk.Petugas : "-"
                });
            }

            // 4. Data DetailTransaksi (Penjualan Kasir) historis lama jika belum ada di RiwayatStok
            List<Transaksi> listTrx = PenyimpananData.BacaTransaksi();
            List<DetailTransaksi> listDetail = PenyimpananData.BacaDetailTransaksi();
            var dictTrx = listTrx.ToDictionary(t => t.Id, t => t);

            foreach (var det in listDetail)
            {
                if (signatureUnik.Contains(det.IdTransaksi))
                {
                    continue;
                }

                DateTime tglTrx = DateTime.MinValue;
                string kasir = "-";
                if (dictTrx.TryGetValue(det.IdTransaksi, out var trx))
                {
                    tglTrx = trx.Tanggal;
                    kasir = trx.Kasir;
                }

                string sig = $"{det.KodeBarang}_{tglTrx:yyyyMMddHHmmss}_{det.Jumlah}";
                if (signatureUnik.Contains(sig))
                {
                    continue;
                }

                hasil.Add(new ItemMutasiStok
                {
                    Tanggal = tglTrx != DateTime.MinValue ? tglTrx : DateTime.Today,
                    KodeBarang = det.KodeBarang,
                    NamaBarang = det.NamaBarang,
                    Jenis = "PENJUALAN",
                    Jumlah = det.Jumlah,
                    Keterangan = $"Transaksi {det.IdTransaksi}",
                    Pengguna = kasir
                });
            }

            return hasil.OrderByDescending(m => m.Tanggal).ToList();
        }

        private static string NormalisasiJenis(string? jenisRaw)
        {
            if (string.IsNullOrWhiteSpace(jenisRaw)) return "MASUK";
            string j = jenisRaw.Trim().ToUpperInvariant();
            if (j.Contains("OPNAME")) return "PENYESUAIAN OPNAME";
            if (j.Contains("MASUK")) return "MASUK";
            if (j.Contains("KELUAR")) return "KELUAR";
            if (j.Contains("JUAL") || j.Contains("PENJUALAN")) return "PENJUALAN";
            return j;
        }

        private void TerapkanFilterRiwayatStok()
        {
            if (dtpMulai.Value.Date > dtpSelesai.Value.Date)
            {
                MessageBox.Show("Tanggal mulai tidak boleh setelah tanggal selesai.", "Peringatan", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            DateTime mulai = dtpMulai.Value.Date;
            DateTime selesai = dtpSelesai.Value.Date.AddDays(1).AddTicks(-1);
            string cari = txtCariRiwayat.Text.Trim().ToLower();
            string jenisFilter = cmbJenisPergerakan.SelectedItem?.ToString() ?? "Semua Jenis";

            // Saring berdasarkan tanggal, cari, dan jenis
            var hasil = daftarMutasi.Where(m =>
            {
                bool cocokTanggal = m.Tanggal >= mulai && m.Tanggal <= selesai;
                if (!cocokTanggal) return false;

                bool cocokJenis = true;
                if (jenisFilter == "Masuk") cocokJenis = m.Jenis == "MASUK";
                else if (jenisFilter == "Keluar") cocokJenis = m.Jenis == "KELUAR";
                else if (jenisFilter == "Penjualan") cocokJenis = m.Jenis == "PENJUALAN";
                else if (jenisFilter.Contains("Opname", StringComparison.OrdinalIgnoreCase)) cocokJenis = m.Jenis == "PENYESUAIAN OPNAME";
                if (!cocokJenis) return false;

                bool cocokCari = string.IsNullOrEmpty(cari) ||
                                 m.KodeBarang.ToLower().Contains(cari) ||
                                 m.NamaBarang.ToLower().Contains(cari) ||
                                 m.Keterangan.ToLower().Contains(cari) ||
                                 m.Pengguna.ToLower().Contains(cari);

                return cocokCari;
            }).OrderByDescending(m => m.Tanggal).ToList();

            // Hitung 4 Kartu KPI Riwayat Stok (sinkron dengan filter tanggal)
            var mutasiDalamPeriode = daftarMutasi.Where(m => m.Tanggal >= mulai && m.Tanggal <= selesai).ToList();
            int unitMasuk = mutasiDalamPeriode.Where(m => m.Jenis == "MASUK").Sum(m => m.Jumlah);
            int unitKeluar = mutasiDalamPeriode.Where(m => m.Jenis == "KELUAR" || m.Jenis == "PENJUALAN").Sum(m => m.Jumlah);
            int trxMasuk = mutasiDalamPeriode.Count(m => m.Jenis == "MASUK");
            int trxKeluar = mutasiDalamPeriode.Count(m => m.Jenis == "KELUAR" || m.Jenis == "PENJUALAN");

            lblCard1Judul.Text = "TOTAL UNIT MASUK";
            lblCard1Nilai.Text = unitMasuk.ToString("N0", BudayaIndonesia);
            lblCard1Nilai.ForeColor = UIHelper.WarnaAman;

            lblCard2Judul.Text = "TOTAL UNIT KELUAR";
            lblCard2Nilai.Text = unitKeluar.ToString("N0", BudayaIndonesia);
            lblCard2Nilai.ForeColor = UIHelper.WarnaHabis;

            lblCard3Judul.Text = "TRANSAKSI MASUK";
            lblCard3Nilai.Text = trxMasuk.ToString("N0", BudayaIndonesia);
            lblCard3Nilai.ForeColor = UIHelper.WarnaTeksUtama;

            lblCard4Judul.Text = "TRANSAKSI KELUAR";
            lblCard4Nilai.Text = trxKeluar.ToString("N0", BudayaIndonesia);
            lblCard4Nilai.ForeColor = UIHelper.WarnaTeksUtama;

            gridRiwayatStok.DataSource = null;
            gridRiwayatStok.DataSource = hasil;
        }

        private void GridRiwayatStok_CellFormatting(object? sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0 || e.CellStyle == null) return;

            if (e.ColumnIndex == colRiwayatJumlah.Index)
            {
                string val = e.Value?.ToString() ?? "";
                e.CellStyle.Font = FontInter.Buat(9.5F, FontStyle.Bold);
                e.CellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
                if (val.StartsWith("+"))
                {
                    e.CellStyle.ForeColor = Color.FromArgb(16, 149, 102);
                }
                else
                {
                    e.CellStyle.ForeColor = Color.FromArgb(220, 38, 38);
                }
            }
            else if (e.ColumnIndex == colRiwayatJenis.Index)
            {
                string jenis = e.Value?.ToString() ?? "";
                e.CellStyle.Font = FontInter.Buat(9.5F, FontStyle.Bold);
                e.CellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
                if (jenis == "MASUK")
                {
                    e.CellStyle.ForeColor = Color.FromArgb(16, 149, 102);
                }
                else if (jenis == "PENJUALAN")
                {
                    e.CellStyle.ForeColor = Color.FromArgb(59, 130, 246);
                }
                else
                {
                    e.CellStyle.ForeColor = Color.FromArgb(220, 38, 38);
                }
            }
        }

        private void GridRiwayatStok_CellDoubleClick(object? sender, DataGridViewCellEventArgs e)
        {
            // Abaikan klik pada header kolom (-1) atau baris yang tidak valid
            if (e.RowIndex < 0 || e.RowIndex >= gridRiwayatStok.Rows.Count)
            {
                return;
            }

            var row = gridRiwayatStok.Rows[e.RowIndex];
            if (row.DataBoundItem is ItemMutasiStok item)
            {
                string tanda = (item.TandaJumlah == "−" || item.TandaJumlah == "-") ? "-" : "+";
                string jumlahTeks = $"{tanda}{item.Jumlah.ToString("N0", BudayaIndonesia)}";

                string pesan = $"DETAIL RIWAYAT STOK\n\n" +
                               $"Tanggal: {item.Tanggal.ToString("dd-MM-yyyy HH:mm:ss", CultureInfo.InvariantCulture)}\n" +
                               $"Kode Barang: {item.KodeBarang}\n" +
                               $"Nama Barang: {item.NamaBarang}\n" +
                               $"Jenis: {item.Jenis}\n" +
                               $"Jumlah: {jumlahTeks}\n" +
                               $"Keterangan: {item.Keterangan}\n" +
                               $"Oleh: {item.Pengguna}";

                MessageBox.Show(pesan, "Detail Riwayat Stok", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            else
            {
                MessageBox.Show("Data riwayat stok tidak ditemukan.", "Informasi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void GridRiwayatStok_KeyDown(object? sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter && gridRiwayatStok.CurrentRow != null)
            {
                e.SuppressKeyPress = true;
                GridRiwayatStok_CellDoubleClick(gridRiwayatStok, new DataGridViewCellEventArgs(0, gridRiwayatStok.CurrentRow.Index));
            }
        }

        #endregion
    }

    #region Data Transfer Classes

    public class ItemTabelJumlahStok
    {
        public string Kode { get; set; } = "";
        public string Nama { get; set; } = "";
        public int Stok { get; set; }
        public int StokMinimum { get; set; }
        public string Status { get; set; } = "";
    }

    public class ItemMutasiStok
    {
        private static readonly CultureInfo BudayaIndonesia = new CultureInfo("id-ID");

        public DateTime Tanggal { get; set; }
        public string TanggalFormat => Tanggal.ToString("dd-MM-yyyy HH:mm:ss", CultureInfo.InvariantCulture);
        public string KodeBarang { get; set; } = "";
        public string NamaBarang { get; set; } = "";
        public string Jenis { get; set; } = "";
        public int Jumlah { get; set; }
        public int StokSebelum { get; set; }
        public int StokSesudah { get; set; }
        public string TandaJumlah
        {
            get
            {
                if (Jenis == "MASUK") return "+";
                if (Jenis == "PENYESUAIAN OPNAME")
                {
                    return StokSesudah >= StokSebelum ? "+" : "−";
                }
                return "−";
            }
        }
        public string JumlahFormat => TandaJumlah + Jumlah.ToString("N0", BudayaIndonesia);
        public string Keterangan { get; set; } = "";
        public string Pengguna { get; set; } = "";
    }

    #endregion
}