using Microsoft.Extensions.Configuration;
using Moq;
using PowerSignature.Application.Interfaces;
using PowerSignature.Application.Services;
using PowerSignature.Domain.Entities;

namespace PowerSignature.Tests;

public sealed class ProvisionServiceTests
{
    [Fact]
    public async Task Provision_NewUid_CreatesRabbitUserAndMicrocontroller()
    {
        // Arrange
        Console.WriteLine("[TEST] Проверка провизионинга нового микроконтроллера.");
        Console.WriteLine("[TEST] Ожидание: создаются RabbitMQ user и запись микроконтроллера.");
        const string uid = "A1B2C3D4";
        var repository = new Mock<IMicrocontrollerRepository>();
        var managementService = new Mock<IRabbitMqManagementService>();
        var configuration = BuildConfiguration();
        Microcontroller? savedEntity = null;

        repository.Setup(x => x.GetByUid(It.IsAny<byte[]>())).ReturnsAsync((Microcontroller?)null);
        repository.Setup(x => x.AddAsync(It.IsAny<Microcontroller>()))
            .Callback<Microcontroller>(entity => savedEntity = entity)
            .Returns(Task.CompletedTask);
        repository.Setup(x => x.SaveChangesAsync()).Returns(Task.CompletedTask);

        var service = new ProvisionService(repository.Object, managementService.Object, configuration);

        // Act
        var result = await service.ProvisionAsync(uid);

        // Assert
        Assert.Equal("rabbit-tests", result.Host);
        Assert.Equal(1883, result.Port);
        Assert.Equal($"device_{uid}", result.Username);
        Assert.Equal($"stm/{uid}/data", result.Topic);
        Assert.False(string.IsNullOrWhiteSpace(result.Password));
        Assert.False(string.IsNullOrWhiteSpace(result.Secret));

        Assert.NotNull(savedEntity);
        Assert.Equal($"device_{uid}", savedEntity!.Username);
        Assert.Equal($"stm/{uid}/data", savedEntity.Topic);
        Assert.False(string.IsNullOrWhiteSpace(savedEntity.Secret));

        repository.Verify(x => x.AddAsync(It.IsAny<Microcontroller>()), Times.Once);
        repository.Verify(x => x.SaveChangesAsync(), Times.Once);
        Console.WriteLine($"[TEST] Результат: создан пользователь {result.Username}, topic {result.Topic}.");
    }

    [Fact]
    public async Task Provision_ExistingUid_ThrowsConflict()
    {
        // Arrange
        Console.WriteLine("[TEST] Проверка провизионинга существующего UID.");
        Console.WriteLine("[TEST] Ожидание: сервис выбросит конфликт и не создаст нового пользователя.");
        const string uid = "A1B2C3D4";
        var repository = new Mock<IMicrocontrollerRepository>();
        var managementService = new Mock<IRabbitMqManagementService>();
        var configuration = BuildConfiguration();
        repository.Setup(x => x.GetByUid(It.IsAny<byte[]>()))
            .ReturnsAsync(new Microcontroller { Id = Guid.NewGuid(), Uid = System.Text.Encoding.UTF8.GetBytes(uid), Username = $"device_{uid}", Topic = $"stm/{uid}/data", Secret = "hash" });

        var service = new ProvisionService(repository.Object, managementService.Object, configuration);

        // Act
        var action = () => service.ProvisionAsync(uid);

        // Assert
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(action);
        Assert.Contains(uid, exception.Message);

        managementService.Verify(x => x.CreateUser(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
        repository.Verify(x => x.AddAsync(It.IsAny<Microcontroller>()), Times.Never);
        Console.WriteLine($"[TEST] Результат: получено ожидаемое исключение с UID {uid}.");
    }

    [Fact]
    public async Task Provision_NewUid_CallsRabbitUserCreation()
    {
        // Arrange
        Console.WriteLine("[TEST] Проверка вызова создания RabbitMQ user при провизионинге.");
        Console.WriteLine("[TEST] Ожидание: CreateUser будет вызван один раз.");
        const string uid = "A1B2C3D4";
        var repository = new Mock<IMicrocontrollerRepository>();
        var managementService = new Mock<IRabbitMqManagementService>();
        repository.Setup(x => x.GetByUid(It.IsAny<byte[]>())).ReturnsAsync((Microcontroller?)null);
        repository.Setup(x => x.AddAsync(It.IsAny<Microcontroller>())).Returns(Task.CompletedTask);
        repository.Setup(x => x.SaveChangesAsync()).Returns(Task.CompletedTask);

        var service = new ProvisionService(repository.Object, managementService.Object, BuildConfiguration());

        // Act
        await service.ProvisionAsync(uid);

        // Assert
        managementService.Verify(
            x => x.CreateUser(
                $"device_{uid}",
                It.Is<string>(password => !string.IsNullOrWhiteSpace(password))),
            Times.Once);
        Console.WriteLine($"[TEST] Результат: CreateUser вызван для device_{uid}.");
    }

    [Fact]
    public async Task Provision_NewUid_AssignsRabbitPermissions()
    {
        // Arrange
        Console.WriteLine("[TEST] Проверка назначения прав RabbitMQ при провизионинге.");
        Console.WriteLine("[TEST] Ожидание: будут выданы обычные и topic permissions.");
        const string uid = "A1B2C3D4";
        var repository = new Mock<IMicrocontrollerRepository>();
        var managementService = new Mock<IRabbitMqManagementService>();
        repository.Setup(x => x.GetByUid(It.IsAny<byte[]>())).ReturnsAsync((Microcontroller?)null);
        repository.Setup(x => x.AddAsync(It.IsAny<Microcontroller>())).Returns(Task.CompletedTask);
        repository.Setup(x => x.SaveChangesAsync()).Returns(Task.CompletedTask);

        var service = new ProvisionService(repository.Object, managementService.Object, BuildConfiguration());

        // Act
        await service.ProvisionAsync(uid);

        // Assert
        managementService.Verify(x => x.SetPermissions($"device_{uid}", $"stm/{uid}/data"), Times.Once);
        managementService.Verify(x => x.SetTopicPermissions($"device_{uid}", "stm_exchange"), Times.Once);
        Console.WriteLine($"[TEST] Результат: права назначены для device_{uid}.");
    }

    private static IConfiguration BuildConfiguration()
    {
        return new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["RabbitMq:Host"] = "rabbit-tests"
            })
            .Build();
    }
}
