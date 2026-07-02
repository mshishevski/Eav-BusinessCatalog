namespace Eav.BusinessCatalog.Domain;

public sealed record CatalogEntity(
    Guid Id,
    Guid EntityTypeId,
    string Name,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc);
