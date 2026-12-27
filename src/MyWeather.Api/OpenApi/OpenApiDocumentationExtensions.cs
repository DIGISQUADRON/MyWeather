using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace MyWeather.Api.OpenApi;

/// <summary>
/// Configures localized OpenAPI documents (<c>pt-br</c> and <c>en-us</c>) for Scalar.
/// </summary>
public static class OpenApiDocumentationExtensions
{
    private static readonly IReadOnlyDictionary<string, (string Summary, string Description)> EnglishOperations =
        new Dictionary<string, (string Summary, string Description)>(StringComparer.Ordinal)
        {
            ["HealthCheck"] = (
                "Checks API health status and version.",
                "Returns the current health status and assembly informational version of the API."
            ),
            ["SearchCities"] = (
                "Searches cities by name to center the map.",
                "Returns up to 10 matching cities, districts, or points of interest for a query with at least 2 characters."
            ),
            ["ReverseGeocodeCity"] = (
                "Identifies the nearest city for a coordinate (latitude/longitude).",
                "Performs reverse geocoding for valid latitude (-90 to 90) and longitude (-180 to 180) coordinates."
            ),
            ["GetWeeklyForecast"] = (
                "Returns the 7-day temperature forecast based on latitude and longitude.",
                "Retrieves daily minimum/maximum temperatures, precipitation probability, and weather conditions for 7 days."
            )
        };

    private static readonly IReadOnlyDictionary<string, (string Summary, string Description)> PortugueseOperations =
        new Dictionary<string, (string Summary, string Description)>(StringComparer.Ordinal)
        {
            ["HealthCheck"] = (
                "Verifica o status e a versão da API.",
                "Retorna o status de integridade atual e a versão informacional da API."
            ),
            ["SearchCities"] = (
                "Busca cidades por nome para centralizar o mapa.",
                "Retorna até 10 cidades, distritos ou pontos de interesse correspondentes para buscas com pelo menos 2 caracteres."
            ),
            ["ReverseGeocodeCity"] = (
                "Identifica a cidade mais próxima de uma coordenada (latitude/longitude).",
                "Executa geocodificação reversa para coordenadas válidas de latitude (-90 a 90) e longitude (-180 a 180)."
            ),
            ["GetWeeklyForecast"] = (
                "Retorna a projeção de temperatura para 7 dias com base em latitude e longitude.",
                "Obtém temperaturas mínimas/máximas diárias, probabilidade de precipitação e condições climáticas para 7 dias."
            )
        };

    public static IServiceCollection AddBilingualOpenApi(this IServiceCollection services)
    {
        services.AddOpenApi("pt-br", options => ConfigureDocument(options, isEnglish: false));
        services.AddOpenApi("en-us", options => ConfigureDocument(options, isEnglish: true));
        return services;
    }

    private static void ConfigureDocument(OpenApiOptions options, bool isEnglish)
    {
        var descriptions = isEnglish ? EnglishOperations : PortugueseOperations;

        options.AddDocumentTransformer((document, _, _) =>
        {
            document.Info.Title = "MyWeather API";
            document.Info.Version = "v1";
            document.Info.Description = isEnglish
                ? "7-day weather forecast and geocoding API powered by Open-Meteo and Nominatim."
                : "API de previsão climática para 7 dias e geocodificação integrada ao Open-Meteo e Nominatim.";
            return Task.CompletedTask;
        });

        options.AddOperationTransformer((operation, _, _) =>
        {
            if (operation.OperationId is not null && descriptions.TryGetValue(operation.OperationId, out var text))
            {
                operation.Summary = text.Summary;
                operation.Description = text.Description;
            }

            return Task.CompletedTask;
        });
    }
}
