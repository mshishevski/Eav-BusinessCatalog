using Eav.BusinessCatalog.Application.Abstractions;
using Eav.BusinessCatalog.Application.Common;
using Eav.BusinessCatalog.Application.Dtos;
using Eav.BusinessCatalog.Domain;
using FluentValidation;

namespace Eav.BusinessCatalog.Application.Services;

public interface IAttributeDefinitionService
{
    Task<IReadOnlyList<AttributeDefinitionResponse>> ListAsync(string entityTypeKey, CancellationToken cancellationToken);
    Task<AttributeDefinitionResponse> GetAsync(Guid id, CancellationToken cancellationToken);
    Task<AttributeDefinitionResponse> CreateAsync(AttributeDefinitionRequest request, CancellationToken cancellationToken);
    Task<AttributeDefinitionResponse> UpdateAsync(Guid id, AttributeDefinitionUpdateRequest request, CancellationToken cancellationToken);
    Task DeactivateAsync(Guid id, CancellationToken cancellationToken);
}

public sealed class AttributeDefinitionService(
    IEntityTypeReader entityTypeReader,
    IAttributeDefinitionRepository repository,
    IValidator<AttributeDefinitionRequest> createValidator,
    IValidator<AttributeDefinitionUpdateRequest> updateValidator,
    IClock clock) : IAttributeDefinitionService
{
    public async Task<IReadOnlyList<AttributeDefinitionResponse>> ListAsync(string entityTypeKey, CancellationToken cancellationToken)
    {
        var entityType = await entityTypeReader.GetByKeyAsync(entityTypeKey, cancellationToken)
            ?? throw AppValidationException.From("entityType", $"Entity type '{entityTypeKey}' does not exist.");
        var items = await repository.ListByEntityTypeAsync(entityType.Id, activeOnly: false, cancellationToken);
        return items.Select(Map).ToArray();
    }

    public async Task<AttributeDefinitionResponse> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        var definition = await repository.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Attribute definition '{id}' was not found.");
        return Map(definition);
    }

    public async Task<AttributeDefinitionResponse> CreateAsync(AttributeDefinitionRequest request, CancellationToken cancellationToken)
    {
        var validation = await createValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            throw AppValidationException.FromFailures(validation.Errors);
        }

        var entityType = await entityTypeReader.GetByKeyAsync(request.EntityTypeKey, cancellationToken)
            ?? throw AppValidationException.From("entityTypeKey", $"Entity type '{request.EntityTypeKey}' does not exist.");
        if (await repository.GetByKeyAsync(entityType.Id, request.Key, cancellationToken) is not null)
        {
            throw new ConflictException($"Attribute key '{request.Key}' already exists for entity type '{request.EntityTypeKey}'.");
        }

        var now = clock.UtcNow;
        var definition = new AttributeDefinition(
            Guid.NewGuid(),
            entityType.Id,
            request.Key,
            request.DisplayName.Trim(),
            request.Description,
            request.AttributeDataType,
            request.IsRequired,
            request.IsSearchable,
            request.IsUnique,
            IsActive: true,
            now,
            now);

        return Map(await repository.CreateAsync(definition, cancellationToken));
    }

    public async Task<AttributeDefinitionResponse> UpdateAsync(Guid id, AttributeDefinitionUpdateRequest request, CancellationToken cancellationToken)
    {
        var validation = await updateValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            throw AppValidationException.FromFailures(validation.Errors);
        }

        var existing = await repository.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Attribute definition '{id}' was not found.");
        if (existing.AttributeDataType != request.AttributeDataType && await repository.HasValuesAsync(id, cancellationToken))
        {
            throw new ConflictException("Attribute data type cannot be changed while values exist.");
        }

        var updated = existing with
        {
            DisplayName = request.DisplayName.Trim(),
            Description = request.Description,
            AttributeDataType = request.AttributeDataType,
            IsRequired = request.IsRequired,
            IsSearchable = request.IsSearchable,
            IsUnique = request.IsUnique,
            IsActive = request.IsActive,
            UpdatedAtUtc = clock.UtcNow
        };

        return Map(await repository.UpdateAsync(updated, cancellationToken));
    }

    public async Task DeactivateAsync(Guid id, CancellationToken cancellationToken)
    {
        if (await repository.GetByIdAsync(id, cancellationToken) is null)
        {
            throw new NotFoundException($"Attribute definition '{id}' was not found.");
        }

        await repository.DeactivateAsync(id, clock.UtcNow, cancellationToken);
    }

    private static AttributeDefinitionResponse Map(AttributeDefinition x) =>
        new(x.Id, x.EntityTypeId, x.Key, x.DisplayName, x.Description, x.AttributeDataType, x.IsRequired, x.IsSearchable, x.IsUnique, x.IsActive, x.CreatedAtUtc, x.UpdatedAtUtc);
}
