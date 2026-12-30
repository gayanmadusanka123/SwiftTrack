using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using PaymentService.Data;
using PaymentService.Configuration;
using PaymentService.Gateways;
using PaymentService.Messaging;
using PaymentService.Services;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("PaymentServiceConnection")
    ?? string.Empty;
if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException(
        "Set ConnectionStrings:PaymentServiceConnection before starting PaymentService.");
}

var paymentConfiguration = builder.Configuration
    .GetSection(PaymentOptions.SectionName)
    .Get<PaymentOptions>() ?? new PaymentOptions();
if (!builder.Environment.IsDevelopment() ||
    !string.Equals(paymentConfiguration.Provider, "Sandbox", StringComparison.OrdinalIgnoreCase))
{
    throw new InvalidOperationException(
        "PaymentService currently contains only a development sandbox adapter. Register a production gateway before deploying outside Development.");
}

builder.Services.AddDbContext<PaymentDbContext>(options =>
    options.UseSqlServer(connectionString));

builder.Services.AddControllers()
    .AddJsonOptions(options =>
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();

builder.Services.AddHttpClient("AuthService", client =>
{
    client.BaseAddress = new Uri(builder.Configuration["ServiceUrls:AuthService"]
        ?? "https://localhost:7111/");
});
builder.Services.AddHttpClient("BookingService", client =>
{
    client.BaseAddress = new Uri(builder.Configuration["ServiceUrls:BookingService"]
        ?? "http://localhost:5293/");
});

builder.Services.Configure<PaymentOptions>(
    builder.Configuration.GetSection(PaymentOptions.SectionName));
builder.Services.Configure<KafkaOptions>(builder.Configuration.GetSection("Kafka"));
builder.Services.AddScoped<IIdentityClient, IdentityClient>();
builder.Services.AddScoped<IBookingClient, BookingClient>();
builder.Services.AddScoped<IPaymentService, PaymentService.Services.PaymentService>();
builder.Services.AddSingleton<IPaymentGateway, SandboxPaymentGateway>();
builder.Services.AddHostedService<PaymentOutboxPublisher>();
builder.Services.AddHostedService<PaymentExpirationWorker>();

var app = builder.Build();

if (builder.Configuration.GetValue<bool>("Database:ApplyMigrationsOnStartup"))
{
    await using var scope = app.Services.CreateAsyncScope();
    var dbContext = scope.ServiceProvider.GetRequiredService<PaymentDbContext>();
    await dbContext.Database.MigrateAsync();
}

app.UseExceptionHandler(errorApp => errorApp.Run(async context =>
{
    var exception = context.Features
        .Get<Microsoft.AspNetCore.Diagnostics.IExceptionHandlerFeature>()?.Error;
    if (exception is PaymentService.Services.PaymentServiceException paymentException)
    {
        context.Response.StatusCode = paymentException.StatusCode;
        await context.Response.WriteAsJsonAsync(new { message = paymentException.Message });
        return;
    }

    app.Logger.LogError(exception, "Unhandled PaymentService request failure.");
    context.Response.StatusCode = StatusCodes.Status500InternalServerError;
    await context.Response.WriteAsJsonAsync(
        new { message = "An unexpected payment service error occurred." });
}));
app.UseStatusCodePages();
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapControllers();
app.Run();
