using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using MyWeather.Api.Models;
using MyWeather.Api.Services;

namespace MyWeather.Api.Tests;

public class ApiIntegrationTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public ApiIntegrationTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<IWeatherProvider>();
                services.RemoveAll<IReverseGeocodingProvider>();
                services.AddSingleton<IWeatherProvider, FakeWeatherProvider>();
                services.AddSingleton<IReverseGeocodingProvider, FakeReverseGeocodingProvider>();
            });
        });
    }

    [Fact]
    public async Task HealthEndpoint_ReturnsOk()
    {
        using var client = _factory.CreateClient();
        var response = await client.GetAsync("/health");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task SearchCities_WithShortName_ReturnsBadRequest()
    {
        using var client = _factory.CreateClient();
        var response = await client.GetAsync("/api/cities?name=a");
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task SearchCities_WithValidName_ReturnsCities()
    {
        using var client = _factory.CreateClient();
        var cities = await client.GetFromJsonAsync<IReadOnlyList<CityDto>>("/api/cities?name=Sao");

        Assert.NotNull(cities);
        Assert.Single(cities);
        Assert.Equal("São Paulo", cities[0].Name);
    }

    [Fact]
    public async Task GetForecast_WithInvalidCoordinates_ReturnsBadRequest()
    {
        using var client = _factory.CreateClient();
        var response = await client.GetAsync("/api/weather/forecast?lat=999&lon=0");
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task GetForecast_WithValidCoordinates_ReturnsSevenDays()
    {
        using var client = _factory.CreateClient();
        var forecast = await client.GetFromJsonAsync<WeeklyForecastDto>("/api/weather/forecast?lat=-23.55&lon=-46.63");

        Assert.NotNull(forecast);
        Assert.Equal(7, forecast.Days.Count);
    }

    [Fact]
    public async Task ReverseGeocode_WithValidCoordinates_ReturnsCity()
    {
        using var client = _factory.CreateClient();
        var city = await client.GetFromJsonAsync<CityDto>("/api/cities/reverse?lat=-23.55&lon=-46.63");

        Assert.NotNull(city);
        Assert.Equal("São Paulo", city.Name);
        Assert.Equal("Cidade", city.PlaceType);
    }

    [Theory]
    [InlineData("pt-br", "API de previsão climática", "Busca cidades por nome para centralizar o mapa.")]
    [InlineData("en-us", "7-day weather forecast", "Searches cities by name to center the map.")]
    public async Task OpenApiDocument_ReturnsLocalizedJsonWithExpectedPaths(
        string documentName,
        string expectedDescriptionFragment,
        string expectedSearchSummary)
    {
        using var client = _factory.CreateClient();
        var response = await client.GetAsync($"/openapi/{documentName}.json");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);

        var json = await response.Content.ReadAsStringAsync();
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;

        Assert.Equal("MyWeather API", root.GetProperty("info").GetProperty("title").GetString());
        Assert.Contains(expectedDescriptionFragment, root.GetProperty("info").GetProperty("description").GetString());

        var paths = root.GetProperty("paths");
        Assert.True(paths.TryGetProperty("/health", out _));
        Assert.True(paths.TryGetProperty("/api/cities", out var citiesPath));
        Assert.True(paths.TryGetProperty("/api/cities/reverse", out _));
        Assert.True(paths.TryGetProperty("/api/weather/forecast", out _));

        var searchSummary = citiesPath.GetProperty("get").GetProperty("summary").GetString();
        Assert.Equal(expectedSearchSummary, searchSummary);
    }

    [Fact]
    public async Task ScalarUi_InDevelopment_ReturnsHtmlWithBothLanguagesAndTestRequestEnabled()
    {
        using var client = _factory.CreateClient();
        var response = await client.GetAsync("/scalar");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/html", response.Content.Headers.ContentType?.MediaType);

        var html = await response.Content.ReadAsStringAsync();
        Assert.Contains("MyWeather API", html);
        Assert.Contains("pt-br", html);
        Assert.Contains("en-us", html);
        Assert.DoesNotContain("\"hideTestRequestButton\":true", html);
    }

    [Fact]
    public async Task ScalarUi_InProduction_HidesTestRequestButton()
    {
        using var prodFactory = _factory.WithWebHostBuilder(builder =>
            builder.UseEnvironment("Production"));
        using var client = prodFactory.CreateClient();

        var openApiResponse = await client.GetAsync("/openapi/en-us.json");
        Assert.Equal(HttpStatusCode.OK, openApiResponse.StatusCode);

        var scalarResponse = await client.GetAsync("/scalar");
        Assert.Equal(HttpStatusCode.OK, scalarResponse.StatusCode);
        Assert.Equal("text/html", scalarResponse.Content.Headers.ContentType?.MediaType);

        var html = await scalarResponse.Content.ReadAsStringAsync();
        Assert.Contains("\"hideTestRequestButton\":true", html);
    }

    private sealed class FakeWeatherProvider : IWeatherProvider
    {
        public Task<IReadOnlyList<CityDto>> SearchCitiesAsync(string name, int limit, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<CityDto>>([
                new CityDto(1, "São Paulo", "Brasil", "São Paulo", -23.5505, -46.6333, "Cidade")
            ]);

        public Task<WeeklyForecastDto?> GetWeeklyForecastAsync(double latitude, double longitude, CancellationToken cancellationToken = default)
        {
            var days = Enumerable.Range(0, 7)
                .Select(i => new DailyForecastDto(
                    DateOnly.FromDateTime(DateTime.UtcNow.AddDays(i)),
                    18.0 + i,
                    27.0 + i,
                    20,
                    0,
                    "Céu limpo"))
                .ToArray();

            return Task.FromResult<WeeklyForecastDto?>(
                new WeeklyForecastDto(latitude, longitude, "America/Sao_Paulo", days));
        }
    }

    private sealed class FakeReverseGeocodingProvider : IReverseGeocodingProvider
    {
        public Task<CityDto?> GetCityByCoordinatesAsync(double latitude, double longitude, CancellationToken cancellationToken = default) =>
            Task.FromResult<CityDto?>(
                new CityDto(1, "São Paulo", "Brasil", "São Paulo", latitude, longitude, "Cidade"));
    }
}
