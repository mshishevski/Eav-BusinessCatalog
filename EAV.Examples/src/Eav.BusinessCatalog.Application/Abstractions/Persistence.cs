using Eav.BusinessCatalog.Domain;

namespace Eav.BusinessCatalog.Application.Abstractions;

public interface IEntityTypeReader
{
    Task<EntityType?> GetByKeyAsync(string key, CancellationToken cancellationToken);
    Task<IReadOnlyList<EntityType>> ListAsync(CancellationToken cancellationToken);
}

public interface IAttributeDefinitionRepository
{
    Task<AttributeDefinition?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<AttributeDefinition?> GetByKeyAsync(Guid entityTypeId, string key, CancellationToken cancellationToken);
    Task<IReadOnlyList<AttributeDefinition>> ListByEntityTypeAsync(Guid entityTypeId, bool activeOnly, CancellationToken cancellationToken);
    Task<AttributeDefinition> CreateAsync(AttributeDefinition definition, CancellationToken cancellationToken);
    Task<AttributeDefinition> UpdateAsync(AttributeDefinition definition, CancellationToken cancellationToken);
    Task DeactivateAsync(Guid id, DateTime updatedAtUtc, CancellationToken cancellationToken);
    Task<bool> HasValuesAsync(Guid attributeDefinitionId, CancellationToken cancellationToken);
}

public interface ICatalogEntityRepository
{
    Task<CatalogEntity?> GetAsync(Guid id, Guid entityTypeId, CancellationToken cancellationToken);
    Task<CatalogEntity> CreateAsync(CatalogEntity entity, IReadOnlyList<AttributeValue> values, CancellationToken cancellationToken);
    Task<CatalogEntity> UpdateAsync(CatalogEntity entity, IReadOnlyList<AttributeValue> upsertValues, IReadOnlyList<Guid> removeAttributeDefinitionIds, CancellationToken cancellationToken);
    Task<bool> DeleteAsync(Guid id, Guid entityTypeId, CancellationToken cancellationToken);
    Task<bool> UniqueAttributeValueExistsAsync(Guid entityTypeId, Guid attributeDefinitionId, TypedAttributeValue value, Guid? excludingEntityId, CancellationToken cancellationToken);
}

public interface IEavQueryService
{
    Task<EntityDetails?> GetDetailsAsync(Guid entityTypeId, Guid entityId, CancellationToken cancellationToken);
    Task<IReadOnlyList<EntityDetails>> ListAsync(Guid entityTypeId, IReadOnlyList<AttributeFilter> filters, CancellationToken cancellationToken);
}

public interface IDatabaseInitializer
{
    Task InitializeAsync(CancellationToken cancellationToken);
}

public sealed record AttributeFilter(AttributeDefinition Definition, TypedAttributeValue Value);

public sealed record EntityDetails(CatalogEntity Entity, IReadOnlyDictionary<string, TypedAttributeValue> Attributes);
