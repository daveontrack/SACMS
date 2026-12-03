using SCMS.Domain.Common;

namespace SCMS.Domain.Entities;

public class ExpenseCategoryEntity : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public Guid? BusinessProfileId { get; set; }
    public BusinessProfile? BusinessProfile { get; set; }
    public bool IsActive { get; set; } = true;
}