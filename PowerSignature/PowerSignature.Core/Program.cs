using Microsoft.OpenApi;
using Microsoft.AspNetCore.HttpOverrides;
using PowerSignature.Application.DTO.Signal;
using PowerSignature.Application.Interfaces;
using PowerSignature.Application.Services;
using PowerSignature.Application.Services.Reports;
using PowerSignature.Core.Extensions;
using PowerSignature.Core.OpenApi;
using PowerSignature.Infrastructure.Auth;
using PowerSignature.Infrastructure.Postgresql;
using PowerSignature.Infrastructure.RabbitMq;
using QuestPDF.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

QuestPDF.Settings.License = LicenseType.Community;

builder.Services.AddPersistence(builder.Configuration);
builder.Services.Configure<SignatureProcessingOptions>(options =>
{
    options.InputUnit = builder.Configuration["SIGNATURE_INPUT_UNIT"] ?? options.InputUnit;
    options.Unit = builder.Configuration["SIGNATURE_UNIT"] ?? options.Unit;
    options.VirtualGroundV = builder.Configuration.GetValue<double?>("SIGNATURE_VIRTUAL_GROUND_V") ?? options.VirtualGroundV;
    options.CtRatio = builder.Configuration.GetValue<double?>("SIGNATURE_CT_RATIO") ?? options.CtRatio;
    options.BurdenOhm = builder.Configuration.GetValue<double?>("SIGNATURE_BURDEN_OHM") ?? options.BurdenOhm;
    options.AdcReferenceV = builder.Configuration.GetValue<double?>("SIGNATURE_ADC_REFERENCE_V") ?? options.AdcReferenceV;
    options.AdcResolutionBits = builder.Configuration.GetValue<int?>("SIGNATURE_ADC_RESOLUTION_BITS") ?? options.AdcResolutionBits;
    options.PreprocessingVersion = builder.Configuration["SIGNATURE_PREPROCESSING_VERSION"] ?? options.PreprocessingVersion;
    options.RawSmoothingEnabled = builder.Configuration.GetValue<bool?>("SIGNATURE_RAW_SMOOTHING_ENABLED") ?? options.RawSmoothingEnabled;
    options.EnvelopeSmoothingWindow = builder.Configuration.GetValue<int?>("SIGNATURE_ENVELOPE_SMOOTHING_WINDOW") ?? options.EnvelopeSmoothingWindow;
    options.PeakEnvelopeEnabled = builder.Configuration.GetValue<bool?>("SIGNATURE_PEAK_ENVELOPE_ENABLED") ?? options.PeakEnvelopeEnabled;
    options.PeakEnvelopeMethod = builder.Configuration["SIGNATURE_PEAK_ENVELOPE_METHOD"] ?? options.PeakEnvelopeMethod;
    options.PeakEnvelopePercentile = builder.Configuration.GetValue<double?>("SIGNATURE_PEAK_ENVELOPE_PERCENTILE") ?? options.PeakEnvelopePercentile;
    options.PeakClipMadK = builder.Configuration.GetValue<double?>("SIGNATURE_PEAK_CLIP_MAD_K") ?? options.PeakClipMadK;
    options.PeakTrendSmoothingWindow = builder.Configuration.GetValue<int?>("SIGNATURE_PEAK_TREND_SMOOTHING_WINDOW") ?? options.PeakTrendSmoothingWindow;
    options.PeakUseDynamicClip = builder.Configuration.GetValue<bool?>("SIGNATURE_PEAK_USE_DYNAMIC_CLIP") ?? options.PeakUseDynamicClip;
    options.UseAmplitudeFeature = builder.Configuration.GetValue<bool?>("SIGNATURE_USE_AMPLITUDE_FEATURE") ?? options.UseAmplitudeFeature;
    options.ShapeWeight = builder.Configuration.GetValue<double?>("SIGNATURE_SHAPE_WEIGHT") ?? options.ShapeWeight;
    options.DerivativeWeight = builder.Configuration.GetValue<double?>("SIGNATURE_DERIVATIVE_WEIGHT") ?? options.DerivativeWeight;
    options.AmplitudeWeight = builder.Configuration.GetValue<double?>("SIGNATURE_AMPLITUDE_WEIGHT") ?? options.AmplitudeWeight;
});
var rabbitMqEnabled = builder.Configuration.GetValue<bool>("RabbitMq:Enabled", true);

if (rabbitMqEnabled)
{
    builder.Services.AddHostedService<RabbitMqSubscribe>();
    builder.Services.AddHostedService<RabbitMqAnalysisResponseSubscribe>();
    builder.Services.AddHostedService<MachineStatusSyncService>();
}
else
{
    Console.WriteLine("RabbitMQ отключен конфигом (RabbitMq:Enabled=false).");
}

builder.Services.AddScoped<ProvisionService>();
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<UserManagementService>();
builder.Services.AddScoped<PatternChartService>();
builder.Services.AddScoped<PatternCompareChartService>();
builder.Services.AddScoped<AddPatternService>();
builder.Services.AddScoped<AddUnknownCyclePatternService>();
builder.Services.AddScoped<IReportExportService, ReportExportService>();
builder.Services.AddScoped<IReportDataBuilder, EnterpriseAnalyticsReportDataBuilder>();
builder.Services.AddScoped<IReportDataBuilder, EventLogReportDataBuilder>();
builder.Services.AddScoped<IReportDataBuilder, SignatureAnalysisReportDataBuilder>();
builder.Services.AddScoped<PdfReportGenerator>();
builder.Services.AddScoped<DocxReportGenerator>();
builder.Services.AddScoped<XlsxReportGenerator>();
builder.Services.AddScoped<IReportGenerator, PdfReportGenerator>();
builder.Services.AddScoped<IReportGenerator, DocxReportGenerator>();
builder.Services.AddScoped<IReportGenerator, XlsxReportGenerator>();
builder.Services.AddScoped<IReportGenerator, ZipReportGenerator>();

builder.Services.AddSingleton<IPasswordHasher, Argon2PasswordHasher>();
builder.Services.AddSingleton<IJwtTokenService, JwtTokenService>();
builder.Services.AddJwtAuthentication(builder.Configuration);
builder.Services.AddHttpContextAccessor();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "PowerSignature API",
        Version = "v1",
        Description = "REST API серверной части системы мониторинга промышленного оборудования на основе анализа токовой сигнатуры."
    });

    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Введите JWT-токен в формате: Bearer {token}"
    });

    options.OperationFilter<AuthorizeOperationFilter>();
    options.OperationFilter<StandardResponseDescriptionOperationFilter>();
    options.OperationFilter<SwaggerOperationCustomizationFilter>();
    options.SchemaFilter<SwaggerExamplesSchemaFilter>();

    foreach (var xmlFile in new[] { "PowerSignature.Core.xml", "PowerSignature.Application.xml" })
    {
        var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
        if (File.Exists(xmlPath))
        {
            options.IncludeXmlComments(xmlPath);
        }
    }
});

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("AdminOnly", p => p.RequireRole("admin"));
});

builder.Services.AddCors(options =>
{
    options.AddPolicy("frontend", policy =>
    {
        policy
            .WithOrigins("http://localhost:5173")
            .AllowAnyHeader()
            .AllowCredentials()
            .AllowAnyMethod();
    });
});
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders =
        ForwardedHeaders.XForwardedFor |
        ForwardedHeaders.XForwardedProto |
        ForwardedHeaders.XForwardedHost;
    options.KnownNetworks.Clear();
    options.KnownProxies.Clear();
});

var app = builder.Build();

app.UseForwardedHeaders();
app.UseSwagger();
app.UseSwaggerUI(options =>
{
    options.RoutePrefix = "swagger";
    options.SwaggerEndpoint("/swagger/v1/swagger.json", "PowerSignature API v1");
    options.DocumentTitle = "PowerSignature API";
});

app.UseCors("frontend");
app.UseWebSockets(new WebSocketOptions
{
    KeepAliveInterval = TimeSpan.FromSeconds(15)
});

app.UseAuthentication();
app.UseActivityTrackingMiddleware();
app.UseAuthorization();

app.MapEndpointModules();

app.Run();

public partial class Program;
