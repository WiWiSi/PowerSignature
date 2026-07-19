namespace PowerSignature.Domain.Entities;

public class Role
{
    public Guid Id { get; set; }
    public string Code { get; set; } = null!;
    public string Name { get; set; } = null!;
}