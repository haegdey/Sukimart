using System.Drawing.Drawing2D;
using System.Drawing.Printing;
using System.Globalization;

namespace Sukimart
{
    public partial class FormStruk : Form
    {
        private static readonly CultureInfo BudayaIndonesia = new CultureInfo("id-ID");
        private static readonly Color WarnaTeks = Color.FromArgb(31, 41, 55);
        private static readonly Color WarnaTeksRedup = Color.FromArgb(107, 114, 128);
        private static readonly Color WarnaGaris = Color.FromArgb(209, 213, 219);
        private const int LebarKertasCetak = 228; // 58mm dalam satuan 1/100 inci
        private const int MarginHorizontalCetak = 6; // ~1,5mm kanan & dasar kiri
        private const int OffsetHorizontalCetak = 8; // ~2mm geser ke kanan
        private const int MarginVertikalCetak = 10; // ~2,5mm atas & bawah

        private readonly Transaksi transaksi;
        private readonly List<DetailTransaksi> rincian;
        private readonly int tinggiGridAwal;
        private readonly int tinggiPanelStrukAwal;
        private readonly int tinggiFormAwal;
        private readonly int posisiBtnTutupAwal;
        private readonly int posisiBtnCetakAwal;
        private readonly (Control Kontrol, int TopAwal)[] kontrolBawahGrid;

        public FormStruk(Transaksi transaksi, List<DetailTransaksi> rincian, bool transaksiBaru = true)
        {
            this.transaksi = transaksi;
            this.rincian = rincian;
            InitializeComponent();
            UIHelper.InisialisasiForm(this);

            tinggiGridAwal = gridRincian.Height;
            tinggiPanelStrukAwal = pnlStruk.Height;
            tinggiFormAwal = ClientSize.Height;
            posisiBtnTutupAwal = btnTutup.Top;
            posisiBtnCetakAwal = btnCetak.Top;
            kontrolBawahGrid = new (Control, int)[]
            {
                (garis3, garis3.Top),
                (lblTotalJudul, lblTotalJudul.Top),
                (lblTotal, lblTotal.Top),
                (lblTunaiJudul, lblTunaiJudul.Top),
                (lblTunai, lblTunai.Top),
                (lblKembalianJudul, lblKembalianJudul.Top),
                (lblKembalian, lblKembalian.Top),
                (garis4, garis4.Top),
                (lblTerimaKasih, lblTerimaKasih.Top)
            };

            if (!transaksiBaru)
            {
                lblJudul.Text = "Struk Transaksi";
            }

            Paint += (s, e) =>
            {
                using Pen pena = new Pen(UIHelper.WarnaGarisTepi);
                e.Graphics.DrawRectangle(pena, 0, 0, ClientSize.Width - 1, ClientSize.Height - 1);
            };
            btnTutup.Click += (s, e) => Close();
            btnCetak.Click += (s, e) => CetakStruk();
            gridRincian.SelectionChanged += (s, e) => gridRincian.ClearSelection();
            Shown += (s, e) =>
            {
                SesuaikanTinggiForm();
                gridRincian.ClearSelection();
                btnTutup.Focus();
            };

            IsiStruk();
        }

        private void IsiStruk()
        {
            lblFaktur.Text = transaksi.Id;
            lblTanggal.Text = transaksi.Tanggal.ToString("dd-MM-yyyy HH:mm:ss", CultureInfo.InvariantCulture);
            lblKasir.Text = transaksi.Kasir;
            lblTotal.Text = "Rp " + transaksi.Total.ToString("N0", BudayaIndonesia);
            lblTunai.Text = "Rp " + transaksi.Bayar.ToString("N0", BudayaIndonesia);
            lblKembalian.Text = "Rp " + transaksi.Kembalian.ToString("N0", BudayaIndonesia);

            gridRincian.AutoGenerateColumns = false;
            gridRincian.DataSource = rincian.Select(item => new
            {
                Barang = item.NamaBarang + Environment.NewLine + $"{item.Jumlah} x Rp {item.HargaSatuan.ToString("N0", BudayaIndonesia)}",
                Subtotal = "Rp " + item.Subtotal.ToString("N0", BudayaIndonesia)
            }).ToList();

            SesuaikanTinggiForm();
        }

        private void SesuaikanTinggiForm()
        {
            if (gridRincian.Rows.Count > 0)
            {
                gridRincian.AutoResizeRows(DataGridViewAutoSizeRowsMode.AllCells);
            }

            int tinggiHeader = gridRincian.ColumnHeadersVisible ? gridRincian.ColumnHeadersHeight : 0;
            int tinggiBaris = 0;
            foreach (DataGridViewRow baris in gridRincian.Rows)
            {
                if (baris.Visible)
                {
                    tinggiBaris += baris.Height;
                }
            }

            int tinggiIdealGrid = Math.Max(tinggiHeader + 24, tinggiHeader + tinggiBaris + 2);

            Rectangle areaKerja = Screen.FromControl(Owner ?? (Control)this).WorkingArea;
            int tinggiNonGrid = tinggiFormAwal - tinggiGridAwal;
            int tinggiMaksForm = Math.Max(tinggiNonGrid + tinggiHeader + 40, areaKerja.Height - 32);
            int tinggiMaksGrid = tinggiMaksForm - tinggiNonGrid;

            bool perluScroll = tinggiIdealGrid > tinggiMaksGrid;
            int tinggiGridBaru = perluScroll ? tinggiMaksGrid : tinggiIdealGrid;

            gridRincian.ScrollBars = perluScroll ? ScrollBars.Vertical : ScrollBars.None;

            int delta = tinggiGridBaru - tinggiGridAwal;
            gridRincian.Height = tinggiGridBaru;

            foreach (var (kontrol, topAwal) in kontrolBawahGrid)
            {
                kontrol.Top = topAwal + delta;
            }

            pnlStruk.Height = tinggiPanelStrukAwal + delta;
            btnTutup.Top = posisiBtnTutupAwal + delta;
            btnCetak.Top = posisiBtnCetakAwal + delta;
            ClientSize = new Size(ClientSize.Width, tinggiFormAwal + delta);

            Left = areaKerja.Left + Math.Max(0, (areaKerja.Width - Width) / 2);
            Top = areaKerja.Top + Math.Max(0, (areaKerja.Height - Height) / 2);
            Invalidate();
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.Enter || keyData == Keys.Escape)
            {
                Close();
                return true;
            }
            if (keyData == (Keys.Control | Keys.P))
            {
                CetakStruk();
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        private void CetakStruk()
        {
            string tahap = "menyiapkan dokumen cetak";
            try
            {
                using PrintDocument dokumen = new PrintDocument();
                dokumen.DocumentName = "Struk " + transaksi.Id;

                tahap = "menampilkan dialog printer";
                using PrintDialog dialog = new PrintDialog();
                dialog.Document = dokumen;
                dialog.UseEXDialog = true;
                if (dialog.ShowDialog(this) != DialogResult.OK)
                {
                    return;
                }

                tahap = "mengukur tinggi halaman struk";
                RectangleF areaCetak = dokumen.DefaultPageSettings.PrintableArea;
                int lebarMaksCetak = LebarKertasCetak;
                if (areaCetak.Width > 0 && areaCetak.Width < LebarKertasCetak)
                {
                    lebarMaksCetak = (int)Math.Floor(areaCetak.Width);
                }
                int marginKiriCetak = MarginHorizontalCetak + OffsetHorizontalCetak;
                int lebarIsi = Math.Max(120, lebarMaksCetak - marginKiriCetak - MarginHorizontalCetak);

                float tinggiIsi;
                using (Graphics ukur = dokumen.PrinterSettings.CreateMeasurementGraphics())
                {
                    tinggiIsi = GambarStruk(ukur, 0, 0, lebarIsi, true, true);
                }

                tahap = "mengatur ukuran kertas dan mencetak halaman";
                int tinggiKertas = (int)Math.Ceiling(tinggiIsi) + MarginVertikalCetak * 2;
                dokumen.DefaultPageSettings.PaperSize = new PaperSize("Struk 58mm", LebarKertasCetak, tinggiKertas);
                dokumen.DefaultPageSettings.Margins = new Margins(marginKiriCetak, MarginHorizontalCetak, MarginVertikalCetak, MarginVertikalCetak);
                dokumen.PrintPage += (s, e) =>
                {
                    float kiri = e.MarginBounds.Left;
                    float lebarTersedia = e.MarginBounds.Width;
                    if (e.PageSettings.PrintableArea.Width > 0)
                    {
                        kiri = Math.Max(kiri, e.PageSettings.PrintableArea.Left);
                        float kanan = Math.Min(e.MarginBounds.Right, e.PageSettings.PrintableArea.Right);
                        if (kanan > kiri)
                        {
                            lebarTersedia = kanan - kiri;
                        }
                    }

                    float lebar = Math.Max(1, Math.Min(lebarIsi, lebarTersedia));
                    GambarStruk(e.Graphics!, kiri, e.MarginBounds.Top, lebar, true, false);
                    e.HasMorePages = false;
                };
                dokumen.Print();
            }
            catch (Exception ex)
            {
                string detailTambahan = ex.InnerException != null
                    ? $"\nDetail: {ex.InnerException.Message}"
                    : "";
                MessageBox.Show(
                    $"Gagal mencetak struk saat {tahap}.\n\nPenyebab ({ex.GetType().Name}): {ex.Message}{detailTambahan}",
                    "Kesalahan",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private float GambarStruk(Graphics g, float kiri, float atas, float lebar, bool cetak, bool ukurSaja)
        {
            Color teks = cetak ? Color.Black : WarnaTeks;
            Color redup = cetak ? Color.Black : WarnaTeksRedup;
            float y = atas;

            // FontInter.Buat mengembalikan instance Font ter-cache milik FontInter; jangan di-dispose di sini.
            Font fontNamaToko = FontInter.Buat(12F, FontStyle.Bold);
            Font fontKecil = FontInter.Buat(7.5F);
            Font fontIsi = FontInter.Buat(8.5F);
            Font fontTotal = FontInter.Buat(10F, FontStyle.Bold);

            using StringFormat tengah = new StringFormat { Alignment = StringAlignment.Center };
            using StringFormat kanan = new StringFormat { Alignment = StringAlignment.Far };
            using StringFormat potong = new StringFormat(StringFormatFlags.NoWrap) { Trimming = StringTrimming.EllipsisCharacter };

            void Tulis(string isi, Font font, Color warna, StringFormat format, float tambahan = 3)
            {
                float tinggi = font.GetHeight(g);
                if (!ukurSaja)
                {
                    using SolidBrush kuas = new SolidBrush(warna);
                    g.DrawString(isi, font, kuas, new RectangleF(kiri, y, lebar, tinggi), format);
                }
                y += tinggi + tambahan;
            }

            void TulisBungkus(string isi, Font font, Color warna, float tambahan = 2)
            {
                float tinggi = (float)Math.Ceiling(g.MeasureString(isi, font, new SizeF(Math.Max(1F, lebar), float.MaxValue)).Height);
                if (!ukurSaja)
                {
                    using SolidBrush kuas = new SolidBrush(warna);
                    g.DrawString(isi, font, kuas, new RectangleF(kiri, y, lebar, tinggi));
                }
                y += tinggi + tambahan;
            }

            void Baris(string label, string nilai, Font font, Color warnaLabel, float tambahan = 3)
            {
                float tinggi = font.GetHeight(g);
                if (!ukurSaja)
                {
                    float lebarNilai = Math.Min(lebar * 0.6F, (float)Math.Ceiling(g.MeasureString(nilai, font).Width) + 2F);
                    float lebarLabel = Math.Max(1F, lebar - lebarNilai - 4F);
                    using SolidBrush kuasLabel = new SolidBrush(warnaLabel);
                    using SolidBrush kuasNilai = new SolidBrush(teks);
                    g.DrawString(label, font, kuasLabel, new RectangleF(kiri, y, lebarLabel, tinggi), potong);
                    g.DrawString(nilai, font, kuasNilai, new RectangleF(kiri + lebar - lebarNilai, y, lebarNilai, tinggi), kanan);
                }
                y += tinggi + tambahan;
            }

            void Garis()
            {
                y += 4;
                if (!ukurSaja)
                {
                    using Pen pena = new Pen(cetak ? Color.Black : WarnaGaris) { DashStyle = DashStyle.Dash };
                    g.DrawLine(pena, kiri, y, kiri + lebar, y);
                }
                y += 8;
            }

            Tulis("SUKIMART", fontNamaToko, teks, tengah, 8);
            Garis();

            Baris("No. Faktur", transaksi.Id, fontKecil, redup);
            Baris("Tanggal", transaksi.Tanggal.ToString("dd-MM-yyyy HH:mm:ss", CultureInfo.InvariantCulture), fontKecil, redup);
            Baris("Kasir", transaksi.Kasir, fontKecil, redup, 0);
            Garis();

            foreach (DetailTransaksi item in rincian)
            {
                TulisBungkus(item.NamaBarang, fontIsi, teks, 2);
                Baris($"{item.Jumlah} x Rp {item.HargaSatuan.ToString("N0", BudayaIndonesia)}", "Rp " + item.Subtotal.ToString("N0", BudayaIndonesia), fontKecil, redup, 8);
            }
            y -= 4;
            Garis();

            Baris("Total", "Rp " + transaksi.Total.ToString("N0", BudayaIndonesia), fontTotal, teks, 6);
            Baris("Tunai", "Rp " + transaksi.Bayar.ToString("N0", BudayaIndonesia), fontIsi, redup);
            Baris("Kembalian", "Rp " + transaksi.Kembalian.ToString("N0", BudayaIndonesia), fontIsi, redup, 0);
            Garis();

            Tulis("Terima kasih telah berbelanja", fontKecil, redup, tengah, 0);

            return y - atas;
        }
    }
}
