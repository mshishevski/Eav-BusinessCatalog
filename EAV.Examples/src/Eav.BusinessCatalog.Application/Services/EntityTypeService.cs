using Eav.BusinessCatalog.Application.Abstractions;
using Eav.BusinessCatalog.Application.Dtos;

namespace Eav.BusinessCatalog.Application.Services;

public interface IEntityTypeService
{
    Task<IReadOnlyList<EntityTypeResponse>> ListAsync(CancellationToken cancellationToken);
}

public sealed class EntityTypeService(IEntityTypeReader reader) : IEntityTypeService
{
    public async Task<IReadOnlyList<EntityTypeResponse>> ListAsync(CancellationToken cancellationToken)
    {
        var items = await reader.ListAsync(cancellationToken);
        return items.Select(x => new EntityTypeResponse(x.Id, x.Key, x.DisplayName)).ToArray();
    }
}
