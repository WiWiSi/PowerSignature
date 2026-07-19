using System.Security.Cryptography;
using System.Text;
using Isopoh.Cryptography.Argon2;
using Microsoft.Extensions.Configuration;
using PowerSignature.Application.DTO;
using PowerSignature.Application.Interfaces;
using PowerSignature.Domain.Entities;

namespace PowerSignature.Application.Services;

public class ProvisionService
{
    private readonly IMicrocontrollerRepository _repository;
    private readonly IRabbitMqManagementService _managementService;
    private readonly IConfiguration _configuration;
  
    
    public ProvisionService(IMicrocontrollerRepository repository, IRabbitMqManagementService managementService, IConfiguration configuration)
    {
        _repository = repository;
        _managementService = managementService;
        _configuration = configuration;
    }

    public async Task<ResponseDto> ProvisionAsync(string uidString)
    {
        var uidBytes = Encoding.UTF8.GetBytes(uidString);

        var microcontroller = await _repository.GetByUid(uidBytes);
        string password = "";
        byte[] secret = null!;
        if (microcontroller == null)
        {
            var login = $"device_{uidString}";
            password = Guid.NewGuid().ToString("N");
            var topic = $"stm/{uidString}/data";
            var exchange = "stm_exchange";
            await _managementService.CreateUser(login, password);
            await _managementService.SetPermissions(login, topic);
            await _managementService.SetTopicPermissions(login, exchange);
            secret = GenerateMicrocontrollerSecret();
            var secretHashString = HashMicrocontrollerSecret(secret);
            microcontroller = new Microcontroller
            {
                Id = Guid.NewGuid(),
                Uid = uidBytes,
                Username = login,
                Secret = secretHashString,
                Topic = topic
            };
            await _repository.AddAsync(microcontroller);
            await _repository.SaveChangesAsync();
        
        }
        else
        {
            //ToDo 
            // Доделать функцию когда МК забыл пароль, востановить по секрету
            throw new InvalidOperationException($"Microcontroller with UID {uidString} already exists.");
        }
        return new ResponseDto()
        {
            Host = _configuration["RabbitMq:Host"]!,
            Port = 1883,
            Username = microcontroller.Username,
            Password = password,
            Secret = Convert.ToBase64String(secret),
            Topic = microcontroller.Topic
        };

        
    }
    
    private static byte[] GenerateMicrocontrollerSecret(int length = 32)
    {
        var secret = new byte[length];
        RandomNumberGenerator.Fill(secret);
        return secret;
    }

    private static string HashMicrocontrollerSecret(byte[] secret)
    {
        var config = new Argon2Config
        {
            Type = Argon2Type.DataIndependentAddressing,
            Version = Argon2Version.Nineteen,
            TimeCost = 4,
            MemoryCost = 65536,
            Lanes = 4,
            Threads = Environment.ProcessorCount,
            Password = secret,
            Salt = RandomNumberGenerator.GetBytes(16),
        };
        // using var argon2 = new Argon2(config);
        // return argon2.Hash();
        return Argon2.Hash(config); 
    }
    
}