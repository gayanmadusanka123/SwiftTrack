using Microsoft.EntityFrameworkCore;
using WMS.Configuration;
using WMS.Data;
using WMS.Interfaces;
using WMS.Services;

var builder = WebApplication.CreateBuilder(args);

//Add services to the container
var connectionString = builder.Configuration.GetConnectionString("WMSConnection")
    ?? throw new InvalidOperationException(
        "WMSConnection string is missing"
       );

builder.Services.AddDbContext<WmsDbContext>(
        options => options.UseSqlServer(connectionString)
    );

builder.Services.AddScoped<ICategoryService, CategoryService>();
builder.Services.AddScoped<IEquipmentModelService, EquipmentModelService>();
builder.Services.AddScoped<IEquipmentUnitService, EquipmentUnitService>();
builder.Services.AddScoped<ICameraSpecificationsService, CameraSpecificationsService>();
builder.Services.AddScoped<ILensSpecificationsService, LensSpecificationsService>();
builder.Services.AddScoped<IStorageLocationService, StorageLocationService>();
builder.Services.AddScoped<IUnitLocationService, UnitLocationService>();
builder.Services.AddScoped<IMaintenanceRecordService, MaintenanceRecordService>();
builder.Services.AddScoped<IInspectionRecordService, InspectionRecordService>();
builder.Services.AddScoped<IEquipmentReservationService, EquipmentReservationService>();

builder.Services.Configure<KafkaSettings>(builder.Configuration.GetSection("Kafka"));
builder.Services.AddSingleton<IKafkaProducer, KafkaProducer>();
builder.Services.AddHostedService<ReservationExpiryWorker>();

builder.Services.AddControllers();
builder.Services.AddOpenApi();

var app = builder.Build();

app.MapControllers();

app.UseHttpsRedirection();

app.Run();
