using System.Collections.Generic;
using System.Linq;
using Orgyntra.Entities.Surveys;
using Orgyntra.Enums.Surveys;

namespace Orgyntra.DomainServices.Surveys;

/// <summary>The ready-made question set; a company can change it before publishing.</summary>
public static class CompanyPulseTemplate
{
    public static IReadOnlyList<NewQuestion> Questions(bool turkish) => All
        .Select(q => new NewQuestion(q.Kind, q.Topic, turkish ? q.Turkish : q.English, q.Kind != QuestionKind.Text, [])).ToList();

    private static readonly (QuestionKind Kind, SurveyTopic? Topic, string Turkish, string English)[] All =
    [
        (QuestionKind.Scale, SurveyTopic.Direction, "Şirketin nereye gittiği hakkında yeterince bilgilendiriliyorum.", "I am well informed about where the company is heading."),
        (QuestionKind.Scale, SurveyTopic.Management, "Yönetim çalışanların görüşlerini dikkate alıyor.", "Management takes employees' views into account."),
        (QuestionKind.Scale, SurveyTopic.Culture, "Burada düşüncemi çekinmeden söyleyebiliyorum.", "I can say what I think here without fear."),
        (QuestionKind.Scale, SurveyTopic.Compensation, "Yaptığım işin karşılığını alıyorum.", "I am paid fairly for the work I do."),
        (QuestionKind.Scale, SurveyTopic.WorkLifeBalance, "İşim özel hayatıma yeterince zaman bırakıyor.", "My job leaves me enough time for my private life."),
        (QuestionKind.Scale, SurveyTopic.Career, "Kariyerimi geliştirmek için yeterli fırsatım var.", "I have enough opportunities to develop my career."),
        (QuestionKind.Scale, SurveyTopic.JobSecurity, "İşimin güvende olduğunu hissediyorum.", "I feel that my job is secure."),
        (QuestionKind.Scale, SurveyTopic.Workload, "İş yüküm sürdürülebilir seviyede.", "My workload is sustainable."),
        (QuestionKind.Scale, SurveyTopic.Teamwork, "Ekipler birbirine destek oluyor.", "Teams support each other."),
        (QuestionKind.Scale, SurveyTopic.Tools, "İşimi iyi yapmak için gereken araçlara sahibim.", "I have the tools I need to do my job well."),
        (QuestionKind.YesNo, SurveyTopic.Engagement, "Bu şirketi çalışmak için bir arkadaşınıza önerir misiniz?", "Would you recommend this company to a friend as a place to work?"),
        (QuestionKind.Text, null, "Şirkette en memnun olduğunuz konular neler?", "What are you most satisfied with in the company?"),
        (QuestionKind.Text, null, "İlk olarak neyin değişmesini isterdiniz?", "What would you like to see changed first?")
    ];
}
