using Microsoft.EntityFrameworkCore;
using PowerSignature.Application.DTO;
using PowerSignature.Application.Interfaces;
using PowerSignature.Infrastructure.Postgresql;

namespace PowerSignature.Infrastructure.Repositories;

public sealed class UnbindMachineDeviceBindingRepository(AppDbContext db) : IUnbindMachineDeviceBindingRepository
{
    public async Task UnbindAsync(UnbindMachineDeviceBindingRequest request, CancellationToken ct)
    {
        var binding = await db.MachineDeviceBindings
            .SingleOrDefaultAsync(x => x.Id == request.BindingId, ct);

        if (binding is null)
        {
            throw new KeyNotFoundException($"MachineDeviceBinding '{request.BindingId}' not found.");
        }

        if (binding.EndAt is not null)
        {
            throw new InvalidOperationException($"MachineDeviceBinding '{request.BindingId}' is already ended.");
        }

        binding.EndAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
    }
}
