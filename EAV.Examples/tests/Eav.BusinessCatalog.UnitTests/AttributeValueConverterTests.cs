using System.Text.Json;
using Eav.BusinessCatalog.Application.Common;
using Eav.BusinessCatalog.Application.Services;
using Eav.BusinessCatalog.Domain;
using FluentAssertions;

namespace Eav.BusinessCatalog.UnitTests;

public sealed class AttributeValueConverterTests
{
    private readonly AttributeValueConverter _converter = new();

    [Theory]
    [InlineData("\"VoltPro\"", AttributeDataType.String, "VoltPro")]
    [InlineData("42", AttributeDataType.Int, 42)]
    [InlineData("49.99", AttributeDataType.Decimal, 49.99)]
    [InlineData("true", AttributeDataType.Bool, true)]
    [InlineData("\"2026-01-01T00:00:00Z\"", AttributeDataType.DateTime, "2026-01-01T00:00:00Z")]
    public void ConvertJson_accepts_matching_json_type(string json, AttributeDataType type, object expected)
    {
        var definition = Definition("sample", type);
        using var document = JsonDocument.Parse(json);

        var value = _converter.ConvertJson(definition, document.RootElement);

        value.DataType.Should().Be(type);
        if (type == AttributeDataType.DateTime)
        {
            value.ToJsonValue().Should().Be(DateTime.Parse((string)expected).ToUniversalTime());
        }
        else
        {
            value.ToJsonValue().Should().Be(expected);
        }
    }

    [Fact]
    public void ConvertJson_rejects_mismatched_json_type()
    {
        var definition = Definition("price", AttributeDataType.Decimal);
        using var document = JsonDocument.Parse("\"not-a-number\"");

        var act = () => _converter.ConvertJson(definition, document.RootElement);

        act.Should().Throw<AppValidationException>()
            .Which.Errors.Should().ContainKey("attributes.price");
    }

    [Theory]
    [InlineData("brand", true)]
    [InlineData("weightKg", true)]
    [InlineData("Brand", false)]
    [InlineData("brand-name", false)]
    [InlineData("", false)]
    public void Attribute_keys_must_be_camel_case(string key, bool expected)
    {
        AttributeKey.IsValid(key).Should().Be(expected);
    }

    [Fact]
    public void TypedAttributeValue_tracks_exactly_one_storage_column()
    {
        var value = TypedAttributeValue.FromDecimal(10.25m);

        value.PopulatedColumnCount.Should().Be(1);
        value.ValueDecimal.Should().Be(10.25m);
    }

    private static AttributeDefinition Definition(string key, AttributeDataType type) =>
        new(Guid.NewGuid(), Guid.NewGuid(), key, key, null, type, true, true, false, true, DateTime.UtcNow, DateTime.UtcNow);
}
