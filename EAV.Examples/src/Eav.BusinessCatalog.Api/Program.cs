using Eav.BusinessCatalog.Application;
using Eav.BusinessCatalog.Application.Abstractions;
using Eav.BusinessCatalog.Application.Common;
using Eav.BusinessCatalog.Application.Dtos;
using Eav.BusinessCatalog.Application.Services;
using Eav.BusinessCatalog.Infrastructure;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);

builder.Logging.ClearProviders();
builder.Logging.AddConsole();

builder.Services.AddProblemDetails();
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
});
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

var app = builder.Build();

app.UseExceptionHandler(exceptionApp =>
{
    exceptionApp.Run(async context =>
    {
        var exception = context.Features.Get<IExceptionHandlerFeature>()?.Error;
        var problem = exception switch
        {
            AppValidationException validation => new ValidationProblemDetails(validation.Errors.ToDictionary(x => x.Key, x => x.Value))
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Validation failed"
            },
            NotFoundException notFound => new ProblemDetails
            {
                Status = StatusCodes.Status404NotFound,
                Title = "Resource not found",
                Detail = notFound.Message
            },
            ConflictException conflict => new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "Conflict",
                Detail = conflict.Message
            },
            _ => new ProblemDetails
            {
                Status = StatusCodes.Status500InternalServerError,
                Title = "Internal server error",
                Detail = app.Environment.IsDevelopment() ? exception?.Message : "An unexpected error occurred."
            }
        };

        context.Response.StatusCode = problem.Status ?? StatusCodes.Status500InternalServerError;
        await context.Response.WriteAsJsonAsync(problem);
    });
});

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

await using (var scope = app.Services.CreateAsyncScope())
{
    var initializer = scope.ServiceProvider.GetRequiredService<IDatabaseInitializer>();
    await initializer.InitializeAsync(CancellationToken.None);
}

app.MapGet("/", () => Results.Redirect("/swagger")).ExcludeFromDescription();

MapCatalogEndpoints(app, "/api/products", "product", "Products");
MapCatalogEndpoints(app, "/api/business-partners", "businessPartner", "Business Partners");
MapAdminEndpoints(app);

app.Run();

static void MapCatalogEndpoints(WebApplication app, string route, string entityTypeKey, string tag)
{
    var group = app.MapGroup(route).WithTags(tag);

    group.MapPost("/", async (CatalogEntityRequest request, ICatalogEntityService service, CancellationToken cancellationToken) =>
    {
        var response = await service.CreateAsync(entityTypeKey, request, cancellationToken);
        return Results.Created($"{route}/{response.Id}", response);
    })
    .WithName($"Create{tag.Replace(" ", string.Empty)}")
    .Produces<CatalogEntityResponse>(StatusCodes.Status201Created)
    .ProducesValidationProblem()
    .ProducesProblem(StatusCodes.Status409Conflict);

    group.MapGet("/{id:guid}", async (Guid id, ICatalogEntityService service, CancellationToken cancellationToken) =>
        Results.Ok(await service.GetAsync(entityTypeKey, id, cancellationToken)))
        .WithName($"Get{tag.Replace(" ", string.Empty)}ById")
        .Produces<CatalogEntityResponse>()
        .ProducesProblem(StatusCodes.Status404NotFound);

    group.MapGet("/", async (HttpRequest request, ICatalogEntityService service, CancellationToken cancellationToken) =>
    {
        var filters = ExtractAttributeFilters(request);
        return Results.Ok(await service.ListAsync(entityTypeKey, filters, cancellationToken));
    })
    .WithName($"List{tag.Replace(" ", string.Empty)}")
    .Produces<CatalogEntityListResponse>()
    .ProducesValidationProblem();

    group.MapPut("/{id:guid}", async (Guid id, CatalogEntityRequest request, ICatalogEntityService service, CancellationToken cancellationToken) =>
        Results.Ok(await service.UpdateAsync(entityTypeKey, id, request, cancellationToken)))
        .WithName($"Update{tag.Replace(" ", string.Empty)}")
        .Produces<CatalogEntityResponse>()
        .ProducesValidationProblem()
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status409Conflict);

    group.MapDelete("/{id:guid}", async (Guid id, ICatalogEntityService service, CancellationToken cancellationToken) =>
    {
        await service.DeleteAsync(entityTypeKey, id, cancellationToken);
        return Results.NoContent();
    })
    .WithName($"Delete{tag.Replace(" ", string.Empty)}")
    .Produces(StatusCodes.Status204NoContent)
    .ProducesProblem(StatusCodes.Status404NotFound);
}

static void MapAdminEndpoints(WebApplication app)
{
    var group = app.MapGroup("/api/admin").WithTags("Admin");

    group.MapGet("/entity-types", async (IEntityTypeService service, CancellationToken cancellationToken) =>
        Results.Ok(await service.ListAsync(cancellationToken)))
        .WithName("ListEntityTypes")
        .Produces<IReadOnlyList<EntityTypeResponse>>();

    group.MapGet("/attribute-definitions", async (string entityType, IAttributeDefinitionService service, CancellationToken cancellationToken) =>
        Results.Ok(await service.ListAsync(entityType, cancellationToken)))
        .WithName("ListAttributeDefinitions")
        .Produces<IReadOnlyList<AttributeDefinitionResponse>>()
        .ProducesValidationProblem();

    group.MapGet("/attribute-definitions/{id:guid}", async (Guid id, IAttributeDefinitionService service, CancellationToken cancellationToken) =>
        Results.Ok(await service.GetAsync(id, cancellationToken)))
        .WithName("GetAttributeDefinition")
        .Produces<AttributeDefinitionResponse>()
        .ProducesProblem(StatusCodes.Status404NotFound);

    group.MapPost("/attribute-definitions", async (AttributeDefinitionRequest request, IAttributeDefinitionService service, CancellationToken cancellationToken) =>
    {
        var response = await service.CreateAsync(request, cancellationToken);
        return Results.Created($"/api/admin/attribute-definitions/{response.Id}", response);
    })
    .WithName("CreateAttributeDefinition")
    .Produces<AttributeDefinitionResponse>(StatusCodes.Status201Created)
    .ProducesValidationProblem()
    .ProducesProblem(StatusCodes.Status409Conflict);

    group.MapPut("/attribute-definitions/{id:guid}", async (Guid id, AttributeDefinitionUpdateRequest request, IAttributeDefinitionService service, CancellationToken cancellationToken) =>
        Results.Ok(await service.UpdateAsync(id, request, cancellationToken)))
        .WithName("UpdateAttributeDefinition")
        .Produces<AttributeDefinitionResponse>()
        .ProducesValidationProblem()
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status409Conflict);

    group.MapDelete("/attribute-definitions/{id:guid}", async (Guid id, IAttributeDefinitionService service, CancellationToken cancellationToken) =>
    {
        await service.DeactivateAsync(id, cancellationToken);
        return Results.NoContent();
    })
    .WithName("DeactivateAttributeDefinition")
    .Produces(StatusCodes.Status204NoContent)
    .ProducesProblem(StatusCodes.Status404NotFound);
}

static IReadOnlyDictionary<string, string> ExtractAttributeFilters(HttpRequest request)
{
    var filters = new Dictionary<string, string>(StringComparer.Ordinal);
    foreach (var (key, value) in request.Query)
    {
        if (!key.StartsWith("attribute.", StringComparison.Ordinal))
        {
            continue;
        }

        var attributeKey = key["attribute.".Length..];
        filters[attributeKey] = value.ToString();
    }

    return filters;
}

public partial class Program;
