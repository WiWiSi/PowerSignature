using Microsoft.EntityFrameworkCore;
using PowerSignature.Application.DTO;
using PowerSignature.Application.Interfaces;
using PowerSignature.Domain.Entities;
using PowerSignature.Infrastructure.Postgresql;

namespace PowerSignature.Infrastructure.Repositories;

public class MachineTypeRepository(AppDbContext db) : IMachineTypeRepository
{
    public async Task<IReadOnlyList<MachineType>> GetAllAsync(CancellationToken ct) =>
        await db.MachineTypes.AsNoTracking().ToListAsync(ct);

    public async Task ExecuteAddMachineTypesAsync(AddMachineTypesDto request, CancellationToken ct)
    {
        var entity = new MachineType
        {
            TypeName = request.TypeName
        };
        await db.MachineTypes.AddAsync(entity, ct);
        await db.SaveChangesAsync(ct);
    }
}