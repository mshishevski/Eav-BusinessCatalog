namespace Eav.BusinessCatalog.Domain;

public sealed record EntityType(
    Guid Id,
    string Key,
    string DisplayName,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc);
