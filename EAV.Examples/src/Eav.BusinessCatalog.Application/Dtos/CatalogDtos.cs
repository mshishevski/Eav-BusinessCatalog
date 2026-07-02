using System.Text.Json;
using Eav.BusinessCatalog.Domain;

namespace Eav.BusinessCatalog.Application.Dtos;

public sealed record CatalogEntityRequest(string Name, Dictionary<string, JsonElement> Attributes);

public sealed record CatalogEntityResponse(
    Guid Id,
    string Name,
    Dictionary<string, object> Attributes,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc);

public sealed record CatalogEntityListResponse(IReadOnlyList<CatalogEntityResponse> Items, int Count);

public sealed record EntityTypeResponse(Guid Id, string Key, string DisplayName);

public sealed record AttributeDefinitionRequest(
    string EntityTypeKey,
    string Key,
    string DisplayName,
    string? Description,
    AttributeDataType AttributeDataType,
    bool IsRequired,
    bool IsSearchable,
    bool IsUnique);

public sealed record AttributeDefinitionUpdateRequest(
    string DisplayName,
    string? Description,
    AttributeDataType AttributeDataType,
    bool IsRequired,
    bool IsSearchable,
    bool IsUnique,
    bool IsActive);

public sealed record AttributeDefinitionResponse(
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
