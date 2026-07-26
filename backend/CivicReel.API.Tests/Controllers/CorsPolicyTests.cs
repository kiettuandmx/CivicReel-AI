using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace CivicReel.API.Tests.Controllers;

public sealed class CorsPolicyTests
{
    [Fact]
    public async Task DevelopmentCors_AllowsViteLoopbackOrigin()
    {
        await using var factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
                builder.UseEnvironment("Development"));
        using var client = factory.CreateClient();
        using var request = new HttpRequestMessage(
            HttpMethod.Options,
            "/api/documents/analyze");
        request.Headers.Add("Origin", "http://127.0.0.1:5173");
        request.Headers.Add("Access-Control-Request-Method", "POST");
        request.Headers.Add("Access-Control-Request-Headers", "content-type");

        using var response = await client.SendAsync(request);

        Assert.Contains(
            "http://127.0.0.1:5173",
            response.Headers.GetValues("Access-Control-Allow-Origin"));
    }
}
