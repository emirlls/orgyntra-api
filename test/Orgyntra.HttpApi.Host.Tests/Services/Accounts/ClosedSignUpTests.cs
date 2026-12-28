using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using Orgyntra.Constants;
using Orgyntra.Infrastructure;
using Shouldly;
using Xunit;

namespace Orgyntra.Services.Accounts;

public class ClosedSignUpTests(ClosedSignUpApiFactory api) : IClassFixture<ClosedSignUpApiFactory>
{
    [Fact]
    public async Task Nobody_opens_a_company_while_sign_up_is_closed()
    {
        var status = await api.CreateClient().GetFromJsonAsync<JsonElement>("/api/app/sign-up");
        status.GetProperty("isOpen").GetBoolean().ShouldBeFalse();

        var response = await api.RequestSignUpAsync("kapali@orgyntra.test");
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await response.Content.ReadAsStringAsync()).ShouldContain(ErrorCodes.SignUpClosed);
        api.Mailbox.To("kapali@orgyntra.test").ShouldBeEmpty();
    }
}
