namespace PowerSignature.Domain.Entities;

public class WorkshopSection
{
    public Guid Id { get; set; }
    public Guid WorkshopId { get; set; }
    public Guid SectionId { get; set; }
}
