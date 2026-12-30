using System.Text.Json.Serialization;
using DkPowerPriceOptimizer.Api.Controllers;
using DkPowerPriceOptimizer.Api.Services;

var builder = WebApplication.CreateBuilder(args);

const string FrontendCorsPolicy = "frontend";

builder.Services.AddControllers(options => options.Filters.Add<PricesUnavailableFilter>())
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<IPriceCalculator, PriceCalculator>();
builder.Services.AddScoped<IPriceQueryService, PriceQueryService>();

// Typed HttpClient for the public Energi Data Service API (no key required).
builder.Services.AddHttpClient<IPriceFeed, EnergiDataServicePriceFeed>(client =>
{
    client.BaseAddress = new Uri("https://api.energidataservice.dk/");
    client.Timeout = TimeSpan.FromSeconds(15);
    client.DefaultRequestHeaders.Add("Accept", "application/json");
});

builder.Services.AddSingleton<Func<IPriceFeed>>(services => services.GetRequiredService<IPriceFeed>);
builder.Services.AddSingleton<IPriceSource, CachingPriceSource>();

builder.Services.AddCors(options =>
{
    options.AddPolicy(FrontendCorsPolicy, policy =>
        policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod());
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors(FrontendCorsPolicy);
app.MapControllers();
app.MapGet("/", () => Results.Redirect("/swagger"));

app.Run();
