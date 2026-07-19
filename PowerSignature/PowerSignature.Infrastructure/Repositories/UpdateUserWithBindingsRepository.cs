using System.Data;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;
using NpgsqlTypes;
using PowerSignature.Application.DTO;
using PowerSignature.Application.Interfaces;
using PowerSignature.Infrastructure.Postgresql;

namespace PowerSignature.Infrastructure.Repositories;

public class UpdateUserWithBindingsRepository(AppDbContext db) : IUpdateUserWithBindingsRepository
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public async Task UpdateUserWithBindingsAsync(
        Guid userId,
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
                select power_signature.update_users(
                    @p_user_id,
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

            command.Parameters.Add(new NpgsqlParameter("p_user_id", userId));
            command.Parameters.Add(new NpgsqlParameter("p_first_name", firstName));
            command.Parameters.Add(new NpgsqlParameter("p_last_name", lastName));
            command.Parameters.Add(new NpgsqlParameter("p_surname", (object?)surname ?? DBNull.Value));
            command.Parameters.Add(new NpgsqlParameter("p_role_code", roleCode));
            command.Parameters.Add(new NpgsqlParameter("p_bindings", NpgsqlDbType.Jsonb)
            {
                Value = (object?)bindingsJson ?? DBNull.Value
            });

            await command.ExecuteNonQueryAsync(ct);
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
