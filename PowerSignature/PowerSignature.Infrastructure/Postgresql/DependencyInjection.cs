using Amazon.S3;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using PowerSignature.Application.Interfaces;
using PowerSignature.Infrastructure.Realtime;
using PowerSignature.Infrastructure.RabbitMq;
using PowerSignature.Infrastructure.Valkey;
using PowerSignature.Infrastructure.Repositories;
using PowerSignature.Infrastructure.S3;
using StackExchange.Redis;

namespace PowerSignature.Infrastructure.Postgresql;

public static class DependencyInjection
{
    public static IServiceCollection AddPersistence(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Postgres")
            ?? throw new InvalidOperationException("Connection string 'Postgres' is not configured.");

        var dataSourceBuilder = new NpgsqlDataSourceBuilder(connectionString);
        dataSourceBuilder.EnableDynamicJson();
        var dataSource = dataSourceBuilder.Build();

        services.AddDbContext<AppDbContext>(options =>
            options.UseNpgsql(dataSource).UseSnakeCaseNamingConvention());

        services.AddScoped<IMicrocontrollerRepository, DeviceRepository>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IEquipmentRegisterRepository, EquipmentRegisterRepository>();
        services.AddScoped<IWaitingControllerRepository, WaitingControllerRepository>();
        services.AddScoped<IMonitoringRegistersRepository, MonitoringRegistersRepository>();
        services.AddScoped<IAddMachinesRepository, AddMachinesRepository>();
        services.AddScoped<IAddBindingsRepository, AddBindingsRepository>();
        services.AddScoped<IUserRegisterRepository, UserRegisterRepository>();
        services.AddScoped<IListWorkshopSectionRepository, ListWorkshopSectionRepository>();
        services.AddScoped<IRoleRepository, RoleRepository>();
        services.AddScoped<ICreateUserWithBindingsRepository, CreateUserWithBindingsRepository>();
        services.AddScoped<IUpdateUserWithBindingsRepository, UpdateUserWithBindingsRepository>();
        services.AddScoped<IMachineTypeRepository, MachineTypeRepository>();
        services.AddScoped<IWaitingMachineRepository, WaitingMachineRepository>();
        services.AddScoped<IChangeBindingsRepository, ChangeBindingsRepository>();
        services.AddScoped<IUnbindMachineDeviceBindingRepository, UnbindMachineDeviceBindingRepository>();
        services.AddScoped<IPatternRegistersRepository, PatternRegistersRepository>();
        services.AddScoped<IAddPatternRepository, AddPatternRepository>();
        services.AddScoped<IAddUnknownCyclePatternRepository, AddUnknownCyclePatternRepository>();
        services.AddScoped<IProductionCyclePatternCompareRepository, ProductionCyclePatternCompareRepository>();
        services.AddScoped<PatternStorageReader>();
        services.AddScoped<IPatternStorageReader>(sp => sp.GetRequiredService<PatternStorageReader>());
        services.AddScoped<IPatternStorageWriter>(sp => sp.GetRequiredService<PatternStorageReader>());
        services.AddSingleton<IActualSignatureStorage, ActualSignatureStorage>();
        services.AddScoped<IAttentionEquipmentRepository, AttentionEquipmentRepository>();
        services.AddScoped<IInfoDashboardRepository, InfoDashboardRepository>();
        services.AddScoped<IProductionCycleResultRepository, ProductionCycleResultRepository>();
        services.AddScoped<IEventLogRepository, EventLogRepository>();
        services.AddScoped<IEnterpriseAnalyticsRepository, EnterpriseAnalyticsRepository>();
        services.AddScoped<IWorkshopRepository, WorkshopRepository>();
        services.AddScoped<IProblemEquipmentRepository, ProblemEquipmentRepository>();
        services.AddScoped<IPatternRepository, PatternRepository>();
        services.AddScoped<IMachineRepository, MachineRepository>();
        services.AddScoped<IMachineStatusSyncRepository, MachineStatusSyncRepository>();
        
        services.AddHttpClient<IRabbitMqManagementService, RabbitMqManagementService>(client =>
        {
            client.BaseAddress = new Uri(configuration["RabbitMq:ManagementUrl"]!);
        });

        services.Configure<RabbitMqOptions>(configuration.GetSection("RabbitMq"));
        services.Configure<ValkeyOptions>(configuration.GetSection("Valkey"));
        services.Configure<S3Options>(configuration.GetSection("S3"));

        services.AddSingleton<IAmazonS3>(_ =>
        {
            var s3Options = configuration.GetSection("S3").Get<S3Options>()
                            ?? throw new InvalidOperationException("S3 options are not configured.");

            if (string.IsNullOrWhiteSpace(s3Options.ServiceUrl) ||
                string.IsNullOrWhiteSpace(s3Options.BucketName) ||
                string.IsNullOrWhiteSpace(s3Options.AccessKey) ||
                string.IsNullOrWhiteSpace(s3Options.SecretKey))
            {
                throw new InvalidOperationException("S3 options are invalid.");
            }

            var config = new AmazonS3Config
            {
                ServiceURL = s3Options.ServiceUrl,
                ForcePathStyle = s3Options.ForcePathStyle
            };

            return new AmazonS3Client(s3Options.AccessKey, s3Options.SecretKey, config);
        });

        services.AddSingleton<IConnectionMultiplexer>(_ =>
        {
            var valkeyOptions = configuration.GetSection("Valkey").Get<ValkeyOptions>()
                               ?? throw new InvalidOperationException("Valkey options are not configured.");

            var config = new ConfigurationOptions
            {
                AbortOnConnectFail = false,
                DefaultDatabase = valkeyOptions.DefaultDatabase
            };

            config.EndPoints.Add(valkeyOptions.Host, valkeyOptions.Port);

            if (!string.IsNullOrWhiteSpace(valkeyOptions.Password))
            {
                config.Password = valkeyOptions.Password;
            }

            return ConnectionMultiplexer.Connect(config);
        });

        services.AddSingleton<IRabbitMqPublisher, RabbitMqPublisher>();
        services.AddSingleton<IProcessStateStore, ValkeyProcessStateStore>();
        services.AddSingleton<IProcessAggregationStore, ValkeyProcessAggregationStore>();
        services.AddSingleton<IMonitoringSignatureStream, MonitoringSignatureStream>();
        return services;
    }
}
