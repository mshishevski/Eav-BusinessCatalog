using System.Globalization;
using System.Text.Json;
using Eav.BusinessCatalog.Application.Common;
using Eav.BusinessCatalog.Domain;

namespace Eav.BusinessCatalog.Application.Services;

public interface IAttributeValueConverter
{
    TypedAttributeValue ConvertJson(AttributeDefinition definition, JsonElement element);
    TypedAttributeValue ConvertString(AttributeDefinition definition, string rawValue);
}

public sealed class AttributeValueConverter : IAttributeValueConverter
{
    public TypedAttributeValue ConvertJson(AttributeDefinition definition, JsonElement element)
    {
        if (element.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)
        {
            throw AppValidationException.From($"attributes.{definition.Key}", "Attribute value cannot be null.");
        }

        try
        {
            return definition.AttributeDataType switch
            {
                AttributeDataType.String when element.ValueKind == JsonValueKind.String => TypedAttributeValue.FromString(element.GetString()!),
                AttributeDataType.Int when element.ValueKind == JsonValueKind.Number && element.TryGetInt32(out var value) => TypedAttributeValue.FromInt(value),
                AttributeDataType.Decimal when element.ValueKind == JsonValueKind.Number && element.TryGetDecimal(out var value) => TypedAttributeValue.FromDecimal(value),
                AttributeDataType.Bool when element.ValueKind is JsonValueKind.True or JsonValueKind.False => TypedAttributeValue.FromBool(element.GetBoolean()),
                AttributeDataType.DateTime when element.ValueKind == JsonValueKind.String && DateTime.TryParse(element.GetString(), CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var value) => TypedAttributeValue.FromDateTime(value),
                _ => throw AppValidationException.From($"attributes.{definition.Key}", $"Value must be a valid {definition.AttributeDataType}.")
            };
        }
        catch (FormatException)
        {
            throw AppValidationException.From($"attributes.{definition.Key}", $"Value must be a valid {definition.AttributeDataType}.");
        }
    }

    public TypedAttributeValue ConvertString(AttributeDefinition definition, string rawValue)
    {
        var property = $"attribute.{definition.Key}";
        return definition.AttributeDataType switch
        {
            AttributeDataType.String => TypedAttributeValue.FromString(rawValue),
            AttributeDataType.Int when int.TryParse(rawValue, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value) => TypedAttributeValue.FromInt(value),
            AttributeDataType.Decimal when decimal.TryParse(rawValue, NumberStyles.Number, CultureInfo.InvariantCulture, out var value) => TypedAttributeValue.FromDecimal(value),
            AttributeDataType.Bool when bool.TryParse(rawValue, out var value) => TypedAttributeValue.FromBool(value),
            AttributeDataType.Bool when rawValue is "1" or "0" => TypedAttributeValue.FromBool(rawValue == "1"),
            AttributeDataType.DateTime when DateTime.TryParse(rawValue, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var value) => TypedAttributeValue.FromDateTime(value),
            _ => throw AppValidationException.From(property, $"Filter value must be a valid {definition.AttributeDataType}.")
        };
    }
}
