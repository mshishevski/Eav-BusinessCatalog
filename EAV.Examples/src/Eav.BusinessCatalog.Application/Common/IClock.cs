namespace Eav.BusinessCatalog.Application.Common;

public interface IClock
{
    DateTime UtcNow { get; }
}
