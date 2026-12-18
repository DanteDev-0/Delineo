using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace Delineo.Tests;

public sealed class RateLimitingTests
{
    private const string FrameUrl = "/api/artifact/validate-frame";

    // TestServer'da baglanti IP'si yok; bu baslik ile "Cloudflare'den mi, disaridan mi geldi" senaryosu kurulur
    private const string TestRemoteIpHeader = "X-Test-Remote-IP";

    private static WebApplicationFactory<Program> CreateFactory(int permitLimit) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Development");
            builder.UseSetting("RateLimiting:PermitLimit", permitLimit.ToString());
            builder.ConfigureServices(services =>
                services.AddSingleton<IStartupFilter, FakeRemoteIpStartupFilter>());
        });

    private static HttpRequestMessage FrameRequest(string remoteIp, string? cfConnectingIp = null)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, FrameUrl);
        request.Headers.Add(TestRemoteIpHeader, remoteIp);
        if (cfConnectingIp is not null)
            request.Headers.Add("CF-Connecting-IP", cfConnectingIp);
        return request;
    }

    [Fact]
    public async Task GlobalLimit_OverLimit_Returns429WithRetryAfter()
    {
        using var factory = CreateFactory(permitLimit: 3);
        using var client = factory.CreateClient();

        for (var i = 0; i < 3; i++)
        {
            var ok = await client.SendAsync(FrameRequest("198.51.100.10"));
            Assert.NotEqual(HttpStatusCode.TooManyRequests, ok.StatusCode);
        }

        var rejected = await client.SendAsync(FrameRequest("198.51.100.10"));

        Assert.Equal(HttpStatusCode.TooManyRequests, rejected.StatusCode);
        Assert.NotNull(rejected.Headers.RetryAfter);
        Assert.Contains("Çok fazla istek", await rejected.Content.ReadAsStringAsync());
    }

    [Theory]
    [InlineData("GET", "/api/artifact")]
    [InlineData("GET", "/api/artifact/1")]
    [InlineData("GET", "/api/artifact/1/svg")]
    [InlineData("POST", "/api/artifact")]
    [InlineData("GET", "/olmayan-dosya.png")]
    public async Task GlobalLimit_IsSharedAcrossAllPaths(string method, string url)
    {
        using var factory = CreateFactory(permitLimit: 2);
        using var client = factory.CreateClient();

        for (var i = 0; i < 2; i++)
        {
            var ok = await client.SendAsync(FrameRequest("198.51.100.20"));
            Assert.NotEqual(HttpStatusCode.TooManyRequests, ok.StatusCode);
        }

        var request = new HttpRequestMessage(new HttpMethod(method), url);
        request.Headers.Add(TestRemoteIpHeader, "198.51.100.20");
        var rejected = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.TooManyRequests, rejected.StatusCode);
    }

    [Fact]
    public async Task CloudflareHeader_FromCloudflareNetwork_IsUsedAsClientIp()
    {
        using var factory = CreateFactory(permitLimit: 2);
        using var client = factory.CreateClient();
        const string cloudflareEdge = "172.64.0.1";

        // Ayni Cloudflare sunucusu uzerinden gelen iki farkli istemci ayri kovalarda sayilmali
        for (var i = 0; i < 2; i++)
            await client.SendAsync(FrameRequest(cloudflareEdge, "203.0.113.1"));

        var otherClient = await client.SendAsync(FrameRequest(cloudflareEdge, "203.0.113.2"));
        var firstClientAgain = await client.SendAsync(FrameRequest(cloudflareEdge, "203.0.113.1"));

        Assert.NotEqual(HttpStatusCode.TooManyRequests, otherClient.StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, firstClientAgain.StatusCode);
    }

    [Fact]
    public async Task CloudflareHeader_FromUntrustedNetwork_IsIgnored()
    {
        using var factory = CreateFactory(permitLimit: 2);
        using var client = factory.CreateClient();
        const string attacker = "198.51.100.66";

        // Cloudflare'i atlayip baslik sahteleyen istemci her istekte IP degistirse de tek kovada sayilmali
        for (var i = 0; i < 2; i++)
            await client.SendAsync(FrameRequest(attacker, $"203.0.113.{i + 10}"));

        var spoofed = await client.SendAsync(FrameRequest(attacker, "203.0.113.99"));

        Assert.Equal(HttpStatusCode.TooManyRequests, spoofed.StatusCode);
    }

    private sealed class FakeRemoteIpStartupFilter : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            app.Use((HttpContext ctx, RequestDelegate nextDelegate) =>
            {
                if (IPAddress.TryParse(ctx.Request.Headers[TestRemoteIpHeader], out var ip))
                    ctx.Connection.RemoteIpAddress = ip;
                return nextDelegate(ctx);
            });
            next(app);
        };
    }
}
