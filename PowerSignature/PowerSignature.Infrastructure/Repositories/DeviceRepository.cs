using Microsoft.EntityFrameworkCore;
using PowerSignature.Application.Interfaces;
using PowerSignature.Domain.Entities;
using PowerSignature.Infrastructure.Postgresql;

namespace PowerSignature.Infrastructure.Repositories;

public class DeviceRepository : IMicrocontrollerRepository
{
    private readonly AppDbContext _db;

    public DeviceRepository(AppDbContext db)
    {
        _db = db;
    }

    public async Task<Microcontroller?> GetByUid(byte[] uid)
    {
        return await _db.Microcontrollers.FirstOrDefaultAsync(d => d.Uid.SequenceEqual(uid));
    }

    public async Task AddAsync(Microcontroller microcontroller)
    {
        await _db.Microcontrollers.AddAsync(microcontroller);
    }

    public async Task SaveChangesAsync()
    {
        await _db.SaveChangesAsync();
    }
    
}