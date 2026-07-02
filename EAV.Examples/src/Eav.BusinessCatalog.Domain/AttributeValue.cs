namespace Eav.BusinessCatalog.Domain;

public sealed record AttributeValue(
    Guid Id,
    Guid EntityId,
    Guid AttributeDefinitionId,
    TypedAttributeValue Value,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc);
