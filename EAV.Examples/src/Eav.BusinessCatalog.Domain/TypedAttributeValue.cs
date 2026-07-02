using System.Globalization;

namespace Eav.BusinessCatalog.Domain;

public sealed record TypedAttributeValue
{
    private TypedAttributeValue(AttributeDataType dataType, string? stringValue, int? intValue, decimal? decimalValue, bool? boolValue, DateTime? dateTimeValue)
    {
        DataType = dataType;
        ValueString = stringValue;
        ValueInt = intValue;
        ValueDecimal = decimalValue;
        ValueBool = boolValue;
        ValueDateTime = dateTimeValue;

        if (PopulatedColumnCount != 1)
        {
            throw new DomainException("Exactly one typed value column must be populated.");
        }
    }

    public AttributeDataType DataType { get; }
    public string? ValueString { get; }
    public int? ValueInt { get; }
    public decimal? ValueDecimal { get; }
    public bool? ValueBool { get; }
    public DateTime? ValueDateTime { get; }

    public int PopulatedColumnCount =>
        (ValueString is not null ? 1 : 0) +
        (ValueInt is not null ? 1 : 0) +
        (ValueDecimal is not null ? 1 : 0) +
        (ValueBool is not null ? 1 : 0) +
        (ValueDateTime is not null ? 1 : 0);

    public static TypedAttributeValue FromString(string value) => new(AttributeDataType.String, value, null, null, null, null);
    public static TypedAttributeValue FromInt(int value) => new(AttributeDataType.Int, null, value, null, null, null);
    public static TypedAttributeValue FromDecimal(decimal value) => new(AttributeDataType.Decimal, null, null, value, null, null);
    public static TypedAttributeValue FromBool(bool value) => new(AttributeDataType.Bool, null, null, null, value, null);
    public static TypedAttributeValue FromDateTime(DateTime value) => new(AttributeDataType.DateTime, null, null, null, null, NormalizeUtc(value));

    public static TypedAttributeValue FromStorage(AttributeDataType dataType, string? valueString, int? valueInt, string? valueDecimal, bool? valueBool, DateTime? valueDateTime)
    {
        return dataType switch
        {
            AttributeDataType.String => FromString(valueString ?? throw new DomainException("Missing string attribute value.")),
            AttributeDataType.Int => FromInt(valueInt ?? throw new DomainException("Missing int attribute value.")),
            AttributeDataType.Decimal => FromDecimal(decimal.Parse(valueDecimal ?? throw new DomainException("Missing decimal attribute value."), CultureInfo.InvariantCulture)),
            AttributeDataType.Bool => FromBool(valueBool ?? throw new DomainException("Missing bool attribute value.")),
            AttributeDataType.DateTime => FromDateTime(valueDateTime ?? throw new DomainException("Missing DateTime attribute value.")),
            _ => throw new DomainException("Unsupported attribute data type.")
        };
    }

    public object ToJsonValue() => DataType switch
    {
        AttributeDataType.String => ValueString!,
        AttributeDataType.Int => ValueInt!.Value,
        AttributeDataType.Decimal => ValueDecimal!.Value,
        AttributeDataType.Bool => ValueBool!.Value,
        AttributeDataType.DateTime => ValueDateTime!.Value,
        _ => throw new DomainException("Unsupported attribute data type.")
    };

    public string ToComparableString() => DataType switch
    {
        AttributeDataType.String => ValueString!,
        AttributeDataType.Int => ValueInt!.Value.ToString(CultureInfo.InvariantCulture),
        AttributeDataType.Decimal => ValueDecimal!.Value.ToString(CultureInfo.InvariantCulture),
        AttributeDataType.Bool => ValueBool!.Value ? "1" : "0",
        AttributeDataType.DateTime => ValueDateTime!.Value.ToString("O", CultureInfo.InvariantCulture),
        _ => throw new DomainException("Unsupported attribute data type.")
    };

    private static DateTime NormalizeUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
    };
}
