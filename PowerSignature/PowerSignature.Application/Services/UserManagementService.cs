using PowerSignature.Application.DTO;
using PowerSignature.Application.Interfaces;

namespace PowerSignature.Application.Services;

public class UserManagementService
{
    private readonly ICreateUserWithBindingsRepository _createRepository;
    private readonly IUpdateUserWithBindingsRepository _updateRepository;
    private readonly IPasswordHasher _passwordHasher;

    public UserManagementService(
        ICreateUserWithBindingsRepository createRepository,
        IUpdateUserWithBindingsRepository updateRepository,
        IPasswordHasher passwordHasher)
    {
        _createRepository = createRepository;
        _updateRepository = updateRepository;
        _passwordHasher = passwordHasher;
    }

    public Task<Guid> CreateUserWithBindingsAsync(CreateUserWithBindingsRequest request, CancellationToken ct)
    {
        var passwordHash = _passwordHasher.Hash(request.Password);

        return _createRepository.CreateUserWithBindingsAsync(
            request.Login,
            passwordHash,
            request.FirstName,
            request.LastName,
            request.Surname,
            request.RoleCode,
            request.Bindings,
            ct);
    }

    public Task UpdateUserWithBindingsAsync(Guid userId, UpdateUserWithBindingsRequest request, CancellationToken ct)
    {
        return _updateRepository.UpdateUserWithBindingsAsync(
            userId,
            request.FirstName,
            request.LastName,
            request.Surname,
            request.RoleCode,
            request.Bindings,
            ct);
    }
}
