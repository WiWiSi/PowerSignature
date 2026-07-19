using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace PowerSignature.Domain.Entities;

[Keyless]
public class ListWorkshopSection
{
    public string Workshop { get; set; } = null!;
    [Column(TypeName = "jsonb")]
    public List<string>? Sections { get; set; } = [];
}