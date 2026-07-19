using System.Text.Json;
using System.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;
using NpgsqlTypes;
using PowerSignature.Application.DTO;
using PowerSignature.Application.Interfaces;
using PowerSignature.Infrastructure.Postgresql;

namespace PowerSignature.Infrastructure.Repositories;

public class CreateUserWithBindingsRepository(AppDbContext db) : ICreateUserWithBindingsRepository
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public async Task<Guid> CreateUserWithBindingsAsync(
        string login,
        string passwordHash,
        string firstName,
        string lastName,
        string? surname,
        string roleCode,
        IReadOnlyList<CreateUserBinding>? bindings,
        CancellationToken ct)
    {
        var bindingsJson = bindings is null ? null : JsonSerializer.Serialize(bindings, JsonOptions);
        var connection = (NpgsqlConnection)db.Database.GetDbConnection();
        var openedHere = false;
        if (connection.State != ConnectionState.Open)
        {
            await connection.OpenAsync(ct);
            openedHere = true;
        }

        try
        {
            await using var command = new NpgsqlCommand(
                """
                select power_signature.create_user_with_bindings(
                    @p_login,
                    @p_password_hash,
                    @p_first_name,
                    @p_last_name,
                    @p_surname,
                    @p_role_code,
                    @p_bindings
                )
                """,
                connection);

            if (db.Database.CurrentTransaction is not null)
            {
                command.Transaction = (NpgsqlTransaction)db.Database.CurrentTransaction.GetDbTransaction();
            }

            command.Parameters.Add(new NpgsqlParameter("p_login", login));
            command.Parameters.Add(new NpgsqlParameter("p_password_hash", passwordHash));
            command.Parameters.Add(new NpgsqlParameter("p_first_name", firstName));
            command.Parameters.Add(new NpgsqlParameter("p_last_name", lastName));
            command.Parameters.Add(new NpgsqlParameter("p_surname", (object?)surname ?? DBNull.Value));
            command.Parameters.Add(new NpgsqlParameter("p_role_code", roleCode));
            command.Parameters.Add(new NpgsqlParameter("p_bindings", NpgsqlDbType.Jsonb)
            {
                Value = (object?)bindingsJson ?? DBNull.Value
            });

            var scalar = await command.ExecuteScalarAsync(ct);
            if (scalar is Guid userId)
                return userId;

            throw new InvalidOperationException("create_user_with_bindings returned unexpected result type.");
        }
        finally
        {
            if (openedHere)
            {
                await connection.CloseAsync();
            }
        }
    }
}
