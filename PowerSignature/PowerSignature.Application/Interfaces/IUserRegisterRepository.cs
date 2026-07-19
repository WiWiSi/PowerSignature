using PowerSignature.Domain.Entities;

namespace PowerSignature.Application.Interfaces;

public interface IUserRegisterRepository
{
    Task<IReadOnlyList<UserRegister>> GetAllAsync(CancellationToken ct);
}