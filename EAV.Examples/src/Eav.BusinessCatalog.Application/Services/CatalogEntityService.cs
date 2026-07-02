using System.Text.Json;
using Eav.BusinessCatalog.Application.Abstractions;
using Eav.BusinessCatalog.Application.Common;
using Eav.BusinessCatalog.Application.Dtos;
using Eav.BusinessCatalog.Domain;
using FluentValidation;

namespace Eav.BusinessCatalog.Application.Services;

public interface ICatalogEntityService
{
    Task<CatalogEntityResponse> CreateAsync(string entityTypeKey, CatalogEntityRequest request, CancellationToken cancellationToken);
    Task<CatalogEntityResponse> GetAsync(string entityTypeKey, Guid id, CancellationToken cancellationToken);
    Task<CatalogEntityListResponse> ListAsync(string entityTypeKey, IReadOnlyDictionary<string, string> attributeFilters, CancellationToken cancellationToken);
    Task<CatalogEntityResponse> UpdateAsync(string entityTypeKey, Guid id, CatalogEntityRequest request, CancellationToken cancellationToken);
    Task DeleteAsync(string entityTypeKey, Guid id, CancellationToken cancellationToken);
}

public sealed class CatalogEntityService(
    IEntityTypeReader entityTypeReader,
    IAttributeDefinitionRepository attributeDefinitions,
    ICatalogEntityRepository entities,
    IEavQueryService queryService,
    IAttributeValueConverter converter,
    IValidator<CatalogEntityRequest> validator,
    IClock clock) : ICatalogEntityService
{
    public async Task<CatalogEntityResponse> CreateAsync(string entityTypeKey, CatalogEntityRequest request, CancellationToken cancellationToken)
    {
        await ValidateRequestAsync(request, cancellationToken);
        var entityType = await RequireEntityTypeAsync(entityTypeKey, cancellationToken);
        var definitions = await attributeDefinitions.ListByEntityTypeAsync(entityType.Id, activeOnly: true, cancellationToken);
        var valuesByDefinition = await BuildValuesAsync(entityType.Id, definitions, request.Attributes, requireAllRequired: true, excludingEntityId: null, cancellationToken);
        var now = clock.UtcNow;
        var entity = new CatalogEntity(Guid.NewGuid(), entityType.Id, request.Name.Trim(), now, now);
        var values = valuesByDefinition.Select(x => new AttributeValue(Guid.NewGuid(), entity.Id, x.Key.Id, x.Value, now, now)).ToArray();
        await entities.CreateAsync(entity, values, cancellationToken);
        return await GetAsync(entityTypeKey, entity.Id, cancellationToken);
    }

    public async Task<CatalogEntityResponse> GetAsync(string entityTypeKey, Guid id, CancellationToken cancellationToken)
    {
        var entityType = await RequireEntityTypeAsync(entityTypeKey, cancellationToken);
        var details = await queryService.GetDetailsAsync(entityType.Id, id, cancellationToken)
            ?? throw new NotFoundException($"{entityType.DisplayName} '{id}' was not found.");
        return Map(details);
    }

    public async Task<CatalogEntityListResponse> ListAsync(string entityTypeKey, IReadOnlyDictionary<string, string> attributeFilters, CancellationToken cancellationToken)
    {
        var entityType = await RequireEntityTypeAsync(entityTypeKey, cancellationToken);
        var definitions = await attributeDefinitions.ListByEntityTypeAsync(entityType.Id, activeOnly: true, cancellationToken);
        var filters = BuildFilters(definitions, attributeFilters);
        var items = await queryService.ListAsync(entityType.Id, filters, cancellationToken);
        var responses = items.Select(Map).ToArray();
        return new CatalogEntityListResponse(responses, responses.Length);
    }

    public async Task<CatalogEntityResponse> UpdateAsync(string entityTypeKey, Guid id, CatalogEntityRequest request, CancellationToken cancellationToken)
    {
        await ValidateRequestAsync(request, cancellationToken);
        var entityType = await RequireEntityTypeAsync(entityTypeKey, cancellationToken);
        var existing = await entities.GetAsync(id, entityType.Id, cancellationToken)
            ?? throw new NotFoundException($"{entityType.DisplayName} '{id}' was not found.");
        var definitions = await attributeDefinitions.ListByEntityTypeAsync(entityType.Id, activeOnly: true, cancellationToken);
        var valuesByDefinition = await BuildValuesAsync(entityType.Id, definitions, request.Attributes, requireAllRequired: true, excludingEntityId: id, cancellationToken);
        var now = clock.UtcNow;
        var entity = existing with { Name = request.Name.Trim(), UpdatedAtUtc = now };
        var upserts = valuesByDefinition.Select(x => new AttributeValue(Guid.NewGuid(), id, x.Key.Id, x.Value, now, now)).ToArray();
        var removals = definitions.Where(d => !d.IsRequired && !request.Attributes.ContainsKey(d.Key)).Select(d => d.Id).ToArray();
        await entities.UpdateAsync(entity, upserts, removals, cancellationToken);
        return await GetAsync(entityTypeKey, id, cancellationToken);
    }

    public async Task DeleteAsync(string entityTypeKey, Guid id, CancellationToken cancellationToken)
    {
        var entityType = await RequireEntityTypeAsync(entityTypeKey, cancellationToken);
        if (!await entities.DeleteAsync(id, entityType.Id, cancellationToken))
        {
            throw new NotFoundException($"{entityType.DisplayName} '{id}' was not found.");
        }
    }

    private async Task ValidateRequestAsync(CatalogEntityRequest request, CancellationToken cancellationToken)
    {
        var result = await validator.ValidateAsync(request, cancellationToken);
        if (!result.IsValid)
        {
            throw AppValidationException.FromFailures(result.Errors);
        }
    }

    private async Task<EntityType> RequireEntityTypeAsync(string key, CancellationToken cancellationToken) =>
        await entityTypeReader.GetByKeyAsync(key, cancellationToken)
        ?? throw AppValidationException.From("entityType", $"Entity type '{key}' does not exist.");

    private async Task<Dictionary<AttributeDefinition, TypedAttributeValue>> BuildValuesAsync(
        Guid entityTypeId,
        IReadOnlyList<AttributeDefinition> definitions,
        Dictionary<string, JsonElement> attributes,
        bool requireAllRequired,
        Guid? excludingEntityId,
        CancellationToken cancellationToken)
    {
        var byKey = definitions.ToDictionary(d => d.Key, StringComparer.Ordinal);
        foreach (var key in attributes.Keys)
        {
            if (!byKey.ContainsKey(key))
            {
                throw AppValidationException.From($"attributes.{key}", $"Unknown attribute '{key}'.");
            }
        }

        if (requireAllRequired)
        {
            foreach (var definition in definitions.Where(d => d.IsRequired))
            {
                if (!attributes.TryGetValue(definition.Key, out var value) || value.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)
                {
                    throw AppValidationException.From($"attributes.{definition.Key}", $"Required attribute '{definition.Key}' must be provided.");
                }
            }
        }

        var result = new Dictionary<AttributeDefinition, TypedAttributeValue>();
        foreach (var pair in attributes)
        {
            var definition = byKey[pair.Key];
            var value = converter.ConvertJson(definition, pair.Value);
            if (definition.IsUnique && await entities.UniqueAttributeValueExistsAsync(entityTypeId, definition.Id, value, excludingEntityId, cancellationToken))
            {
                throw new ConflictException($"Attribute '{definition.Key}' must be unique for this entity type.");
            }

            result[definition] = value;
        }

        return result;
    }

    private IReadOnlyList<AttributeFilter> BuildFilters(IReadOnlyList<AttributeDefinition> definitions, IReadOnlyDictionary<string, string> rawFilters)
    {
        var byKey = definitions.ToDictionary(d => d.Key, StringComparer.Ordinal);
        var filters = new List<AttributeFilter>();
        foreach (var (key, rawValue) in rawFilters)
        {
            if (!byKey.TryGetValue(key, out var definition))
            {
                throw AppValidationException.From($"attribute.{key}", $"Unknown attribute filter '{key}'.");
            }

            if (!definition.IsSearchable)
            {
                throw AppValidationException.From($"attribute.{key}", $"Attribute '{key}' is not searchable.");
            }

            filters.Add(new AttributeFilter(definition, converter.ConvertString(definition, rawValue)));
        }

        return filters;
    }

    private static CatalogEntityResponse Map(EntityDetails details) =>
        new(
            details.Entity.Id,
            details.Entity.Name,
            details.Attributes.ToDictionary(x => x.Key, x => x.Value.ToJsonValue(), StringComparer.Ordinal),
            details.Entity.CreatedAtUtc,
            details.Entity.UpdatedAtUtc);
}
