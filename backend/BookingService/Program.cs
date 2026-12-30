using BookingService.ConnectedServices.implementations;
using BookingService.ConnectedServices.Interfaces;
using BookingService.Contracts;
using BookingService.Kafka.Configuration;
using BookingService.Kafka.Consumer;
using BookingService.Kafka.Publisher;
using BookingService.Model;
using BookingService.Saga;
using BookingService.Services;
using CoreWCF;
using CoreWCF.Channels;
using CoreWCF.Configuration;
using CoreWCF.Description;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

var builder = WebApplication.CreateBuilder(args);
// db
builder.Services.AddDbContext<BookingDbContext>(options => options.UseSqlServer(builder.Configuration.GetConnectionString("BookingServiceConnection")));

// Configure Kafka Options
builder.Services.Configure<KafkaOptions>(
    builder.Configuration.GetSection(KafkaOptions.SectionName));

builder.Services.AddSingleton(
    sp => sp.GetRequiredService<IOptions<KafkaOptions>>().Value
);

// put the real port for them these are just mocks
builder.Services.AddHttpClient<IverificationClient, VerificationClient>(
    client =>
    {
        var serviceUrl = builder.Configuration["ServiceUrls:VerificationService"];
        client.BaseAddress = new Uri(
            string.IsNullOrWhiteSpace(serviceUrl) ? "http://localhost:5006" : serviceUrl);
    }
);

builder.Services.AddHttpClient<IInventoryClient, InventoryClient>(
    client =>
    {
        var serviceUrl = builder.Configuration["ServiceUrls:InventoryService"];
        client.BaseAddress = new Uri(
            string.IsNullOrWhiteSpace(serviceUrl)
                ? "http://localhost:5277/"
                : serviceUrl);
    }
);

builder.Services.AddHttpClient("AuthService", client =>
{
    var authServiceUrl = builder.Configuration["ServiceUrls:AuthService"];
    if (string.IsNullOrWhiteSpace(authServiceUrl))
    {
        authServiceUrl = "https://localhost:7111/";
    }

    client.BaseAddress = new Uri(authServiceUrl);
});

//Domain Services & CoreWCF Registration
builder.Services.AddScoped<PricingCalculator>();
builder.Services.AddScoped<BookingReservationFinalizer>();
builder.Services.AddTransient<BookingSoapService>();
builder.Services.AddControllers();

builder.Services.AddServiceModelServices();
builder.Services.AddServiceModelMetadata();
builder.Services.AddSingleton<IServiceBehavior, UseRequestHeadersForMetadataAddressBehavior>();

//Kafka Event Handlers & Hosted Background Workers
builder.Services.AddScoped<PaymentSucceededConsumer>();
builder.Services.AddScoped<PaymentFailedConsumer>();
builder.Services.AddScoped<ReservationExpiredConsumer>();

builder.Services.AddHostedService<OutBoxPublisher>();
builder.Services.AddHostedService<KafkaConsumerWorker>();

//builder.Services.AddHostedService<BookingSagaRecoveryWorker>();

builder.Services.AddScoped<IBookingSagaOrchestrator, BookingSagaOrchestrator>();


var app = builder.Build();

if (builder.Configuration.GetValue<bool>("Database:ApplyMigrationsOnStartup"))
{
    await using var scope = app.Services.CreateAsyncScope();
    var dbContext = scope.ServiceProvider.GetRequiredService<BookingDbContext>();
    await dbContext.Database.MigrateAsync();
}

// Configure CoreWCF SOAP Endpoint and WSDL Metadata
app.UseServiceModel(
    serviceBuilder =>
    {
        serviceBuilder.AddService<BookingSoapService>(ServiceOptions =>
    {
        ServiceOptions.DebugBehavior.IncludeExceptionDetailInFaults = true;
    });

        serviceBuilder.AddServiceEndpoint<BookingSoapService,IBookingSoapService>(
            new BasicHttpBinding(BasicHttpSecurityMode.None),
            "/BookingService.svc"
        );

        var serviceMetadataBehavior = app.Services.GetRequiredService<ServiceMetadataBehavior>();
        serviceMetadataBehavior.HttpGetEnabled = true;
        serviceMetadataBehavior.HttpsGetEnabled = true;
        }
);

app.MapControllers();

app.Run();
