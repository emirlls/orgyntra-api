using System;
using System.Linq;
using Orgyntra.Entities.SurveyResults;
using Shouldly;
using Xunit;

namespace Orgyntra.DomainServices.Insights;

public class ThemeRulesTests
{
    private static readonly Guid First = Guid.NewGuid();

    private static SurveyComment Comment(Guid question, string text = "Çok toplantı var.")
        => new(Guid.NewGuid(), Guid.NewGuid(), question, text);

    [Fact]
    public void Three_answers_count_as_three_people_only_on_one_question()
    {
        ThemeRules.ComeFromEnoughPeople([Comment(First), Comment(First), Comment(First)]).ShouldBeTrue();
        ThemeRules.ComeFromEnoughPeople([Comment(First), Comment(First), Comment(Guid.NewGuid()), Comment(Guid.NewGuid())]).ShouldBeFalse();
        ThemeRules.ComeFromEnoughPeople([]).ShouldBeFalse();
    }

    [Theory]
    [InlineData("Destek eksikliği\nDestek yetersiz bulunuyor.", true)]
    [InlineData("Yönetim\nÇalışanlar Destek ile konuşmak istiyor.", false)]
    [InlineData("Yönetim\nÇalışanlar Zeynep'in tutumundan söz ediyor.", false)]
    [InlineData("Yönetim\nZeynep çok çalışıyor.", false)]
    [InlineData("İletişim\nÇalışanlar İK ekibine ulaşamıyor.", true)]
    [InlineData("Yönetim\nAyrıntı ik@ornek.com adresinde.", false)]
    public void A_theme_names_nobody(string text, bool isClean)
        => ThemeRules.NamesNobody(text, ["Zeynep", "Destek"]).ShouldBe(isClean);

    [Fact]
    public void What_is_sent_to_the_model_is_limited_and_still_comes_from_enough_people()
    {
        var comments = Enumerable.Range(0, 60).Select(_ => Comment(Guid.NewGuid(), new string('a', 100)))
            .Concat([Comment(First), Comment(First), Comment(First)]).ToList();

        ThemeRules.Choose(comments, 40, 100_000).Count.ShouldBe(40);
        var few = ThemeRules.Choose(comments, 40, 500);
        few.Sum(c => c.Text.Length).ShouldBeLessThanOrEqualTo(500);
        ThemeRules.ComeFromEnoughPeople(few).ShouldBeTrue();
    }
}
