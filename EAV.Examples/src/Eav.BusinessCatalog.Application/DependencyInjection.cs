using Eav.BusinessCatalog.Application.Common;
using Eav.BusinessCatalog.Application.Services;
using Eav.BusinessCatalog.Application.Validation;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace Eav.BusinessCatalog.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddSingleton<IClock, SystemClock>();
        services.AddSingleton<IAttributeValueConverter, AttributeValueConverter>();
        services.AddScoped<ICatalogEntityService, CatalogEntityService>();
        services.AddScoped<IAttributeDefinitionService, AttributeDefinitionService>();
        services.AddScoped<IEntityTypeService, EntityTypeService>();
        services.AddValidatorsFromAssemblyContaining<CatalogEntityRequestValidator>();
        return services;
    }
}
