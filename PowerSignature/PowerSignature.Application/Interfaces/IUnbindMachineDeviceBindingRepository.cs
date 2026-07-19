using PowerSignature.Application.DTO;

namespace PowerSignature.Application.Interfaces;

public interface IUnbindMachineDeviceBindingRepository
{
    Task UnbindAsync(UnbindMachineDeviceBindingRequest request, CancellationToken ct);
}
