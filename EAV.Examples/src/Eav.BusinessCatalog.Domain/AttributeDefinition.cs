namespace Eav.BusinessCatalog.Domain;

public sealed record AttributeDefinition(
    Guid Id,
    Guid EntityTypeId,
    string Key,
    string DisplayName,
    string? Description,
    AttributeDataType AttributeDataType,
    bool IsRequired,
    bool IsSearchable,
    bool IsUnique,
    bool IsActive,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc);
