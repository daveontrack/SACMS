namespace SCMS.Application.DTOs.Settings;

public class SettingDto { public Guid Id { get; set; } public string Key { get; set; } = string.Empty; public string? Value { get; set; } public string? Group { get; set; } public string? Description { get; set; } }
public class CreateSettingRequest { public string Key { get; set; } = string.Empty; public string? Value { get; set; } public string? Group { get; set; } public string? Description { get; set; } }
public class UpdateSettingRequest : CreateSettingRequest { }
