using PowerSignature.Domain.Entities;

namespace PowerSignature.Application.Interfaces;

public interface IMicrocontrollerRepository
{
    Task<Microcontroller?> GetByUid(byte[] uid);
    Task AddAsync(Microcontroller microcontroller);
    Task SaveChangesAsync();
}