using Microsoft.EntityFrameworkCore;
using PowerSignature.Application.Interfaces;
using PowerSignature.Infrastructure.Postgresql;

namespace PowerSignature.Infrastructure.Repositories;

public class MachineRepository(AppDbContext db) : IMachineRepository
{
    public async Task UpdateAsync(
        Guid machineId,
        string? workshopName,
        string? sectionName,
        string inventoryNumber,
        string name,
        int type,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(inventoryNumber))
        {
            throw new InvalidOperationException("Inventory number is required.");
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new InvalidOperationException("Machine name is required.");
        }

        var normalizedWorkshopName = workshopName?.Trim();
        var normalizedSectionName = sectionName?.Trim();
        var hasWorkshop = !string.IsNullOrWhiteSpace(normalizedWorkshopName);
        var hasSection = !string.IsNullOrWhiteSpace(normalizedSectionName);

        if (hasWorkshop != hasSection)
        {
            throw new InvalidOperationException("Workshop name and section name must be provided together.");
        }

        var machine = await db.Machines.FirstOrDefaultAsync(x => x.Id == machineId, ct);
        if (machine is null)
        {
            throw new KeyNotFoundException($"Machine '{machineId}' not found.");
        }

        var machineTypeExists = await db.MachineTypes.AnyAsync(x => x.Id == type, ct);
        if (!machineTypeExists)
        {
            throw new InvalidOperationException($"Machine type '{type}' not found.");
        }

        Guid? workshopSectionId = null;
        if (hasWorkshop && hasSection)
        {
            var workshop = await db.Workshops
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.Name == normalizedWorkshopName, ct);
            if (workshop is null)
            {
                throw new InvalidOperationException($"Workshop '{normalizedWorkshopName}' not found.");
            }

            var section = await db.Sections
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.NameSection == normalizedSectionName, ct);
            if (section is null)
            {
                throw new InvalidOperationException($"Section '{normalizedSectionName}' not found.");
            }

            var workshopSection = await db.WorkshopSections
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    x => x.WorkshopId == workshop.Id && x.SectionId == section.Id,
                    ct);

            if (workshopSection is null)
            {
                throw new InvalidOperationException(
                    $"Workshop-section binding for workshop '{normalizedWorkshopName}' and section '{normalizedSectionName}' not found.");
            }

            workshopSectionId = workshopSection.Id;
        }

        machine.WorkshopSectionId = workshopSectionId;
        machine.InventoryNumber = inventoryNumber.Trim();
        machine.Name = name.Trim();
        machine.Type = type;

        await db.SaveChangesAsync(ct);
    }
}
