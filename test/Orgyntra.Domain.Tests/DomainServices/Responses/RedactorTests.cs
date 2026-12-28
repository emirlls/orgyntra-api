using Shouldly;
using Xunit;

namespace Orgyntra.DomainServices.Responses;

public class RedactorTests
{
    private static readonly string[] Names = ["Mehmet", "Işıl", "Çağrı", "Güven", "Can", "Öztürk", "Ayşe", "Su"];

    [Theory]
    [InlineData("Mehmet Öztürk toplantıda bağırıyor", "[isim] [isim] toplantıda bağırıyor")]
    [InlineData("mehmet bey", "[isim] bey")]
    [InlineData("Ayşe'nin ekibi, Can’a sorun", "[isim] ekibi, [isim] sorun")]
    [InlineData("ayseye ve mehmetten", "[isim] ve [isim]")]
    [InlineData("IŞIL, ışıl, isil, Isil", "[isim], [isim], [isim], [isim]")]
    [InlineData("ÇAĞRI geç kalıyor", "[isim] geç kalıyor")]
    public void Names_are_taken_out_however_they_are_written(string text, string expected) => Redactor.Redact(text, Names).ShouldBe(expected);

    [Theory]
    [InlineData("Yönetime güven azaldı, can sıkıcı.")]
    [InlineData("Ofiste su yok ve çağrı merkezi yoğun.")]
    [InlineData("Canlı yayın, Cana yakın değil ama mehmetçik")]
    [InlineData("2024-2025 zammı 15.000 TL oldu, saat 09:30-18:30.")]
    public void Ordinary_words_and_numbers_stay(string text) => Redactor.Redact(text, Names).ShouldBe(text);

    [Theory]
    [InlineData("bana ali.veli@sirket.com.tr yazın", "bana [e-posta] yazın")]
    [InlineData("0532 123 45 67 numaram", "[numara] numaram")]
    [InlineData("+90 (532) 123-45-67", "[numara]")]
    [InlineData("kimlik 12345678901.", "kimlik [numara].")]
    [InlineData("TR33 0006 1005 1978 6457 8413 26 hesabı", "[iban] hesabı")]
    [InlineData("bkz. https://site.com/a?b=1 ve www.ornek.org", "bkz. [bağlantı] ve [bağlantı]")]
    [InlineData("ornek.com.tr/kisi sayfası", "[bağlantı] sayfası")]
    [InlineData("slackte @ali_veli yazdı", "slackte [kullanıcı] yazdı")]
    public void Contact_details_are_taken_out(string text, string expected) => Redactor.Redact(text, Names).ShouldBe(expected);

    [Fact]
    public void The_longest_answer_is_read_quickly()
    {
        var text = string.Concat(System.Linq.Enumerable.Repeat("a.1-", 250));
        var watch = System.Diagnostics.Stopwatch.StartNew();
        Redactor.Redact(text, Names);
        watch.ElapsedMilliseconds.ShouldBeLessThan(500);
    }
}
