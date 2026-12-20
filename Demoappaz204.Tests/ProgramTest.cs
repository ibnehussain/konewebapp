using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.HttpsPolicy;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Demoappaz204.Tests;

public sealed class ProgramTest
{
    [Fact]
    public async Task GetHomePage_ReturnsHtmlSuccessfully()
    {
        using var factory = CreateFactory();
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/html", response.Content.Headers.ContentType?.MediaType);
        Assert.False(string.IsNullOrWhiteSpace(await response.Content.ReadAsStringAsync()));
    }

    [Fact]
    public async Task GetUnknownPage_ReturnsNotFound()
    {
        using var factory = CreateFactory();
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/page-that-does-not-exist");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task HttpRequest_RedirectsToHttps_WhenHttpsPortIsConfigured()
    {
        using var factory = CreateFactory(configureHttps: true);
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        using var response = await client.GetAsync("/");

        Assert.Equal(HttpStatusCode.TemporaryRedirect, response.StatusCode);
        Assert.NotNull(response.Headers.Location);
        Assert.Equal("https", response.Headers.Location!.Scheme);
    }

    [Fact]
    public async Task ProductionHttpsRequest_IncludesHstsHeader()
    {
        using var factory = CreateFactory(environment: "Production");
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://example.com")
        });

        using var response = await client.GetAsync("/");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(response.Headers.TryGetValues(
            "Strict-Transport-Security",
            out var values));
        Assert.Contains("max-age=", string.Join(";", values));
    }

    private static WebApplicationFactory<global::Program> CreateFactory(
        string environment = "Development",
        bool configureHttps = false)
    {
        return new WebApplicationFactory<global::Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment(environment);

            if (configureHttps)
            {
                builder.ConfigureServices(services =>
                    services.Configure<HttpsRedirectionOptions>(options =>
                        options.HttpsPort = 443));
            }
        });
    }
}
