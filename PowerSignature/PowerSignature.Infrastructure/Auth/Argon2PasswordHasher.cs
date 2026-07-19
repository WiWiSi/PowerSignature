using System.Security.Cryptography;
using System.Text;
using Isopoh.Cryptography.Argon2;
using PowerSignature.Application.Interfaces;

namespace PowerSignature.Infrastructure.Auth;
/// <summary>
/// Реализация хэширования пароля через Argon2id.
/// В БД хранится строка вида:
/// $argon2id$v=19$m=65536,t=4,p=4$...
/// </summary>
public class Argon2PasswordHasher : IPasswordHasher
{
    public string Hash(string password)
    {
        // Генерируем случайную соль
        var salt = RandomNumberGenerator.GetBytes(16);

        var config = new Argon2Config
        {
            Type = Argon2Type.DataIndependentAddressing,
            Version = Argon2Version.Nineteen,

            TimeCost = 4,              // число итераций
            MemoryCost = 65536,        // 64 MB памяти
            Lanes = 4,                 // параллелизм
            Threads = Environment.ProcessorCount,

            Salt = salt,
            Password = Encoding.UTF8.GetBytes(password),

            HashLength = 32
        };
        return Argon2.Hash(config); // готовая строка для БД
    }

    public bool Verify(string password, string passwordHash)
    {
        // библиотека сама извлекает параметры из строки
        return Argon2.Verify(passwordHash, password);
    }
}