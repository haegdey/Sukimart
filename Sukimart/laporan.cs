using System.Globalization;
using System.Reflection;

namespace Sukimart
{
    public partial class FormLaporan : Form
    {
        private static readonly CultureInfo BudayaIndonesia = new CultureInfo("id-ID");
        private readonly string peran;
        private List<Transaksi> semuaTransaksi = new List<Transaksi>();
        private List<DetailTransaksi> semuaDetail = new List<DetailTransaksi>();
        private string subJenisPenjualan = "transaksi";
        private List<ItemLabaProduk> daftarLabaSaatIni = new List<ItemLabaProduk>();
        private string kolomUrutLaba = "LabaKotor";
        private SortOrder urutanSortLaba = SortOrder.Descending;
        private TemplatePeriode templateAktif = TemplatePeriode.Manual;
        private bool tanggalManualBelumDiterapkan;
        private bool sedangAturTanggalProgramatik;

        private enum TemplatePeriode
        {
            Manual,
            HariIni,
            BulanIni,
            SemuaWaktu
        }

        public FormLaporan() : this("admin") { }

        public FormLaporan(string peran)
        {
            this.peran = string.IsNullOrEmpty(peran) ? "admin" : peran;
            InitializeComponent();
            UIHelper.InisialisasiForm(this);
            AktifkanBebasFlicker();
            MaximizeBox = true;
            gridLaporan.AllowUserToResizeRows = false;
            gridLaba.AllowUserToResizeRows = false;
            SiapkanFilterLaporan();
            SesuaikanPeran();
            PasangEventHandlers();
            pnlKanan.Resize += (s, e) => AturTataLetakResponsif();
            AturTataLetakResponsif();

            if (this.peran != "admin")
            {
                Shown += (s, e) =>
                {
                    MessageBox.Show("Menu Laporan Penjualan hanya dapat diakses oleh Admin.", "Akses Ditolak", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    Navigasi.BukaDashboard(this);
                };
                return;
            }

            MuatDataLaporan();
        }

        private void AktifkanBebasFlicker()
        {
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint, true);

            try
            {
                var flag = BindingFlags.SetProperty | BindingFlags.Instance | BindingFlags.NonPublic;
                typeof(Panel).InvokeMember("DoubleBuffered", flag, null, pnlKanan, new object[] { true });
                typeof(Panel).InvokeMember("DoubleBuffered", flag, null, pnlCard1, new object[] { true });
                typeof(Panel).InvokeMember("DoubleBuffered", flag, null, pnlCard2, new object[] { true });
                typeof(Panel).InvokeMember("DoubleBuffered", flag, null, pnlCard3, new object[] { true });
                typeof(Panel).InvokeMember("DoubleBuffered", flag, null, pnlCard4, new object[] { true });
                typeof(Panel).InvokeMember("DoubleBuffered", flag, null, pnlCardTerlaris, new object[] { true });
                typeof(Panel).InvokeMember("DoubleBuffered", flag, null, pnlCardKasir, new object[] { true });
                typeof(FlowLayoutPanel).InvokeMember("DoubleBuffered", flag, null, flpTerlaris, new object[] { true });
                typeof(FlowLayoutPanel).InvokeMember("DoubleBuffered", flag, null, flpKasir, new object[] { true });
                typeof(DataGridView).InvokeMember("DoubleBuffered", flag, null, gridLaporan, new object[] { true });
                typeof(DataGridView).InvokeMember("DoubleBuffered", flag, null, gridLaba, new object[] { true });
            }
            catch
            {
            }
        }

        private void SiapkanFilterLaporan()
        {
            dtpMulai.Format = DateTimePickerFormat.Custom;
            dtpMulai.CustomFormat = "dd-MM-yyyy";
            dtpSelesai.Format = DateTimePickerFormat.Custom;
            dtpSelesai.CustomFormat = "dd-MM-yyyy";

            sedangAturTanggalProgramatik = true;
            try
            {
                dtpMulai.Value = DateTime.Today.AddDays(-30);
                dtpSelesai.Value = DateTime.Today;
            }
            finally
            {
                sedangAturTanggalProgramatik = false;
            }

            templateAktif = TemplatePeriode.Manual;
            tanggalManualBelumDiterapkan = false;
            PerbaruiTampilanTombolFilter();

            btnLaporan.BackColor = Color.FromArgb(255, 196, 0);
            btnLaporan.ForeColor = Color.FromArgb(31, 41, 55);
            btnLaporan.Font = FontInter.Buat(10F, FontStyle.Bold);

            btnLaporanInventaris.BackColor = Color.White;
            btnLaporanInventaris.ForeColor = Color.FromArgb(31, 41, 55);
            btnLaporanInventaris.Font = FontInter.Buat(10F, FontStyle.Regular);

            AturTombolSub(btnSubTransaksi, "Transaksi", true, 110);
            AturTombolSub(btnSubLaba, "Laba", false, 110);

            lblRingkasan.Font = FontInter.Buat(9F);
            lblRingkasan.ForeColor = Color.FromArgb(75, 85, 99);

            Color warnaNavyJudul = Color.FromArgb(30, 41, 59);
            lblCard1Judul.Font = FontInter.Buat(8.5F, FontStyle.Bold);
            lblCard1Judul.ForeColor = warnaNavyJudul;
            lblCard2Judul.Font = FontInter.Buat(8.5F, FontStyle.Bold);
            lblCard2Judul.ForeColor = warnaNavyJudul;
            lblCard3Judul.Font = FontInter.Buat(8.5F, FontStyle.Bold);
            lblCard3Judul.ForeColor = warnaNavyJudul;
            lblCard4Judul.Font = FontInter.Buat(8.5F, FontStyle.Bold);
            lblCard4Judul.ForeColor = warnaNavyJudul;

            lblTerlarisJudul.Font = FontInter.Buat(9F, FontStyle.Bold);
            lblTerlarisJudul.ForeColor = warnaNavyJudul;
            lblTerlarisKosong.Font = FontInter.Buat(9F);
            lblTerlarisKosong.ForeColor = Color.FromArgb(107, 114, 128);

            lblKasirJudul.Font = FontInter.Buat(9F, FontStyle.Bold);
            lblKasirJudul.ForeColor = warnaNavyJudul;
            lblKasirKosong.Font = FontInter.Buat(9F);
            lblKasirKosong.ForeColor = Color.FromArgb(107, 114, 128);

            PanelKartu[] kartuLaporan = { pnlCard1, pnlCard2, pnlCard3, pnlCard4, pnlCardTerlaris, pnlCardKasir };
            foreach (PanelKartu kartu in kartuLaporan)
            {
                kartu.BackColor = UIHelper.WarnaPutih;
                kartu.WarnaAksen = UIHelper.WarnaKuning;
                kartu.WarnaGaris = UIHelper.WarnaGaris;
            }

            lblInfoHitung.Font = FontInter.Buat(8.5F);
            lblInfoHitung.ForeColor = Color.FromArgb(107, 114, 128);
            lblInfoHitung.Text = "Laba kotor dihitung dari (harga jual saat transaksi − harga beli saat transaksi) × jumlah terjual.";

            lblJudulTabel.Font = FontInter.Buat(11F, FontStyle.Bold);
            lblJudulTabel.ForeColor = Color.FromArgb(31, 41, 55);
            lblJudulTabel.Text = "Rincian Laba per Produk";

            lblSampai.Font = FontInter.Buat(9F);
            dtpMulai.Font = FontInter.Buat(9.5F);
            dtpSelesai.Font = FontInter.Buat(9.5F);
            btnFilterHariIni.Font = FontInter.Buat(9.5F);
            btnFilterBulanIni.Font = FontInter.Buat(9.5F);
            btnFilterSemuaWaktu.Font = FontInter.Buat(9.5F);
            btnTerapkanTanggal.Font = FontInter.Buat(9.5F, FontStyle.Bold);

            lblTotalJudul.Font = FontInter.Buat(9.5F, FontStyle.Bold);
            lblTotalJudul.ForeColor = Color.FromArgb(55, 65, 81);
            lblTotalTerjualLabel.Font = FontInter.Buat(8F);
            lblTotalTerjualLabel.ForeColor = Color.FromArgb(107, 114, 128);
            lblTotalTerjualNilai.Font = FontInter.Buat(9.5F, FontStyle.Bold);
            lblTotalTerjualNilai.ForeColor = Color.FromArgb(31, 41, 55);
            lblTotalPendapatanLabel.Font = FontInter.Buat(8F);
            lblTotalPendapatanLabel.ForeColor = Color.FromArgb(107, 114, 128);
            lblTotalPendapatanNilai.Font = FontInter.Buat(9.5F, FontStyle.Bold);
            lblTotalPendapatanNilai.ForeColor = Color.FromArgb(31, 41, 55);
            lblTotalModalLabel.Font = FontInter.Buat(8F);
            lblTotalModalLabel.ForeColor = Color.FromArgb(107, 114, 128);
            lblTotalModalNilai.Font = FontInter.Buat(9.5F, FontStyle.Bold);
            lblTotalModalNilai.ForeColor = Color.FromArgb(31, 41, 55);
            lblTotalLabaLabel.Font = FontInter.Buat(8F);
            lblTotalLabaLabel.ForeColor = Color.FromArgb(107, 114, 128);
            lblTotalLabaNilai.Font = FontInter.Buat(9.5F, FontStyle.Bold);
            lblTotalLabaNilai.ForeColor = Color.FromArgb(16, 149, 102);

            AturTampilanGridLaba();

            pnlTotalLaba.Paint += (s, e) =>
            {
                using var pen = new Pen(Color.FromArgb(229, 231, 235), 1);
                e.Graphics.DrawLine(pen, 0, 0, pnlTotalLaba.Width, 0);
            };
        }

        private void AturTampilanGridLaba()
        {
            gridLaba.AutoGenerateColumns = false;
            gridLaba.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            gridLaba.ColumnHeadersHeight = 44;
            gridLaba.ColumnHeadersDefaultCellStyle.Padding = new Padding(10, 0, 10, 0);
            gridLaba.DefaultCellStyle.Padding = new Padding(10, 0, 10, 0);

            AturKolomLaba(colLabaKode, "Kode", 13F, 80, DataGridViewContentAlignment.MiddleLeft);
            AturKolomLaba(colLabaNama, "Nama Produk", 23F, 140, DataGridViewContentAlignment.MiddleLeft);
            AturKolomLaba(colLabaTerjual, "Terjual", 10F, 75, DataGridViewContentAlignment.MiddleCenter);
            AturKolomLaba(colLabaPendapatan, "Pendapatan", 18F, 110, DataGridViewContentAlignment.MiddleRight);
            AturKolomLaba(colLabaModal, "Total Modal", 18F, 110, DataGridViewContentAlignment.MiddleRight);
            AturKolomLaba(colLabaKotor, "Laba Kotor", 18F, 110, DataGridViewContentAlignment.MiddleRight);
        }

        private static void AturKolomLaba(
            DataGridViewColumn kolom,
            string headerText,
            float fillWeight,
            int minWidth,
            DataGridViewContentAlignment alignment)
        {
            kolom.HeaderText = headerText;
            kolom.FillWeight = fillWeight;
            kolom.MinimumWidth = minWidth;
            kolom.DefaultCellStyle.Alignment = alignment;
            if (kolom.HeaderCell != null)
            {
                kolom.HeaderCell.Style.Alignment = alignment;
            }
        }

        private static void AturTombolSub(Button tombol, string teks, bool aktif, int lebar = 110)
        {
            tombol.BackColor = aktif ? Color.FromArgb(255, 196, 0) : Color.White;
            tombol.Cursor = Cursors.Hand;
            tombol.FlatAppearance.BorderColor = Color.FromArgb(209, 213, 219);
            tombol.FlatAppearance.BorderSize = aktif ? 0 : 1;
            tombol.FlatStyle = FlatStyle.Flat;
            tombol.Font = FontInter.Buat(9.5F, aktif ? FontStyle.Bold : FontStyle.Regular);
            tombol.ForeColor = aktif ? Color.FromArgb(31, 41, 55) : Color.FromArgb(75, 85, 99);
            tombol.Size = new Size(lebar, 32);
            tombol.Text = teks;
        }

        private void AturTataLetakResponsif()
        {
            if (nightControlBox1 != null)
            {
                nightControlBox1.Location = new Point(pnlKanan.ClientSize.Width - nightControlBox1.Width, 0);
                nightControlBox1.BringToFront();
            }

            int margin = 40;
            int lebarTersedia = pnlKanan.ClientSize.Width - (margin * 2);
            if (lebarTersedia < 500) return;
            int jarak = 20;
            int lebarKartu = (lebarTersedia - 3 * jarak) / 4;

            // 1. Header & Sub-Navigasi (Transaksi & Laba) di atas 4 kartu
            lblJudul.Location = new Point(margin, 24);
            btnSubTransaksi.Location = new Point(margin, 68);
            btnSubTransaksi.Size = new Size(110, 32);
            btnSubTransaksi.Visible = true;
            btnSubLaba.Location = new Point(margin + 118, 68);
            btnSubLaba.Size = new Size(110, 32);
            btnSubLaba.Visible = true;

            // 2. 4 Panel KPI Cards (tersusun horizontal di bawah tombol sub-navigasi)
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

            bool isLaba = subJenisPenjualan == "laba";

            int ySub = yCards + tinggiKartu + 8;
            int tinggiSub = Math.Max(300, pnlKanan.ClientSize.Height - ySub);
            pnlSubTransaksi.Location = new Point(0, ySub);
            pnlSubTransaksi.Size = new Size(pnlKanan.ClientSize.Width, tinggiSub);
            pnlSubLaba.Location = new Point(0, ySub);
            pnlSubLaba.Size = new Size(pnlKanan.ClientSize.Width, tinggiSub);

            pnlSubTransaksi.Visible = !isLaba;
            pnlSubLaba.Visible = isLaba;

            int yFilter;
            int tinggiAnalytics = 216;
            if (isLaba)
            {
                yFilter = ySub + 8;
            }
            else
            {
                int yAnalytics = 8;
                int lebarAnalyticsKiri = (lebarTersedia - jarak) / 2;
                int lebarAnalyticsKanan = lebarTersedia - jarak - lebarAnalyticsKiri;

                pnlCardTerlaris.Location = new Point(margin, yAnalytics);
                pnlCardTerlaris.Size = new Size(lebarAnalyticsKiri, tinggiAnalytics);

                pnlCardKasir.Location = new Point(margin + lebarAnalyticsKiri + jarak, yAnalytics);
                pnlCardKasir.Size = new Size(lebarAnalyticsKanan, tinggiAnalytics);

                lblTerlarisJudul.Location = new Point(20, 16);
                flpTerlaris.Location = new Point(20, 42);
                flpTerlaris.Size = new Size(Math.Max(100, pnlCardTerlaris.ClientSize.Width - 40), tinggiAnalytics - 54);
                lblTerlarisKosong.Location = new Point(20, 50);
                SesuaikanLebarItemFlow(flpTerlaris);

                lblKasirJudul.Location = new Point(20, 16);
                flpKasir.Location = new Point(20, 42);
                flpKasir.Size = new Size(Math.Max(100, pnlCardKasir.ClientSize.Width - 40), tinggiAnalytics - 54);
                lblKasirKosong.Location = new Point(20, 50);
                SesuaikanLebarItemFlow(flpKasir);

                yFilter = ySub + yAnalytics + tinggiAnalytics + 16;
            }

            // 3. Filter Tanggal (di bawah 2 Analytics Card pada mode Transaksi, atau di bawah 4 KPI Card pada mode Laba)
            int xFilter = margin;
            btnFilterHariIni.Location = new Point(xFilter, yFilter);
            btnFilterHariIni.Size = new Size(90, 32);
            xFilter += btnFilterHariIni.Width + 8;

            btnFilterBulanIni.Location = new Point(xFilter, yFilter);
            btnFilterBulanIni.Size = new Size(96, 32);
            xFilter += btnFilterBulanIni.Width + 8;

            btnFilterSemuaWaktu.Location = new Point(xFilter, yFilter);
            btnFilterSemuaWaktu.Size = new Size(116, 32);
            xFilter += btnFilterSemuaWaktu.Width + 12;

            pnlPemisahFilter.Location = new Point(xFilter, yFilter + 5);
            pnlPemisahFilter.Size = new Size(1, 22);
            xFilter += pnlPemisahFilter.Width + 12;

            dtpMulai.Location = new Point(xFilter, yFilter + 2);
            dtpMulai.Size = new Size(130, 27);
            xFilter += dtpMulai.Width + 8;

            lblSampai.Location = new Point(xFilter, yFilter + 7);
            lblSampai.Size = new Size(28, 20);
            xFilter += lblSampai.Width + 6;

            dtpSelesai.Location = new Point(xFilter, yFilter + 2);
            dtpSelesai.Size = new Size(130, 27);
            xFilter += dtpSelesai.Width + 10;

            btnTerapkanTanggal.Location = new Point(xFilter, yFilter);
            btnTerapkanTanggal.Size = new Size(96, 32);

            btnFilterHariIni.BringToFront();
            btnFilterBulanIni.BringToFront();
            btnFilterSemuaWaktu.BringToFront();
            pnlPemisahFilter.BringToFront();
            dtpMulai.BringToFront();
            lblSampai.BringToFront();
            dtpSelesai.BringToFront();
            btnTerapkanTanggal.BringToFront();

            // 4. Keterangan Perhitungan & Judul Tabel (di dalam pnlSubLaba)
            int yInfo = 50;
            lblInfoHitung.Visible = true;
            lblJudulTabel.Visible = true;
            lblRingkasan.Visible = false;
            lblInfoHitung.Location = new Point(margin, yInfo);
            lblJudulTabel.Location = new Point(margin, yInfo + 22);

            // 5. DataGridView
            int yGridTransaksi = 8 + tinggiAnalytics + 56;
            int tinggiGridTransaksi = Math.Max(180, pnlSubTransaksi.ClientSize.Height - yGridTransaksi - 20);
            gridLaporan.Location = new Point(margin, yGridTransaksi);
            gridLaporan.Size = new Size(lebarTersedia, tinggiGridTransaksi);
            gridLaporan.Visible = true;

            int yGridLaba = 100;
            int tinggiTotal = 48;
            int tinggiGridLaba = Math.Max(180, pnlSubLaba.ClientSize.Height - yGridLaba - (tinggiTotal + 24));
            gridLaba.Location = new Point(margin, yGridLaba);
            gridLaba.Size = new Size(lebarTersedia, tinggiGridLaba);
            gridLaba.Visible = true;

            // 6. Area Ringkasan Total di Bawah DataGridView (menggunakan TableLayoutPanel proporsional)
            pnlTotalLaba.Visible = true;
            if (isLaba)
            {
                int yTotal = yGridLaba + tinggiGridLaba + 6;
                pnlTotalLaba.Location = new Point(margin, yTotal);
                pnlTotalLaba.Size = new Size(lebarTersedia, tinggiTotal);
                SesuaikanPaddingFooterLaba();
            }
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
            btnLaporanInventaris.Click += (s, e) => Navigasi.BukaLaporanInventaris(this);
            btnPengguna.Click += (s, e) => Navigasi.BukaPengguna(this);
            btnLogAktivitas.Click += (s, e) => Navigasi.BukaLogAktivitas(this);
            btnGantiSandi.Click += (s, e) => Navigasi.BukaGantiKataSandi(this);
            btnKeluar.Click += (s, e) => Navigasi.KonfirmasiDanKeluar(this);
            btnSubTransaksi.Click += (s, e) => UbahSubJenisPenjualan("transaksi");
            btnSubLaba.Click += (s, e) => UbahSubJenisPenjualan("laba");
            btnFilterHariIni.Click += (s, e) => TerapkanTemplatePeriode(TemplatePeriode.HariIni);
            btnFilterBulanIni.Click += (s, e) => TerapkanTemplatePeriode(TemplatePeriode.BulanIni);
            btnFilterSemuaWaktu.Click += (s, e) => TerapkanTemplatePeriode(TemplatePeriode.SemuaWaktu);
            btnTerapkanTanggal.Click += (s, e) => TerapkanFilterManual();
            dtpMulai.ValueChanged += DtpTanggal_ValueChanged;
            dtpSelesai.ValueChanged += DtpTanggal_ValueChanged;
            gridLaba.ColumnHeaderMouseClick += GridLaba_ColumnHeaderMouseClick;

            dtpMulai.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; TerapkanFilterManual(); } };
            dtpSelesai.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; TerapkanFilterManual(); } };
        }

        private void PerbaruiTampilanTombolFilter()
        {
            AturGayaTombolFilter(btnFilterHariIni, templateAktif == TemplatePeriode.HariIni);
            AturGayaTombolFilter(btnFilterBulanIni, templateAktif == TemplatePeriode.BulanIni);
            AturGayaTombolFilter(btnFilterSemuaWaktu, templateAktif == TemplatePeriode.SemuaWaktu);
            AturGayaTombolFilter(btnTerapkanTanggal, tanggalManualBelumDiterapkan, teksTebalSaatNonaktif: true);
        }

        private static void AturGayaTombolFilter(Button tombol, bool aktif, bool teksTebalSaatNonaktif = false)
        {
            tombol.Cursor = Cursors.Hand;
            tombol.FlatStyle = FlatStyle.Flat;
            tombol.FlatAppearance.BorderColor = Color.FromArgb(209, 213, 219);
            if (aktif)
            {
                tombol.BackColor = UIHelper.WarnaKuning;
                tombol.ForeColor = UIHelper.WarnaTeksUtama;
                tombol.FlatAppearance.BorderSize = 0;
                tombol.FlatAppearance.MouseOverBackColor = UIHelper.WarnaKuningHover;
                tombol.Font = FontInter.Buat(9.5F, FontStyle.Bold);
            }
            else
            {
                tombol.BackColor = UIHelper.WarnaPutih;
                tombol.ForeColor = teksTebalSaatNonaktif ? Color.FromArgb(55, 65, 81) : Color.FromArgb(75, 85, 99);
                tombol.FlatAppearance.BorderSize = 1;
                tombol.FlatAppearance.MouseOverBackColor = UIHelper.WarnaKuningLembut;
                tombol.Font = FontInter.Buat(9.5F, teksTebalSaatNonaktif ? FontStyle.Bold : FontStyle.Regular);
            }
        }

        private void TerapkanTemplatePeriode(TemplatePeriode template)
        {
            DateTime hariIni = DateTime.Today;
            DateTime mulai;
            DateTime selesai;

            if (template == TemplatePeriode.HariIni)
            {
                mulai = hariIni;
                selesai = hariIni;
            }
            else if (template == TemplatePeriode.BulanIni)
            {
                mulai = new DateTime(hariIni.Year, hariIni.Month, 1);
                selesai = new DateTime(hariIni.Year, hariIni.Month, DateTime.DaysInMonth(hariIni.Year, hariIni.Month));
            }
            else if (template == TemplatePeriode.SemuaWaktu)
            {
                try
                {
                    semuaTransaksi = PenyimpananData.BacaTransaksi();
                }
                catch
                {
                }

                if (semuaTransaksi != null && semuaTransaksi.Count > 0)
                {
                    mulai = semuaTransaksi.Min(data => data.Tanggal).Date;
                    selesai = semuaTransaksi.Max(data => data.Tanggal).Date;
                }
                else
                {
                    mulai = hariIni;
                    selesai = hariIni;
                }
            }
            else
            {
                return;
            }

            sedangAturTanggalProgramatik = true;
            try
            {
                dtpMulai.Value = mulai;
                dtpSelesai.Value = selesai;
            }
            finally
            {
                sedangAturTanggalProgramatik = false;
            }

            templateAktif = template;
            tanggalManualBelumDiterapkan = false;
            PerbaruiTampilanTombolFilter();
            TerapkanLaporan();
        }

        private void DtpTanggal_ValueChanged(object? sender, EventArgs e)
        {
            if (sedangAturTanggalProgramatik) return;

            templateAktif = TemplatePeriode.Manual;
            tanggalManualBelumDiterapkan = true;
            PerbaruiTampilanTombolFilter();
        }

        private void TerapkanFilterManual()
        {
            if (dtpMulai.Value.Date > dtpSelesai.Value.Date)
            {
                MessageBox.Show("Tanggal mulai tidak boleh lebih besar daripada tanggal akhir.", "Peringatan", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            templateAktif = TemplatePeriode.Manual;
            tanggalManualBelumDiterapkan = false;
            PerbaruiTampilanTombolFilter();
            TerapkanLaporan();
        }

        public void MuatDataLaporan()
        {
            try
            {
                semuaTransaksi = PenyimpananData.BacaTransaksi();
                semuaDetail = PenyimpananData.BacaDetailTransaksi();
                TerapkanLaporan();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Gagal memuat data laporan: " + ex.Message, "Kesalahan", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void UbahSubJenisPenjualan(string subJenis)
        {
            subJenisPenjualan = subJenis;
            AturTombolSub(btnSubTransaksi, "Transaksi", subJenis == "transaksi", 110);
            AturTombolSub(btnSubLaba, "Laba", subJenis == "laba", 110);
            TerapkanLaporan();
        }

        private void TerapkanLaporan()
        {
            if (dtpMulai.Value.Date > dtpSelesai.Value.Date)
            {
                MessageBox.Show("Tanggal mulai tidak boleh lebih besar daripada tanggal akhir.", "Peringatan", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (tanggalManualBelumDiterapkan)
            {
                tanggalManualBelumDiterapkan = false;
                PerbaruiTampilanTombolFilter();
            }

            try
            {
                semuaTransaksi = PenyimpananData.BacaTransaksi();
                semuaDetail = PenyimpananData.BacaDetailTransaksi();
            }
            catch
            {
            }

            pnlKanan.SuspendLayout();
            try
            {
                AturTataLetakResponsif();

                if (subJenisPenjualan == "laba")
                {
                    TerapkanLaporanLaba();
                }
                else
                {
                    TerapkanLaporanPenjualan();
                }
            }
            finally
            {
                pnlKanan.ResumeLayout();
            }
        }

        private void TerapkanLaporanPenjualan()
        {
            lblJudul.Text = "Laporan Penjualan";
            lblCard1Judul.Text = "TOTAL PENDAPATAN";
            lblCard2Judul.Text = "JUMLAH TRANSAKSI";
            lblCard3Judul.Text = "ITEM TERJUAL";
            lblCard4Judul.Text = "RATA-RATA TRANSAKSI";

            DateTime mulai = dtpMulai.Value.Date;
            DateTime selesai = dtpSelesai.Value.Date.AddDays(1).AddTicks(-1);
            List<Transaksi> transaksi = semuaTransaksi.Where(data => data.Tanggal >= mulai && data.Tanggal <= selesai).ToList();
            HashSet<string> idTransaksi = transaksi.Select(data => data.Id).ToHashSet();
            List<DetailTransaksi> detail = semuaDetail.Where(data => idTransaksi.Contains(data.IdTransaksi)).ToList();
            int totalOmzet = transaksi.Sum(data => data.Total);
            int totalTransaksi = transaksi.Count;
            int totalItem = detail.Sum(data => data.Jumlah);
            int rataRata = totalTransaksi > 0 ? totalOmzet / totalTransaksi : 0;

            lblOmzetNilai.Text = "Rp " + totalOmzet.ToString("N0", BudayaIndonesia);
            lblOmzetNilai.ForeColor = Color.FromArgb(16, 149, 102);
            lblTrxNilai.Text = totalTransaksi.ToString("N0", BudayaIndonesia);
            lblTrxNilai.ForeColor = Color.FromArgb(31, 41, 55);
            lblItemTerjualNilai.Text = totalItem.ToString("N0", BudayaIndonesia);
            lblItemTerjualNilai.ForeColor = Color.FromArgb(31, 41, 55);
            lblRataNilai.Text = "Rp " + rataRata.ToString("N0", BudayaIndonesia);
            lblRataNilai.ForeColor = Color.FromArgb(31, 41, 55);

            PerbaruiKartuBarangTerlaris(detail);
            PerbaruiKartuPenjualanKasir(transaksi);

            AturKolomLaporan();
            gridLaporan.DataSource = transaksi.OrderByDescending(data => data.Tanggal).Select(data => new { Faktur = data.Id, Waktu = data.Tanggal.ToString("dd-MM-yyyy HH:mm:ss", CultureInfo.InvariantCulture), data.Kasir, Item = detail.Where(rincian => rincian.IdTransaksi == data.Id).Sum(rincian => rincian.Jumlah), Total = "Rp " + data.Total.ToString("N0", BudayaIndonesia) }).ToList();
        }

        private void PerbaruiKartuBarangTerlaris(List<DetailTransaksi> detail)
        {
            flpTerlaris.SuspendLayout();
            try
            {
                BersihkanKontrolFlow(flpTerlaris);

                var terlaris = detail
                    .GroupBy(data => new { data.KodeBarang, data.NamaBarang })
                    .Select(grup => new
                    {
                        grup.Key.KodeBarang,
                        grup.Key.NamaBarang,
                        Jumlah = grup.Sum(data => data.Jumlah)
                    })
                    .OrderByDescending(item => item.Jumlah)
                    .ThenBy(item => item.KodeBarang)
                    .Take(5)
                    .ToList();

                lblTerlarisKosong.Visible = terlaris.Count == 0;
                flpTerlaris.Visible = terlaris.Count > 0;

                for (int i = 0; i < terlaris.Count; i++)
                {
                    var data = terlaris[i];
                    var baris = new ItemBarangTerlaris();
                    baris.SetData(
                        i + 1,
                        data.NamaBarang,
                        data.KodeBarang,
                        data.Jumlah.ToString("N0", BudayaIndonesia) + " pcs",
                        i < terlaris.Count - 1);
                    flpTerlaris.Controls.Add(baris);
                }
            }
            finally
            {
                flpTerlaris.ResumeLayout();
            }

            SesuaikanLebarItemFlow(flpTerlaris);
        }

        private void PerbaruiKartuPenjualanKasir(List<Transaksi> transaksi)
        {
            flpKasir.SuspendLayout();
            try
            {
                BersihkanKontrolFlow(flpKasir);

                var perKasir = transaksi
                    .GroupBy(data => data.Kasir)
                    .Select(grup => new
                    {
                        Kasir = grup.Key,
                        Total = grup.Sum(data => data.Total)
                    })
                    .OrderByDescending(item => item.Total)
                    .ThenBy(item => item.Kasir)
                    .ToList();

                lblKasirKosong.Visible = perKasir.Count == 0;
                flpKasir.Visible = perKasir.Count > 0;

                for (int i = 0; i < perKasir.Count; i++)
                {
                    var data = perKasir[i];
                    var baris = new ItemPenjualanKasir();
                    baris.SetData(
                        data.Kasir,
                        "Rp " + data.Total.ToString("N0", BudayaIndonesia),
                        i < perKasir.Count - 1);
                    flpKasir.Controls.Add(baris);
                }
            }
            finally
            {
                flpKasir.ResumeLayout();
            }

            SesuaikanLebarItemFlow(flpKasir);
        }

        private static void BersihkanKontrolFlow(FlowLayoutPanel panel)
        {
            while (panel.Controls.Count > 0)
            {
                Control ctrl = panel.Controls[0];
                panel.Controls.RemoveAt(0);
                ctrl.Dispose();
            }
        }

        private static void SesuaikanLebarItemFlow(FlowLayoutPanel panel)
        {
            int lebarItem = Math.Max(120, panel.ClientSize.Width - 2);
            foreach (Control ctrl in panel.Controls)
            {
                ctrl.Width = lebarItem;
            }
        }

        private void TerapkanLaporanLaba()
        {
            lblJudul.Text = "Analisis Laba Penjualan";
            lblCard1Judul.Text = "TOTAL PENDAPATAN";
            lblCard2Judul.Text = "TOTAL MODAL";
            lblCard3Judul.Text = "LABA KOTOR";
            lblCard4Judul.Text = "MARGIN LABA";

            DateTime mulai = dtpMulai.Value.Date;
            DateTime selesai = dtpSelesai.Value.Date.AddDays(1).AddTicks(-1);

            List<Transaksi> transaksi = semuaTransaksi.Where(data => data.Tanggal >= mulai && data.Tanggal <= selesai).ToList();
            HashSet<string> idTransaksi = transaksi.Select(data => data.Id).ToHashSet();
            List<DetailTransaksi> detail = semuaDetail.Where(data => idTransaksi.Contains(data.IdTransaksi)).ToList();

            var rincianProduk = detail
                .GroupBy(d => new { d.KodeBarang, d.NamaBarang })
                .Select(g =>
                {
                    int terjual = g.Sum(x => x.Jumlah);
                    long pendapatan = g.Sum(x => (long)x.Harga * x.Jumlah);
                    long totalModal = g.Sum(x => (long)x.HargaBeli * x.Jumlah);
                    long labaKotor = pendapatan - totalModal;

                    return new ItemLabaProduk
                    {
                        Kode = g.Key.KodeBarang,
                        Nama = g.Key.NamaBarang,
                        Terjual = terjual.ToString("N0", BudayaIndonesia),
                        Pendapatan = "Rp " + pendapatan.ToString("N0", BudayaIndonesia),
                        TotalModal = "Rp " + totalModal.ToString("N0", BudayaIndonesia),
                        LabaKotor = "Rp " + labaKotor.ToString("N0", BudayaIndonesia),
                        RawTerjual = terjual,
                        RawPendapatan = pendapatan,
                        RawModal = totalModal,
                        RawLaba = labaKotor
                    };
                })
                .ToList();

            long totalPendapatan = rincianProduk.Sum(x => x.RawPendapatan);
            long totalModal = rincianProduk.Sum(x => x.RawModal);
            long totalLabaKotor = totalPendapatan - totalModal;
            int totalTerjual = rincianProduk.Sum(x => x.RawTerjual);

            // Update 4 KPI Cards
            lblOmzetNilai.Text = "Rp " + totalPendapatan.ToString("N0", BudayaIndonesia);
            lblOmzetNilai.ForeColor = Color.FromArgb(31, 41, 55);

            lblTrxNilai.Text = "Rp " + totalModal.ToString("N0", BudayaIndonesia);
            lblTrxNilai.ForeColor = Color.FromArgb(31, 41, 55);

            lblItemTerjualNilai.Text = "Rp " + totalLabaKotor.ToString("N0", BudayaIndonesia);
            lblItemTerjualNilai.ForeColor = Color.FromArgb(16, 149, 102); // Hijau untuk Laba Kotor

            if (totalPendapatan > 0)
            {
                double margin = ((double)totalLabaKotor / totalPendapatan) * 100.0;
                lblRataNilai.Text = margin.ToString("0.0", BudayaIndonesia) + "%";
            }
            else
            {
                lblRataNilai.Text = "0,0%";
            }
            lblRataNilai.ForeColor = Color.FromArgb(31, 41, 55);

            // Update Ringkasan Total Keseluruhan di Bawah DataGridView
            lblTotalTerjualNilai.Text = totalTerjual.ToString("N0", BudayaIndonesia);
            lblTotalPendapatanNilai.Text = "Rp " + totalPendapatan.ToString("N0", BudayaIndonesia);
            lblTotalModalNilai.Text = "Rp " + totalModal.ToString("N0", BudayaIndonesia);
            lblTotalLabaNilai.Text = "Rp " + totalLabaKotor.ToString("N0", BudayaIndonesia);

            daftarLabaSaatIni = rincianProduk;
            UrutkanDanTampilkanDataLaba();
        }

        private void GridLaba_ColumnHeaderMouseClick(object? sender, DataGridViewCellMouseEventArgs e)
        {
            if (e.ColumnIndex < 0 || e.ColumnIndex >= gridLaba.Columns.Count) return;
            if (daftarLabaSaatIni == null || daftarLabaSaatIni.Count == 0) return;

            var kolom = gridLaba.Columns[e.ColumnIndex];
            if (kolom == colLabaKotor)
            {
                if (kolomUrutLaba == "LabaKotor")
                    urutanSortLaba = (urutanSortLaba == SortOrder.Ascending) ? SortOrder.Descending : SortOrder.Ascending;
                else
                {
                    kolomUrutLaba = "LabaKotor";
                    urutanSortLaba = SortOrder.Descending;
                }
                UrutkanDanTampilkanDataLaba();
            }
            else if (kolom == colLabaPendapatan)
            {
                if (kolomUrutLaba == "Pendapatan")
                    urutanSortLaba = (urutanSortLaba == SortOrder.Ascending) ? SortOrder.Descending : SortOrder.Ascending;
                else
                {
                    kolomUrutLaba = "Pendapatan";
                    urutanSortLaba = SortOrder.Descending;
                }
                UrutkanDanTampilkanDataLaba();
            }
            else if (kolom == colLabaModal)
            {
                if (kolomUrutLaba == "TotalModal")
                    urutanSortLaba = (urutanSortLaba == SortOrder.Ascending) ? SortOrder.Descending : SortOrder.Ascending;
                else
                {
                    kolomUrutLaba = "TotalModal";
                    urutanSortLaba = SortOrder.Descending;
                }
                UrutkanDanTampilkanDataLaba();
            }
            else if (kolom == colLabaTerjual)
            {
                if (kolomUrutLaba == "Terjual")
                    urutanSortLaba = (urutanSortLaba == SortOrder.Ascending) ? SortOrder.Descending : SortOrder.Ascending;
                else
                {
                    kolomUrutLaba = "Terjual";
                    urutanSortLaba = SortOrder.Descending;
                }
                UrutkanDanTampilkanDataLaba();
            }
            else if (kolom == colLabaNama)
            {
                if (kolomUrutLaba == "Nama")
                    urutanSortLaba = (urutanSortLaba == SortOrder.Ascending) ? SortOrder.Descending : SortOrder.Ascending;
                else
                {
                    kolomUrutLaba = "Nama";
                    urutanSortLaba = SortOrder.Ascending;
                }
                UrutkanDanTampilkanDataLaba();
            }
            else if (kolom == colLabaKode)
            {
                if (kolomUrutLaba == "Kode")
                    urutanSortLaba = (urutanSortLaba == SortOrder.Ascending) ? SortOrder.Descending : SortOrder.Ascending;
                else
                {
                    kolomUrutLaba = "Kode";
                    urutanSortLaba = SortOrder.Ascending;
                }
                UrutkanDanTampilkanDataLaba();
            }
        }

        private void SesuaikanPaddingFooterLaba()
        {
            if (tlpTotalLaba == null || gridLaba == null) return;

            int lebarScrollbar = 0;
            foreach (Control ctrl in gridLaba.Controls)
            {
                if (ctrl is VScrollBar vsb && vsb.Visible)
                {
                    lebarScrollbar = vsb.Width;
                    break;
                }
            }

            tlpTotalLaba.Padding = new Padding(0, 0, lebarScrollbar, 0);
        }

        private void UrutkanDanTampilkanDataLaba()
        {
            if (daftarLabaSaatIni == null || daftarLabaSaatIni.Count == 0)
            {
                gridLaba.AutoGenerateColumns = false;
                gridLaba.DataSource = null;
                SesuaikanPaddingFooterLaba();
                return;
            }

            IEnumerable<ItemLabaProduk> terurut;
            switch (kolomUrutLaba)
            {
                case "LabaKotor":
                    terurut = (urutanSortLaba == SortOrder.Ascending)
                        ? daftarLabaSaatIni.OrderBy(x => x.RawLaba).ThenBy(x => x.Kode)
                        : daftarLabaSaatIni.OrderByDescending(x => x.RawLaba).ThenBy(x => x.Kode);
                    break;
                case "Pendapatan":
                    terurut = (urutanSortLaba == SortOrder.Ascending)
                        ? daftarLabaSaatIni.OrderBy(x => x.RawPendapatan)
                        : daftarLabaSaatIni.OrderByDescending(x => x.RawPendapatan);
                    break;
                case "TotalModal":
                    terurut = (urutanSortLaba == SortOrder.Ascending)
                        ? daftarLabaSaatIni.OrderBy(x => x.RawModal)
                        : daftarLabaSaatIni.OrderByDescending(x => x.RawModal);
                    break;
                case "Terjual":
                    terurut = (urutanSortLaba == SortOrder.Ascending)
                        ? daftarLabaSaatIni.OrderBy(x => x.RawTerjual)
                        : daftarLabaSaatIni.OrderByDescending(x => x.RawTerjual);
                    break;
                case "Nama":
                    terurut = (urutanSortLaba == SortOrder.Ascending)
                        ? daftarLabaSaatIni.OrderBy(x => x.Nama)
                        : daftarLabaSaatIni.OrderByDescending(x => x.Nama);
                    break;
                case "Kode":
                    terurut = (urutanSortLaba == SortOrder.Ascending)
                        ? daftarLabaSaatIni.OrderBy(x => x.Kode)
                        : daftarLabaSaatIni.OrderByDescending(x => x.Kode);
                    break;
                default:
                    terurut = daftarLabaSaatIni.OrderByDescending(x => x.RawLaba);
                    break;
            }

            daftarLabaSaatIni = terurut.ToList();
            gridLaba.AutoGenerateColumns = false;
            gridLaba.DataSource = null;
            gridLaba.DataSource = daftarLabaSaatIni;

            foreach (DataGridViewColumn col in gridLaba.Columns)
            {
                AturSortGlyph(col, SortOrder.None);
            }

            if (kolomUrutLaba == "LabaKotor") AturSortGlyph(colLabaKotor, urutanSortLaba);
            else if (kolomUrutLaba == "Pendapatan") AturSortGlyph(colLabaPendapatan, urutanSortLaba);
            else if (kolomUrutLaba == "TotalModal") AturSortGlyph(colLabaModal, urutanSortLaba);
            else if (kolomUrutLaba == "Terjual") AturSortGlyph(colLabaTerjual, urutanSortLaba);
            else if (kolomUrutLaba == "Nama") AturSortGlyph(colLabaNama, urutanSortLaba);
            else if (kolomUrutLaba == "Kode") AturSortGlyph(colLabaKode, urutanSortLaba);

            SesuaikanPaddingFooterLaba();
        }

        private void AturSortGlyph(DataGridViewColumn? kolom, SortOrder arah)
        {
            if (kolom != null && kolom.DataGridView == gridLaba && kolom.HeaderCell != null && kolom.HeaderCell.DataGridView == gridLaba)
            {
                kolom.HeaderCell.SortGlyphDirection = arah;
            }
        }

        private void AturKolomLaporan()
        {
            gridLaporan.DataSource = null;
            gridLaporan.Columns.Clear();
            gridLaporan.AutoGenerateColumns = true;
        }
    }
}
