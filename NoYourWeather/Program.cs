using System.Net;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddHttpClient();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();

    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/openapi/v1.json", "Weather API v1");
    });
}

app.UseHttpsRedirection();

app.MapGet("/weather", async (string city, IHttpClientFactory httpClientFactory, CancellationToken cancellationToken) =>
{
    if (string.IsNullOrWhiteSpace(city))
        return Results.BadRequest("City is required.");

    var httpClient = httpClientFactory.CreateClient();

    string geocodingUrl =
        $"https://geocoding-api.open-meteo.com/v1/search?name={WebUtility.UrlEncode(city)}&count=1&language=en&format=json";

    var geocoding =
        await httpClient.GetFromJsonAsync<GeocodingResponse>(geocodingUrl, cancellationToken);

    if (geocoding?.Results is null || geocoding.Results.Count == 0)
        return Results.NotFound("City not found.");

    var place = geocoding.Results[0];

    string forecastUrl =
        $"https://api.open-meteo.com/v1/forecast?latitude={place.Latitude}&longitude={place.Longitude}&current=temperature_2m,relative_humidity_2m,weather_code,wind_speed_10m&timezone=auto";

    var forecast =
        await httpClient.GetFromJsonAsync<ForecastResponse>(forecastUrl, cancellationToken);

    if (forecast?.Current is null)
        return Results.NotFound("Weather not found.");

    return Results.Ok(new WeatherResultDto
    {
        City = place.Name,
        Country = place.Country,
        Latitude = place.Latitude,
        Longitude = place.Longitude,
        Time = forecast.Current.Time,
        Temperature = forecast.Current.Temperature2m,
        Humidity = forecast.Current.RelativeHumidity2m,
        WindSpeed = forecast.Current.WindSpeed10m,
        WeatherCode = forecast.Current.WeatherCode,
        Description = GetWeatherDescription(forecast.Current.WeatherCode)
    });
})
.WithName("GetWeatherByCity");

app.Run();

static string GetWeatherDescription(int code) => code switch
{
    0 => "Clear sky",
    1 or 2 or 3 => "Mainly clear / partly cloudy / overcast",
    45 or 48 => "Fog",
    51 or 53 or 55 => "Drizzle",
    61 or 63 or 65 => "Rain",
    71 or 73 or 75 => "Snow",
    80 or 81 or 82 => "Rain showers",
    95 => "Thunderstorm",
    96 or 99 => "Thunderstorm with hail",
    _ => $"Unknown weather code ({code})"
};

public sealed class GeocodingResponse
{
    [JsonPropertyName("results")]
    public List<GeoResult>? Results { get; set; }
}

public sealed class GeoResult
{
    [JsonPropertyName("name")]
    public string Name { get; set; } = "";

    [JsonPropertyName("country")]
    public string Country { get; set; } = "";

    [JsonPropertyName("latitude")]
    public double Latitude { get; set; }

    [JsonPropertyName("longitude")]
    public double Longitude { get; set; }
}

public sealed class ForecastResponse
{
    [JsonPropertyName("current")]
    public CurrentWeather? Current { get; set; }
}

public sealed class CurrentWeather
{
    [JsonPropertyName("time")]
    public string Time { get; set; } = "";

    [JsonPropertyName("temperature_2m")]
    public double Temperature2m { get; set; }

    [JsonPropertyName("relative_humidity_2m")]
    public int RelativeHumidity2m { get; set; }

    [JsonPropertyName("weather_code")]
    public int WeatherCode { get; set; }

    [JsonPropertyName("wind_speed_10m")]
    public double WindSpeed10m { get; set; }
}

public sealed class WeatherResultDto
{
    public string City { get; set; } = "";
    public string Country { get; set; } = "";
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public string Time { get; set; } = "";
    public double Temperature { get; set; }
    public int Humidity { get; set; }
    public double WindSpeed { get; set; }
    public int WeatherCode { get; set; }
    public string Description { get; set; } = "";
}