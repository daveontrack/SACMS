namespace SCMS.Application.DTOs.Branches;

public class BranchDto
{
    public Guid Id { get; set; }
    public Guid? BusinessProfileId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Code { get; set; }
    public string? Description { get; set; }
    public string? Phone { get; set; }
    public string? AlternativePhone { get; set; }
    public string? Email { get; set; }
    public string? Region { get; set; }
    public string? Zone { get; set; }
    public string? Woreda { get; set; }
    public string? Kebele { get; set; }
    public string? StreetAddress { get; set; }
    public string? Address { get; set; }
    public bool IsMainBranch { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class UpsertBranchRequest
{
    public Guid? BusinessProfileId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Code { get; set; }
    public string? Description { get; set; }
    public string? Phone { get; set; }
    public string? AlternativePhone { get; set; }
    public string? Email { get; set; }
    public string? Region { get; set; }
    public string? Zone { get; set; }
    public string? Woreda { get; set; }
    public string? Kebele { get; set; }
    public string? StreetAddress { get; set; }
    public string? Address { get; set; }
    public bool IsMainBranch { get; set; }
}

public class BranchEmployeeDto
{
    public Guid UserId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public List<string> Roles { get; set; } = new();
}

public class AssignBranchEmployeeRequest
{
    public Guid UserId { get; set; }
}
