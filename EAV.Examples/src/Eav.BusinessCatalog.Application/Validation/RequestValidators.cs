using Eav.BusinessCatalog.Application.Dtos;
using Eav.BusinessCatalog.Domain;
using FluentValidation;

namespace Eav.BusinessCatalog.Application.Validation;

public sealed class CatalogEntityRequestValidator : AbstractValidator<CatalogEntityRequest>
{
    public CatalogEntityRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Attributes).NotNull();
    }
}

public sealed class AttributeDefinitionRequestValidator : AbstractValidator<AttributeDefinitionRequest>
{
    public AttributeDefinitionRequestValidator()
    {
        RuleFor(x => x.EntityTypeKey).NotEmpty();
        RuleFor(x => x.Key)
            .NotEmpty()
            .Must(AttributeKey.IsValid)
            .WithMessage("Attribute key must be camelCase and contain only letters and digits.");
        RuleFor(x => x.DisplayName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.AttributeDataType).IsInEnum();
    }
}

public sealed class AttributeDefinitionUpdateRequestValidator : AbstractValidator<AttributeDefinitionUpdateRequest>
{
    public AttributeDefinitionUpdateRequestValidator()
    {
        RuleFor(x => x.DisplayName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.AttributeDataType).IsInEnum();
    }
}
