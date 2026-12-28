using System.Net;
using Shouldly;
using Xunit;

namespace Orgyntra.Security;

public class RequestLimitsTests
{
    [Theory]
    [InlineData("203.0.113.7", "203.0.113.7")]
    [InlineData("::ffff:203.0.113.7", "203.0.113.7")]
    [InlineData("2001:db8:1:2:3:4:5:6", "2001:db8:1:2::")]
    [InlineData("2001:db8:1:2:ffff::1", "2001:db8:1:2::")]
    [InlineData("2001:db8:1:3::1", "2001:db8:1:3::")]
    public void Addresses_of_one_connection_count_together(string address, string network)
        => RequestLimits.Network(IPAddress.Parse(address)).ShouldBe(network);
}
