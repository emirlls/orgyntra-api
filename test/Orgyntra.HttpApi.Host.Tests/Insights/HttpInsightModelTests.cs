using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Orgyntra.DomainServices.Insights;
using Orgyntra.Enums.Insights;
using Orgyntra.Enums.Surveys;
using Shouldly;
using Xunit;

namespace Orgyntra.Insights;

public class HttpInsightModelTests
{
    private sealed class Service(HttpStatusCode status, string answer) : HttpMessageHandler
    {
        public List<string> Bodies { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Bodies.Add(request.Content is null ? "" : await request.Content.ReadAsStringAsync(cancellationToken));
            return new HttpResponseMessage(status) { Content = new StringContent(answer, null, "application/json") };
        }
    }

    private static HttpInsightModel Model(Service service) => new(new HttpClient(service) { BaseAddress = new Uri("http://ai") });

    [Fact]
    public async Task Topics_are_read()
        => (await Model(new Service(HttpStatusCode.OK, """{"topics":[{"topic":"WorkLifeBalance","sentiment":"Positive"}]}""")).ClassifyAsync("x"))
            .ShouldBe([new TopicMention(SurveyTopic.WorkLifeBalance, Sentiment.Positive)]);

    [Fact]
    public async Task Comments_are_numbered_and_the_evidence_is_given_back_as_places()
    {
        var service = new Service(HttpStatusCode.OK, """{"theme":{"title":"B","summary":"Ö","commentIds":["c3","c1","c9"]},"rejection":null}""");
        var draft = await Model(service).WriteThemeAsync(SurveyTopic.Tools, Sentiment.Negative, ["a", "b", "c"]);
        draft!.Evidence.ShouldBe([2, 0, -1]);
        service.Bodies[0].ShouldBe(
            """{"topic":"Tools","sentiment":"Negative","comments":[{"id":"c1","text":"a"},{"id":"c2","text":"b"},{"id":"c3","text":"c"}]}""");
    }

    [Fact]
    public async Task A_rejected_theme_is_none_and_an_error_is_an_error()
    {
        (await Model(new Service(HttpStatusCode.OK, """{"theme":null,"rejection":"copied"}"""))
            .WriteThemeAsync(SurveyTopic.Tools, Sentiment.Negative, ["a"])).ShouldBeNull();
        await Should.ThrowAsync<HttpRequestException>(() => Model(new Service(HttpStatusCode.ServiceUnavailable, "{}")).ClassifyAsync("x"));
    }
}
