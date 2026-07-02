using Eav.BusinessCatalog.Application.Abstractions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Eav.BusinessCatalog.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Catalog") ?? "Data Source=eav-business-catalog.db";
        services.AddSingleton<ISqliteConnectionFactory>(_ => new SqliteConnectionFactory(connectionString));
        services.AddScoped<IDatabaseInitializer, SqliteDatabaseInitializer>();
        services.AddScoped<IEntityTypeReader, SqliteEntityTypeReader>();
        services.AddScoped<IAttributeDefinitionRepository, SqliteAttributeDefinitionRepository>();
        services.AddScoped<ICatalogEntityRepository, SqliteCatalogEntityRepository>();
        services.AddScoped<IEavQueryService, SqliteEavQueryService>();
        return services;
    }
}
