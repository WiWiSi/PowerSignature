using PowerSignature.Domain.Entities;

namespace PowerSignature.Tests.Infrastructure;

internal static class ApiTestData
{
    public const string AdminPassword = "admin-pass";
    public const string OperatorPassword = "operator-pass";

    public static readonly Guid AdminUserId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    public static readonly Guid OperatorUserId = Guid.Parse("22222222-2222-2222-2222-222222222222");

    public static readonly User AdminUser = new()
    {
        Id = AdminUserId,
        Login = "admin",
        PasswordHash = AdminPassword,
        FirstName = "Ivan",
        LastName = "Ivanov",
        Surname = "Ivanovich",
        RoleId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"),
        Role = new Role
        {
            Id = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"),
            Code = "admin",
            Name = "Administrator"
        },
        IsActive = true
    };

    public static readonly User OperatorUser = new()
    {
        Id = OperatorUserId,
        Login = "operator",
        PasswordHash = OperatorPassword,
        FirstName = "Petr",
        LastName = "Petrov",
        Surname = "Petrovich",
        RoleId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"),
        Role = new Role
        {
            Id = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"),
            Code = "operator",
            Name = "Operator"
        },
        IsActive = true
    };
}
