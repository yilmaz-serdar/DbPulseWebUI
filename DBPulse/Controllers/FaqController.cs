using DBPulse.Models.Faq;
using Microsoft.AspNetCore.Mvc;

namespace DBPulse.Controllers;

public class FaqController : Controller
{
    [HttpGet]
    public IActionResult Index()
    {
        var items = new List<FaqItem>
        {
            new()
            {
                Category = "Genel",
                Question = "DB Pulse nedir?",
                Answer = "DB Pulse, Oracle veritabanlarındaki obje ve şemaların ne kadar kullanıldığını v$sql verileri üzerinden analiz eden bir platformdur. Kullanım yoğunluğunu grafik ve özet kartlarla gösterir, yeni çalışan sorguları tespit eder."
            },
            new()
            {
                Category = "Genel",
                Question = "Uygulamaya nasıl giriş yaparım?",
                Answer = "Giriş ekranında sicil numaranızı ve şifrenizi girmeniz yeterlidir. Oturumunuz kapandığında tekrar giriş sayfasına yönlendirilirsiniz; sağ üstteki \"Çıkış\" butonu ile oturumu istediğiniz zaman kapatabilirsiniz."
            },
            new()
            {
                Category = "Genel",
                Question = "Veriler hangi periyotla gösteriliyor?",
                Answer = "Obje ve şema analizlerinde kullanım adetleri 20 dakikalık periyotlar hâlinde toplanır. Grafikte her nokta bir 20 dakikalık dilimi temsil eder."
            },
            new()
            {
                Category = "Obje Analizi",
                Question = "Obje Analizi sayfasında ne yapabilirim?",
                Answer = "Bir database, şema ve obje (tablo, view vb.) seçip tarih aralığı belirlediğinizde, o objenin SELECT, INSERT, UPDATE ve DELETE işlemleriyle ne kadar kullanıldığını zamana göre grafik üzerinde görebilirsiniz."
            },
            new()
            {
                Category = "Obje Analizi",
                Question = "En fazla kaç günlük analiz yapabilirim?",
                Answer = "Obje Analizi ve Şema Analizi sayfalarında seçilebilecek en geniş tarih aralığı 7 gündür. Başlangıç tarihi bitiş tarihinden sonra olamaz."
            },
            new()
            {
                Category = "Obje Analizi",
                Question = "Analiz sonucunu Excel'e nasıl aktarırım?",
                Answer = "Obje Analizi sonucu ekrana geldikten sonra \"Excel'e Aktar\" butonuna basın. İndirilen dosyada ALL, SELECT, INSERT ve UPDATE için ayrı sayfalar bulunur; her satırda TARİH, SAAT ve ADET bilgisi yer alır."
            },
            new()
            {
                Category = "Şema Analizi",
                Question = "Şema Analizi, Obje Analizi'nden nasıl ayrılır?",
                Answer = "Şema Analizi tek bir obje yerine seçtiğiniz şemadaki tüm objelerin toplam kullanımını gösterir. DML tipini (ALL, SELECT, INSERT, UPDATE, DELETE) seçerek yalnızca ilgilendiğiniz işlem türüne odaklanabilirsiniz."
            },
            new()
            {
                Category = "Şema Analizi",
                Question = "Özet kartlarında hangi bilgiler yer alıyor?",
                Answer = "Toplam işlem adedi, günlük ortalama, ortalamaya göre en yoğun ve en sakin saat, en yoğun gün ve 20 dakikalık anlık zirve gösterilir. Altındaki gün bazında dağılım bölümü günleri birbiriyle karşılaştırır."
            },
            new()
            {
                Category = "Şema Analizi",
                Question = "Şema listesi boş geliyor, ne yapmalıyım?",
                Answer = "Seçtiğiniz database için tanımlı şema bulunmuyorsa ekranda uyarı gösterilir. Farklı bir database seçerek tekrar deneyebilirsiniz."
            },
            new()
            {
                Category = "SQL Dedektör",
                Question = "SQL Dedektör ne işe yarar?",
                Answer = "Seçtiğiniz tarih aralığında veritabanında ilk defa çalışmış sorguları listeler. Database, şema ve tarih aralığı zorunludur; Object, DML Type ve SQL ID alanlarıyla sonucu daraltabilirsiniz."
            },
            new()
            {
                Category = "SQL Dedektör",
                Question = "Bir sorgunun detaylarını nasıl görürüm?",
                Answer = "Listedeki satırın detay butonuna tıkladığınızda SQL detay penceresi açılır. Burada STAT (performans istatistikleri), EXPLAIN PLAN, QUERY (formatlanmış SQL metni), PLAN (plan hash değerleri) ve MACHINE (sorguyu çalıştıran makineler) sekmeleri bulunur."
            },
            new()
            {
                Category = "SQL Dedektör",
                Question = "Sorgu metnini kopyalayabilir miyim?",
                Answer = "Evet. SQL detay penceresindeki QUERY sekmesinde yer alan \"Kopyala\" butonu ile formatlanmış SQL metnini panoya kopyalayabilirsiniz."
            },
            new()
            {
                Category = "Kullanım İpuçları",
                Question = "Database, şema ve obje listelerinde nasıl arama yaparım?",
                Answer = "Açılır listeler aranabilir yapıdadır. Listeyi açıp aradığınız ismin bir kısmını yazdığınızda seçenekler anında filtrelenir; bu sayede çok sayıda obje içinde hızlıca seçim yapabilirsiniz."
            },
            new()
            {
                Category = "Kullanım İpuçları",
                Question = "Şema veya obje listesi neden pasif görünüyor?",
                Answer = "Listeler birbirine bağlıdır: önce database, sonra şema, ardından obje seçilir. Bir üst seçim yapılmadan alt liste aktif olmaz; üst seçimi değiştirdiğinizde alt listeler yeniden yüklenir."
            }
        };

        return View(items);
    }
}
