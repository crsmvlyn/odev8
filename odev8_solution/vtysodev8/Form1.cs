using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Data.SqlClient;
using System.Transactions;
using System.IO;

namespace vtysodev8
{
    public partial class Form1 : Form
    {
        dbSinavOgrenciEntities db = new dbSinavOgrenciEntities();

        public class OgrenciOzetDTO
        {
            public int? ToplamDers { get; set; }
            public int? GecenDers { get; set; }
            public int? KalanDers { get; set; }

            // Zaten decimaldi, sorun yok
            public decimal? GenelOrt { get; set; }

            // DÜZELTME: SQL'den Decimal geliyor, o yüzden int? yerine decimal? yapıyoruz
            public decimal? EnYuksekNot { get; set; }
            public decimal? EnDusukNot { get; set; }
        }
        public Form1()
        {
            InitializeComponent();
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            Listele();

            // 2. İstenmeyen sütunları kodla gizliyoruz
            // Not: Buradaki string ifadeler ("OgrenciFoto") veritabanındaki/Modeldeki sütun adıyla birebir aynı olmalı.
            dataGridView1.Columns["OgrenciFoto"].Visible = false;

            
        }

        private void button1_Click(object sender, EventArgs e)
        {
            // Entity Framework Yöntemi
            var dersler = db.TBLDERSLER.ToList();
            dataGridView1.DataSource = dersler;
        }

        private void btnADOlistele_Click(object sender, EventArgs e)
        {
            // ADO.NET Yöntemi (Eski usül, SQL komutlarıyla)

            // 1. Bağlantı Adresi (Connection String)
            // NOT: "Data Source" kısmına kendi SQL Server adını yazmalısın (Genelde . veya localhost yeterlidir)
            SqlConnection baglanti = new SqlConnection("Data Source=(localdb)\\MSSQLLocalDB;Initial Catalog=dbSinavOgrenci;Integrated Security=True");

            // 2. SQL Komutu
            SqlCommand komut = new SqlCommand("Select * From TBLDERSLER", baglanti);

            // 3. Köprü (Adapter) - Veriyi çekip hafızaya taşır
            SqlDataAdapter da = new SqlDataAdapter(komut);

            // 4. Tablo (DataTable) - RAM'deki sanal tablo
            DataTable dt = new DataTable();
            da.Fill(dt); // Veriyi doldur

            // 5. Gösterme
            dataGridView1.DataSource = dt;
        }

        
        private void btnNotListele_Click(object sender, EventArgs e)
        {
            // Soru 6, 7 ve 11'in Birleşimi
            // TBLNOTLAR tablosuna gidiyoruz ama DERSID yerine Ders Adını,
            // OGRENCIID yerine Öğrenci Adını getiriyoruz.

            var degerler = db.TBLNOTLAR.Select(x => new
            {
                NotID = x.NOTID,
                // Soru 7: Navigation Property ile Ders Adını çekme
                DersAdi = x.TBLDERSLER.DERSAD,

                // Navigation Property ile Öğrenci Adını çekme
                OgrenciAdi = x.TBLOGRENCI.OgrenciAd,
                OgrenciSoyadi = x.TBLOGRENCI.OgrenciSoyad,

                Sınav1 = x.SINAV1,
                Sınav2 = x.SINAV2,
                Sınav3 = x.SINAV3,
                Ortalama = x.ORTALAMA,

                // Soru 11: Durum bilgisi (Geçti/Kaldı gibi düşünülebilir veya direkt değer)
                Durum = x.DURUM == true ? "Geçti" : "Kaldı"
            }).ToList();

            dataGridView1.DataSource = degerler;
        }

        private void btnAdSoyad_Click(object sender, EventArgs e)
        {
            // Select bloğu içinde string birleştirme yapıyoruz
            var liste = db.TBLOGRENCI.Select(x => new
            {
                OgrenciID = x.OgrenciID,
                // Ad ve Soyadı araya boşluk koyarak birleştiriyoruz
                AdSoyad = x.OgrenciAd + " " + x.OgrenciSoyad,
                Kulup = x.KulupID  // Şimdilik ID kalsın, aşağıda Kulüp adını çekeceğiz
            }).ToList();

            dataGridView1.DataSource = liste;
        }

        private void btnKulupDurum_Click(object sender, EventArgs e)
        {
            // Öğrencileri listelerken Kulüp tablosuna "zıplıyoruz"
            var ogrenciler = db.TBLOGRENCI.Select(x => new
            {
                Ad = x.OgrenciAd,
                Soyad = x.OgrenciSoyad,
                // Dikkat: Eğer öğrencinin kulübü yoksa (NULL ise) hata vermez, boş gelir.
                KulupAdi = x.TBLKULUPLER.KULUPAD
            }).ToList();

            dataGridView1.DataSource = ogrenciler;
        }

        private void txtOgrenciID_TextChanged(object sender, EventArgs e)
        {

        }

        private void btnOgrenciNotuBul_Click(object sender, EventArgs e)
        {
            // Önce TextBox boş mu kontrol edelim (Hata yakalama kuralı)
            if (string.IsNullOrEmpty(txtOgrenciID.Text))
            {
                MessageBox.Show("Lütfen bir Öğrenci ID giriniz!", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            int id = int.Parse(txtOgrenciID.Text);

            // YÖNTEM: TBLOGRENCI tablosundan öğrenciyi bulup, onun ilişkili olduğu NOTLAR tablosuna gidiyoruz.
            // Where sorgusu ile ID'yi filtreliyoruz.

            var notlar = db.TBLNOTLAR.Where(x => x.OGRENCI == id).Select(y => new
            {
                DersAdi = y.TBLDERSLER.DERSAD,
                Sınav1 = y.SINAV1,
                Sınav2 = y.SINAV2,
                Sınav3 = y.SINAV3,
                Ortalama = y.ORTALAMA,
                Durum = y.DURUM == true ? "Geçti" : "Kaldı"
            }).ToList();

            dataGridView1.DataSource = notlar;
        }

        // Listeyi yenilemek için yardımcı metot (DRY - Don't Repeat Yourself)
        void Listele()
        {
            // Sadece ihtiyacımız olan sütunları çekiyoruz (Anonymous Type)
            var veriler = db.TBLOGRENCI.Select(x => new
            {
                x.OgrenciID,
                x.OgrenciAd,
                x.OgrenciSoyad,
                Kulup = x.TBLKULUPLER.KULUPAD,
                // İlişkili tablodan ad çekme

                x.OgrenciFoto
            }).ToList();

            dataGridView1.DataSource = veriler;
        }
        private void textBox1_TextChanged(object sender, EventArgs e)
        {

        }

        private void btnEkle_Click(object sender, EventArgs e)
        {
            // 1. GÜVENLİK KONTROLÜ: Ad veya Soyad boş mu?
            // (Fotoğraf yolu zorunlu değilse buraya eklemeyebilirsin, ama genelde istenir)
            if (string.IsNullOrEmpty(txtOgrenciAd.Text) || string.IsNullOrEmpty(txtOgrenciSoyad.Text))
            {
                MessageBox.Show("Lütfen öğrenci Adı ve Soyadını eksiksiz giriniz!",
                                "Eksik Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return; // İşlemi burada kes, aşağıya inme.
            }
                // 1. Yeni nesne oluştur (Entity)
                TBLOGRENCI t = new TBLOGRENCI();

            // 2. Verileri TextBox'lardan al
            t.OgrenciAd = txtOgrenciAd.Text;
            t.OgrenciSoyad = txtOgrenciSoyad.Text;
            t.OgrenciFoto = txtFotoYol.Text;
            // Not: Normalde ComboBox'ın SelectedValue'su alınır ama şimdilik manuel ID girelim:
            // t.KulupID = int.Parse(cmbKulup.SelectedValue.ToString()); yerine:
            // t.KulupID = 1; // Şimdilik 1 numaralı kulüp olsun veya txtKulupId.Text'ten alabilirsin.

            // 3. Ekleme ve Kaydetme
            db.TBLOGRENCI.Add(t);
            db.SaveChanges(); // SQL'e "Insert" komutunu gönderen an

            MessageBox.Show("Öğrenci Sisteme Eklendi!");

            // Soru 14: Otomatik güncelleme
            Listele();
        }

        private void txtxOgrenciSoyad_TextChanged(object sender, EventArgs e)
        {

        }

        private void btnSil_Click(object sender, EventArgs e)
        {

            // 1. GÜVENLİK KAPISI: Kutu boş mu?
            if (string.IsNullOrEmpty(txtOgrenciID.Text))
            {
                MessageBox.Show("Lütfen silinecek öğrencinin ID numarasını giriniz!", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return; // İşlemi burada kes, aşağıya inme.
            }

            int id = int.Parse(txtOgrenciID.Text);

            // Önce o ID'li öğrenciyi buluyoruz
            var silinecekOgrenci = db.TBLOGRENCI.Find(id);

            if (silinecekOgrenci == null)
            {
                MessageBox.Show("Bu ID'ye sahip öğrenci bulunamadı!");
                return;
            }

            // Entity State burada Deleted konumuna geçer
            db.TBLOGRENCI.Remove(silinecekOgrenci);
            db.SaveChanges();

            MessageBox.Show("Öğrenci Silindi");
            Listele();
        }

        private void btnGuncelle_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(txtOgrenciID.Text))
            {
                MessageBox.Show("Lütfen bir ID giriniz!");
                return;
            }

            int id = int.Parse(txtOgrenciID.Text);

            // Soru 17: Var olup olmadığını kontrol etme
            var ogrenci = db.TBLOGRENCI.Find(id);

            if (ogrenci == null)
            {
                MessageBox.Show("Güncellenecek öğrenci bulunamadı!");
                return;
            }

            // Verileri değiştiriyoruz
            ogrenci.OgrenciAd = txtOgrenciAd.Text;
            ogrenci.OgrenciSoyad = txtOgrenciSoyad.Text;
            ogrenci.OgrenciFoto = txtFotoYol.Text;

            // Veritabanına yansıt
            db.SaveChanges();

            MessageBox.Show("Bilgiler Güncellendi");
            Listele();
        }

        private void txtOgrenciAd_TextChanged(object sender, EventArgs e)
        {
            // Kullanıcı her harfe bastığında burası çalışır.
            string aranan = txtOgrenciAd.Text;

            // Contains = SQL'deki LIKE '%aranan%' komutudur.
            var degerler = db.TBLOGRENCI
                             .Where(x => x.OgrenciAd.Contains(aranan))
                             .ToList();

            dataGridView1.DataSource = degerler;
        }
        // Soru 20: Ada göre ARTAN (A'dan Z'ye)
        private void btnSiralaArtan_Click(object sender, EventArgs e)
        {
            var liste = db.TBLOGRENCI.OrderBy(x => x.OgrenciAd).ToList();
            dataGridView1.DataSource = liste;
        }
        // Soru 21: Soyada göre AZALAN (Z'den A'ya)
        private void btnSiralaAzalan_Click(object sender, EventArgs e)
        {
            var liste = db.TBLOGRENCI.OrderByDescending(x => x.OgrenciSoyad).ToList();
            dataGridView1.DataSource = liste;
        }

        void LinqSorgulariTest()
        {
            // Soru 22: İlk 3 Kayıt (Take)
            var ilkUc = db.TBLOGRENCI.Take(3).ToList();
            dataGridView1.DataSource = ilkUc;

            // Soru 23: ID'ye göre getir (Where)
            int id = int.Parse(txtOgrenciID.Text);
            var ogrenci = db.TBLOGRENCI.Where(x => x.OgrenciID == id).ToList(); // Listeye çevirip grid'e basarız
            dataGridView1.DataSource = ogrenci;

            // Soru 24: Adı "A" ile başlayanlar
            var aIleBaslayan = db.TBLOGRENCI.Where(x => x.OgrenciAd.StartsWith("A")).ToList();
            dataGridView1.DataSource = aIleBaslayan;

            // Soru 25: Adı "n" ile bitenler
            var nIleBiten = db.TBLOGRENCI.Where(x => x.OgrenciAd.EndsWith("n")).ToList();
            dataGridView1.DataSource = nIleBiten;
        }

        private void btnBul_Click(object sender, EventArgs e)
        {

        }

        private void button1_Click_1(object sender, EventArgs e)
        {
            // Listeden sadece baştaki 3 kişiyi getirir
            var veriler = db.TBLOGRENCI.Take(3).Select(x => new
            {
                x.OgrenciAd,
                x.OgrenciSoyad,
                Kulup = x.TBLKULUPLER.KULUPAD
            }).ToList();

            dataGridView1.DataSource = veriler;
        }

        private void btnIdGetir_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(txtOgrenciID.Text))
            {
                MessageBox.Show("Lütfen bir ID giriniz!");
                return;
            }

            int id = int.Parse(txtOgrenciID.Text);

            // Tek bir kayıt dönecek olsa bile Grid'e basmak için ToList() ile liste formatında çekiyoruz
            var ogrenci = db.TBLOGRENCI
                            .Where(x => x.OgrenciID == id)
                            .Select(x => new
                            {
                                x.OgrenciAd,
                                x.OgrenciSoyad
                            })
                            .ToList();

            dataGridView1.DataSource = ogrenci;
        }

        private void btnABaslayan_Click(object sender, EventArgs e)
        {
            var liste = db.TBLOGRENCI
                  .Where(x => x.OgrenciAd.StartsWith("A"))
                  .Select(x => new { x.OgrenciAd, x.OgrenciSoyad }) // Anonim tip
                  .ToList();

            dataGridView1.DataSource = liste;
        }

        private void btnNBiten_Click(object sender, EventArgs e)
        {
            var liste = db.TBLOGRENCI
                  .Where(x => x.OgrenciAd.EndsWith("n"))
                  .Select(x => new { x.OgrenciAd, x.OgrenciSoyad })
                  .ToList();

            dataGridView1.DataSource = liste;
        }

        private void btnHesapla_Click(object sender, EventArgs e)
        {
            // Soru 26: Toplam Öğrenci Sayısı (Count)
            int toplamOgrenci = db.TBLOGRENCI.Count();

            // Soru 27: Sınav 1 Toplam Puanı (Sum)
            // Not: Tabloda null değer varsa hata verebilir, o yüzden (int?) nullable mantığıyla çekmek güvenlidir.
            int? toplamSinav1 = db.TBLNOTLAR.Sum(x => x.SINAV1);

            // Soru 28: Sınav 1 Ortalaması (Average)
            double? ortalamaSinav1 = db.TBLNOTLAR.Average(x => x.SINAV1);

            // Soru 29: En Yüksek Sınav 1 Notu (Max)
            int? enYuksek = db.TBLNOTLAR.Max(x => x.SINAV1);

            // Soru 30: En Düşük Sınav 1 Notu (Min)
            int? enDusuk = db.TBLNOTLAR.Min(x => x.SINAV1);

            // Sonuçları Ekrana Yazdıralım
            string mesaj = $"Toplam Öğrenci: {toplamOgrenci}\n" +
                           $"Sınav 1 Toplam: {toplamSinav1}\n" +
                           $"Sınav 1 Ortalama: {ortalamaSinav1:0.00}\n" + // Virgülden sonra 2 hane
                           $"En Yüksek Not: {enYuksek}\n" +
                           $"En Düşük Not: {enDusuk}";

            MessageBox.Show(mesaj, "İstatistik Tablosu", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void btnDurumAnaliz_Click(object sender, EventArgs e)
        {
            // Anonim tip oluştururken ternary if ( ? : ) yapısı kullanıyoruz.
            var liste = db.TBLNOTLAR.Select(x => new
            {
                // Öğrenci Adı ve Soyadını birleştiriyoruz
                Ogrenci = x.TBLOGRENCI.OgrenciAd + " " + x.TBLOGRENCI.OgrenciSoyad,

                Ortalama = x.ORTALAMA,

                // DURUM true ise "GEÇTİ", değilse "KALDI" yazdırıyoruz
                // Not: DURUM null gelebileceği için == true kontrolü en güvenlisidir.
                DurumMetni = x.DURUM == true ? "GEÇTİ" : "KALDI"
            }).ToList();

            dataGridView1.DataSource = liste;
        }

        private void btnGecenler_Click(object sender, EventArgs e)
        {
            // Sadece Durumu TRUE olanları filtrele (Where)
            var gecenler = db.TBLNOTLAR
                             .Where(x => x.DURUM == true)
                             .Select(x => new
                             {
                                 Ogrenci = x.TBLOGRENCI.OgrenciAd,
                                 Ders = x.TBLDERSLER.DERSAD, // Hangi dersten geçtiği
                                 Ortalama = x.ORTALAMA,
                                 Durum = "BAŞARILI" // Sabit metin
                             })
                             .ToList();

            dataGridView1.DataSource = gecenler;
            MessageBox.Show($"Tebrikler! Toplam {gecenler.Count} dersten geçilmiş.");
        }

        private void btnKalanlar_Click(object sender, EventArgs e)
        {
            // Sadece Durumu FALSE olanları filtrele
            var kalanlar = db.TBLNOTLAR
                             .Where(x => x.DURUM == false)
                             .Select(x => new
                             {
                                 Ogrenci = x.TBLOGRENCI.OgrenciAd,
                                 Ders = x.TBLDERSLER.DERSAD, // Hangi dersten kaldığı
                                 Ortalama = x.ORTALAMA,
                                 Durum = "BAŞARISIZ"
                             })
                             .ToList();

            dataGridView1.DataSource = kalanlar;

            // Kullanıcı dostu bir uyarı :)
            if (kalanlar.Count > 0)
            {
                MessageBox.Show($"Maalesef {kalanlar.Count} dersten kalınmış.");
            }
        }

        private void btnSpEkle_Click(object sender, EventArgs e)
        {
            // 1. TÜM KUTULAR DOLU MU KONTROLÜ
            if (string.IsNullOrEmpty(txtOgrenciID.Text) ||
                string.IsNullOrEmpty(txtS1.Text) ||
                string.IsNullOrEmpty(txtS2.Text) ||
                string.IsNullOrEmpty(txtS3.Text))
            {
                MessageBox.Show("Lütfen Öğrenci ID ve 3 Sınav notunu da eksiksiz giriniz!", "Eksik Veri", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                int ogrId = int.Parse(txtOgrenciID.Text);
                // Ders ID'yi combobox'tan veya textbox'tan alabilirsin. Şimdilik 1 diyelim.
                int dersId = 1;
                int s1 = int.Parse(txtS1.Text);
                int s2 = int.Parse(txtS2.Text);
                int s3 = int.Parse(txtS3.Text);

                // SP Çağırma
                db.sp_NotEkleKontrollu(ogrId, dersId, s1, s2, s3);

                MessageBox.Show("Not başarıyla eklendi, hesaplamalar veritabanında yapıldı.");
                Listele(); // Grid'i yenile
            }
            catch (System.Data.Entity.Core.EntityCommandExecutionException ex)
            {
                // SQL'den RAISERROR ile gelen hatayı burada yakalarız.
                // Asıl hata InnerException içindedir.
                if (ex.InnerException != null)
                {
                    MessageBox.Show("HATA: " + ex.InnerException.Message, "Veritabanı Uyarısı", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Genel Hata: " + ex.Message);
            }
        }

        private void label6_Click(object sender, EventArgs e)
        {

        }

        private void btnOgrenciRapor_Click(object sender, EventArgs e)
        {

            // GÜVENLİK: Kutu boş mu?
            if (string.IsNullOrEmpty(txtOgrenciID.Text))
            {
                MessageBox.Show("Lütfen raporunu görmek istediğiniz Öğrenci ID'sini giriniz!", "Eksik Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return; // Kodu durdur
            }
            int id = int.Parse(txtOgrenciID.Text);

            // SP sonucu otomatik olarak bir liste döndürür
            var rapor = db.sp_OgrenciDetayGetir(id).ToList();

            dataGridView1.DataSource = rapor;
        }

        private void txtDersAnaliz_Click(object sender, EventArgs e)
        {
            // 1. GÜVENLİK KONTROLÜ
            if (string.IsNullOrEmpty(txtDersID.Text))
            {
                MessageBox.Show("Lütfen analizini yapmak istediğiniz DERS ID'sini giriniz!", "Eksik Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                int dersId = int.Parse(txtDersID.Text);

                // 2. Raporu Çek
                var analizListesi = db.sp_DersBasariRaporu(dersId).ToList();

                if (analizListesi.Count > 0)
                {
                    // Listeden ilk (ve tek) satırı alıyoruz
                    var rapor = analizListesi[0];

                    // 3. RAPOR METNİNİ HAZIRLA (Verileri çekip string içine gömüyoruz)
                    string mesaj = $"--- DERS ANALİZ RAPORU (Ders ID: {dersId}) ---\n\n" +
                                   $" Toplam Öğrenci: {rapor.ToplamOgrenci}\n" +
                                   $" Geçen Sayısı: {rapor.GecenSayisi}\n" +
                                   $" Kalan Sayısı: {rapor.KalanSayisi}\n" +
                                   $" Başarı Yüzdesi: %{rapor.BasariYuzdesi}\n" +
                                   $" En Yüksek Ort: {rapor.EnYuksekOrtalama}\n" +
                                   $" Şampiyon Öğrenci: {rapor.SampiyonOgrenci}";

                    // 4. Ekrana Bas
                    MessageBox.Show(mesaj, "Ders Başarı Analizi", MessageBoxButtons.OK, MessageBoxIcon.Information);

                    // İstersen yine de tabloya yansıtabilirsin:
                    dataGridView1.DataSource = analizListesi;
                }
                else
                {
                    MessageBox.Show("Bu ID'ye ait not verisi bulunamadı.", "Veri Yok", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Hata: " + ex.Message);
            }
        }

        private void btnTopluSil_Click(object sender, EventArgs e)
        {
            // Şimdilik txtKulupID diye bir kutun yoksa, txtOgrenciID kutusunu Kulüp ID girmek için kullanabiliriz.
            // Kullanıcıya bunu söyleyelim.

            if (string.IsNullOrEmpty(txtOgrenciID.Text))
            {
                MessageBox.Show("Lütfen notları silinecek KULÜP ID'sini (Öğrenci ID kutusuna) giriniz.", "Kulüp ID Eksik", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // ID'si 1 olan kulüpteki öğrencilerin notlarını siler
            int kulupId = 1;

            // SP geriye bir "sonuç kümesi" olarak int döndürdüğü için FirstOrDefault kullanırız
            var silinenAdet = db.sp_KulupOgrenciSil(kulupId).FirstOrDefault();

            MessageBox.Show($"İşlem Tamamlandı.\nSilinen Kayıt Sayısı: {silinenAdet}");
        }

        private void btnSpGuncelle_Click(object sender, EventArgs e)
        {
            // GÜVENLİK: Not ID ve Notlar girilmiş mi?
            // Not: Formunda txtNotID isminde bir kutu olduğunu varsayıyorum.
            if (string.IsNullOrEmpty(txtNotID.Text) ||
                string.IsNullOrEmpty(txtS1.Text))
            {
                MessageBox.Show("Lütfen güncellenecek NOT ID'sini ve yeni notları giriniz.\nNot: Öğrenci ID değil, Not ID girmelisiniz!", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            try
            {
                int notId = int.Parse(txtNotID.Text);
                int s1 = int.Parse(txtS1.Text);
                int s2 = int.Parse(txtS2.Text);
                int s3 = int.Parse(txtS3.Text);

                db.sp_NotGuncelle(notId, s1, s2, s3);

                MessageBox.Show("Not başarıyla güncellendi.");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Hata: " + ex.Message);
            }
        }

        private void btnGenelBasari_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(txtOgrenciID.Text)) return;
            int id = int.Parse(txtOgrenciID.Text);

            // Scalar fonksiyonu SQL cümlesi olarak çağırıyoruz
            var puan = db.Database.SqlQuery<decimal?>("SELECT dbo.fn_GenelBasariPuani(@p0)", id).FirstOrDefault();

            MessageBox.Show($"Öğrencinin Genel Ortalaması: {puan}");
        }

        private void btnNotListesi_Click(object sender, EventArgs e)
        {
            // 1. GÜVENLİK: Kutu boş mu?
            if (string.IsNullOrEmpty(txtDersID.Text))
            {
                MessageBox.Show("Lütfen not listesini görmek istediğiniz DERS ID'sini giriniz!",
                                "Eksik Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                int dersId = int.Parse(txtDersID.Text);

                // Not: Eğer db.fn_DersNotListesi metodunu göremiyorsan, 
                // Model Browser'dan "Function Import" yapman gerekir.
                var liste = db.fn_DersNotListesi(dersId).ToList();

                if (liste.Count > 0)
                {
                    dataGridView1.DataSource = liste;
                }
                else
                {
                    MessageBox.Show("Bu derse ait not kaydı bulunamadı.", "Veri Yok", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    dataGridView1.DataSource = null; // Tabloyu temizle
                }
            }
            catch (FormatException)
            {
                MessageBox.Show("Lütfen geçerli bir sayısal Ders ID giriniz!", "Format Hatası", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Hata: " + ex.Message);
            }
        }

        private void btnOzelFiltre_Click(object sender, EventArgs e)
        {
            // 1. GÜVENLİK: Ders ID girilmiş mi?
            if (string.IsNullOrEmpty(txtDersID.Text))
            {
                MessageBox.Show("Filtreleme yapmak için en azından DERS ID girilmelidir!",
                                "Eksik Parametre", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                // Parametreleri hazırlıyoruz
                int dersId = int.Parse(txtDersID.Text);
                decimal minOrt = 50;  // Örnek: Ortalaması 50 ile
                decimal maxOrt = 100; // 100 arasında olanlar
                bool durum = true;    // Ve Durumu "Geçti" olanlar

                // TVF Çağırıyoruz
                var sonuc = db.fn_OzelFiltre(minOrt, maxOrt, dersId, durum).ToList();

                if (sonuc.Count > 0)
                {
                    dataGridView1.DataSource = sonuc;
                    MessageBox.Show($"{sonuc.Count} adet kayıt bulundu.", "Filtre Sonucu", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                else
                {
                    MessageBox.Show("Bu kriterlere uygun kayıt bulunamadı.", "Sonuç Yok", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    dataGridView1.DataSource = null;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Hata: " + ex.Message);
            }
        }

        private void btnKulupBasariRaporu_Click(object sender, EventArgs e)
        {
            // Parametre yok ama veritabanı bağlantı hatasına karşı try-catch koymak profesyonelcedir.
            try
            {
                var rapor = db.fn_KulupBasariRaporu().ToList();

                if (rapor.Count > 0)
                {
                    dataGridView1.DataSource = rapor;
                    MessageBox.Show("Kulüp başarı oranları listelendi.", "Dashboard", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                else
                {
                    MessageBox.Show("Görüntülenecek kulüp verisi yok.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Veriler çekilirken hata oluştu: " + ex.Message);
            }
        }

        private void btnZayifOgrenciler_Click(object sender, EventArgs e)
        {
            try
            {
                var zayiflar = db.fn_ZayifOgrenciler().ToList();

                if (zayiflar.Count > 0)
                {
                    dataGridView1.DataSource = zayiflar;
                    MessageBox.Show($"Dikkat! Sınıf ortalamasının %20 altında kalan {zayiflar.Count} öğrenci var.",
                                    "Risk Raporu", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
                else
                {
                    dataGridView1.DataSource = null;
                    MessageBox.Show("Harika! Risk grubunda öğrenci bulunmuyor.", "Durum İyi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Hata: " + ex.Message);
            }
        }

        private void btnOgrenciOzetDTO_Click(object sender, EventArgs e)
        {
            // 1. GÜVENLİK: ID girilmiş mi?
            if (string.IsNullOrEmpty(txtOgrenciID.Text))
            {
                MessageBox.Show("Lütfen özetini çıkarmak istediğiniz ÖĞRENCİ ID'sini giriniz!",
                                "Eksik Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                int id = int.Parse(txtOgrenciID.Text);

                // SQL Function'ı DTO sınıfına map ediyoruz
                var istatistik = db.Database.SqlQuery<OgrenciOzetDTO>("SELECT * FROM dbo.fn_OgrenciNotOzet(@p0)", id).ToList();

                if (istatistik.Count > 0 && istatistik[0].ToplamDers > 0)
                {
                    dataGridView1.DataSource = istatistik;
                    MessageBox.Show("Öğrenci istatistikleri DTO üzerinden çekildi.", "Başarılı", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                else
                {
                    MessageBox.Show("Bu öğrenciye ait herhangi bir not kaydı bulunamadı.", "Veri Yok", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    dataGridView1.DataSource = null;
                }
            }
            catch (FormatException)
            {
                MessageBox.Show("ID alanı sadece sayısal değer olabilir!", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Beklenmedik bir hata oluştu: " + ex.Message);
            }
        }

        private void btnTransEkle_Click(object sender, EventArgs e)
        {
            // 1. GÜVENLİK KONTROLÜ (Validation)
            // Ad veya Soyad kutusu boşsa işlemi en başında durduruyoruz.
            if (string.IsNullOrEmpty(txtOgrenciAd.Text) || string.IsNullOrEmpty(txtOgrenciSoyad.Text))
            {
                MessageBox.Show("Lütfen öğrenci Ad ve Soyad bilgilerini eksiksiz giriniz!",
                                "Eksik Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return; // Kod buradan aşağıya inmez, işlem iptal olur.
            }

            // EF Transaction Başlatılıyor
            using (var transaction = db.Database.BeginTransaction())
            {
                try
                {
                    // ADIM 1: Yeni Öğrenci Ekle
                    TBLOGRENCI t = new TBLOGRENCI();
                    t.OgrenciAd = txtOgrenciAd.Text;
                    t.OgrenciSoyad = txtOgrenciSoyad.Text;

                    db.TBLOGRENCI.Add(t);
                    db.SaveChanges(); // Veritabanına gider, ID oluşur ama henüz "ONAYLANMAZ" (Pending)

                    // ADIM 2: Bu yeni öğrenciye otomatik olarak 3 dersin not kaydını aç
                    // (Veritabanında 1, 2 ve 3 ID'li derslerin olduğunu varsayıyoruz)
                    int[] dersIdleri = { 1, 2, 3 };

                    foreach (var dId in dersIdleri)
                    {
                        TBLNOTLAR notKaydi = new TBLNOTLAR();
                        notKaydi.OGRENCI = t.OgrenciID; // Yeni oluşan ID'yi burada kullanıyoruz
                        notKaydi.DERS = dId;
                        notKaydi.SINAV1 = 0; // Başlangıç notu
                        notKaydi.DURUM = false;

                        db.TBLNOTLAR.Add(notKaydi);
                    }

                    db.SaveChanges(); // Notları da gönder

                    // ADIM 3: Her şey hatasız çalıştıysa Kalıcı Olarak Kaydet
                    transaction.Commit();

                    MessageBox.Show($"İşlem Başarılı! \nÖğrenci ID: {t.OgrenciID} oluşturuldu.\nBu öğrenciye ait 3 adet boş not kartı açıldı.");

                    // Listeyi yenile ki görelim
                    // Listele(); 
                }
                catch (Exception ex)
                {
                    // Eğer not eklerken vs. bir hata olursa, İLK ADIMDA EKLEDİĞİMİZ ÖĞRENCİYİ DE SİL (Geri Al)
                    transaction.Rollback();
                    MessageBox.Show("Bir hata oluştuğu için işlem tamamen iptal edildi.\nKimse kaydedilmedi.\nHata: " + ex.Message);
                }
            }
        }

        private void btnTransScope_Click(object sender, EventArgs e)
        {
            // TransactionScope: Toplu işlem güvenlik çemberi
            using (TransactionScope scope = new TransactionScope())
            {
                try
                {
                    // Veritabanından rastgele/ilk 10 öğrenciyi çek
                    var ogrenciler = db.TBLOGRENCI.Take(10).ToList();

                    if (ogrenciler.Count == 0)
                    {
                        MessageBox.Show("Listede hiç öğrenci yok!");
                        return;
                    }

                    string degisenler = ""; // Rapor için metin

                    foreach (var ogr in ogrenciler)
                    {
                        // Eski ismini saklayalım
                        string eskiIsim = ogr.OgrenciAd;

                        // İsmin sonuna ekleme yapıyoruz
                        ogr.OgrenciAd = eskiIsim + " - Güncel";

                        // Rapora ekle
                        degisenler += $"{eskiIsim} -> {ogr.OgrenciAd}\n";
                    }

                    db.SaveChanges(); // Veritabanına yansıt

                    // İşlemi onayla (Bu satır çalışmazsa hepsi geri alınır)
                    scope.Complete();

                    MessageBox.Show("Aşağıdaki 10 kişinin ismi topluca değiştirildi:\n\n" + degisenler,
                                    "Transaction Başarılı", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    // scope.Complete() çalışmadığı için otomatik Rollback olur.
                    MessageBox.Show("Hata oluştu! Hiçbir kayıt güncellenmedi. Sistem eski haline döndü.\nHata: " + ex.Message);
                }
            }
        }

        private void btnSPTrans_Click(object sender, EventArgs e)
        {
            // 1. GÜVENLİK KONTROLÜ
            if (string.IsNullOrEmpty(txtOgrenciID.Text))
            {
                MessageBox.Show("Lütfen silme işlemi için ÖĞRENCİ ID bilgisini giriniz!",
                                "Eksik Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
        }

        private void txtFotoYol_TextChanged(object sender, EventArgs e)
        {

        }

        private void btnDosyaGuncelle_Click(object sender, EventArgs e)
        {
            // 1. GÜVENLİK KONTROLÜ (İki kutu da dolu olmalı)
            if (string.IsNullOrEmpty(txtOgrenciID.Text) || string.IsNullOrEmpty(txtFotoYol.Text))
            {
                MessageBox.Show("Lütfen ÖĞRENCİ ID ve FOTOĞRAF YOLU kutularını doldurunuz!\n\nÖrnek Yol: C:\\Resimler\\ali.jpg",
                                "Eksik Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            using (var trans = db.Database.BeginTransaction())
            {
                try
                {
                    int id = int.Parse(txtOgrenciID.Text);
                    string dosyaYolu = txtFotoYol.Text;

                    // ADIM 1: Veritabanı İşlemi (Fotoğraf yolunu güncelle)
                    var ogrenci = db.TBLOGRENCI.Find(id);
                    if (ogrenci == null)
                    {
                        MessageBox.Show("Bu ID'ye sahip öğrenci bulunamadı.");
                        return;
                    }

                    // Veriyi değiştir ve kaydet (Henüz Commit olmadı!)
                    ogrenci.OgrenciFoto = dosyaYolu;
                    db.SaveChanges();

                    // ADIM 2: Dış Dünya Kontrolü (Dosya gerçekten var mı?)
                    if (!File.Exists(dosyaYolu))
                    {
                        // Dosya yoksa, veritabanını da bozmamak için hata fırlatıyoruz
                        throw new FileNotFoundException("Belirtilen dosya bilgisayarınızda bulunamadı!");
                    }

                    // Dosya da varsa her şey tamamdır.
                    trans.Commit();
                    MessageBox.Show("Fotoğraf yolu veritabanına işlendi ve dosyanın varlığı doğrulandı.",
                                    "Güncelleme Başarılı", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (FileNotFoundException ex)
                {
                    // Dosya yoksa buraya düşer ve Rollback yapar
                    trans.Rollback();
                    MessageBox.Show("DOSYA BULUNAMADI!\nVeritabanı işlemi iptal edildi.\n\nHata: " + ex.Message,
                                    "Rollback Yapıldı", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                catch (FormatException)
                {
                    MessageBox.Show("ID alanı sadece sayı olabilir.", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                catch (Exception ex)
                {
                    trans.Rollback();
                    MessageBox.Show("Genel Hata: " + ex.Message);
                }
            }
        }
    }
    
}
