using Microsoft.EntityFrameworkCore;
using PowerSignature.Application.DTO;
using PowerSignature.Application.Interfaces;
using PowerSignature.Infrastructure.Postgresql;

namespace PowerSignature.Infrastructure.Repositories;

public class AddMachinesRepository(AppDbContext db) : IAddMachinesRepository
{
    public async Task ExecuteAddMachinesAsync(AddMachines request, CancellationToken ct)
    {
        await db.Database.ExecuteSqlRawAsync(
            """
            select power_signature.add_machines({0}, {1}, {2}, {3}, {4});
            """,
            [request.PName, request.PInventoryName, request.PTypeName, request.PWorkshopName, request.PSectionName],
            ct);
    }
}