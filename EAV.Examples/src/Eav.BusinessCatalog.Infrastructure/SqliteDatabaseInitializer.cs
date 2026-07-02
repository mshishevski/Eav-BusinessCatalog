using System.Globalization;
using Dapper;
using Eav.BusinessCatalog.Application.Abstractions;
using Eav.BusinessCatalog.Domain;

namespace Eav.BusinessCatalog.Infrastructure;

public sealed class SqliteDatabaseInitializer(ISqliteConnectionFactory connectionFactory) : IDatabaseInitializer
{
    public async Task InitializeAsync(CancellationToken cancellationToken)
    {
        using var connection = await connectionFactory.OpenConnectionAsync(cancellationToken);
        await connection.ExecuteAsync(SchemaSql);
        await SeedAsync(connection, cancellationToken);
    }

    private static async Task SeedAsync(System.Data.IDbConnection connection, CancellationToken cancellationToken)
    {
        var count = await connection.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM EntityTypes;");
        if (count > 0)
        {
            return;
        }

        var now = DateTime.UtcNow;
        var productTypeId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var partnerTypeId = Guid.Parse("22222222-2222-2222-2222-222222222222");

        await connection.ExecuteAsync(
            "INSERT INTO EntityTypes (Id, Key, DisplayName, CreatedAtUtc, UpdatedAtUtc) VALUES (@Id, @Key, @DisplayName, @Now, @Now);",
            new[]
            {
                new { Id = productTypeId, Key = "product", DisplayName = "Product", Now = now },
                new { Id = partnerTypeId, Key = "businessPartner", DisplayName = "Business Partner", Now = now }
            });

        var definitions = new[]
        {
            Definition(productTypeId, "aaaaaaaa-0001-0000-0000-000000000001", "sku", "SKU", AttributeDataType.String, true, true, true),
            Definition(productTypeId, "aaaaaaaa-0002-0000-0000-000000000002", "brand", "Brand", AttributeDataType.String, true, true, false),
            Definition(productTypeId, "aaaaaaaa-0003-0000-0000-000000000003", "price", "Price", AttributeDataType.Decimal, true, true, false),
            Definition(productTypeId, "aaaaaaaa-0004-0000-0000-000000000004", "weightKg", "Weight (kg)", AttributeDataType.Decimal, false, true, false),
            Definition(productTypeId, "aaaaaaaa-0005-0000-0000-000000000005", "isActive", "Is Active", AttributeDataType.Bool, true, true, false),
            Definition(productTypeId, "aaaaaaaa-0006-0000-0000-000000000006", "releaseDate", "Release Date", AttributeDataType.DateTime, false, true, false),
            Definition(partnerTypeId, "bbbbbbbb-0001-0000-0000-000000000001", "businessName", "Business Name", AttributeDataType.String, true, true, false),
            Definition(partnerTypeId, "bbbbbbbb-0002-0000-0000-000000000002", "taxNumber", "Tax Number", AttributeDataType.String, true, true, true),
            Definition(partnerTypeId, "bbbbbbbb-0003-0000-0000-000000000003", "segment", "Segment", AttributeDataType.String, true, true, false),
            Definition(partnerTypeId, "bbbbbbbb-0004-0000-0000-000000000004", "country", "Country", AttributeDataType.String, true, true, false),
            Definition(partnerTypeId, "bbbbbbbb-0005-0000-0000-000000000005", "isActive", "Is Active", AttributeDataType.Bool, true, true, false),
            Definition(partnerTypeId, "bbbbbbbb-0006-0000-0000-000000000006", "createdOn", "Created On", AttributeDataType.DateTime, true, true, false)
        };

        await connection.ExecuteAsync("""
            INSERT INTO AttributeDefinitions
                (Id, EntityTypeId, Key, DisplayName, Description, AttributeDataType, IsRequired, IsSearchable, IsUnique, IsActive, CreatedAtUtc, UpdatedAtUtc)
            VALUES
                (@Id, @EntityTypeId, @Key, @DisplayName, @Description, @AttributeDataType, @IsRequired, @IsSearchable, @IsUnique, 1, @Now, @Now);
            """, definitions.Select(d => new
            {
                d.Id,
                d.EntityTypeId,
                d.Key,
                d.DisplayName,
                Description = (string?)null,
                AttributeDataType = (int)d.Type,
                d.IsRequired,
                d.IsSearchable,
                d.IsUnique,
                Now = now
            }));

        await SeedEntityAsync(connection, productTypeId, "Premium Charging Cable", new Dictionary<string, TypedAttributeValue>
        {
            ["sku"] = TypedAttributeValue.FromString("CAB-001"),
            ["brand"] = TypedAttributeValue.FromString("VoltPro"),
            ["price"] = TypedAttributeValue.FromDecimal(49.99m),
            ["weightKg"] = TypedAttributeValue.FromDecimal(0.45m),
            ["isActive"] = TypedAttributeValue.FromBool(true),
            ["releaseDate"] = TypedAttributeValue.FromDateTime(new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc))
        }, definitions, now);

        await SeedEntityAsync(connection, productTypeId, "Office Docking Station", new Dictionary<string, TypedAttributeValue>
        {
            ["sku"] = TypedAttributeValue.FromString("DOCK-200"),
            ["brand"] = TypedAttributeValue.FromString("DeskHub"),
            ["price"] = TypedAttributeValue.FromDecimal(129.50m),
            ["weightKg"] = TypedAttributeValue.FromDecimal(1.20m),
            ["isActive"] = TypedAttributeValue.FromBool(true)
        }, definitions, now);

        await SeedEntityAsync(connection, productTypeId, "Legacy Adapter", new Dictionary<string, TypedAttributeValue>
        {
            ["sku"] = TypedAttributeValue.FromString("ADP-OLD"),
            ["brand"] = TypedAttributeValue.FromString("VoltPro"),
            ["price"] = TypedAttributeValue.FromDecimal(19.99m),
            ["isActive"] = TypedAttributeValue.FromBool(false)
        }, definitions, now);

        await SeedEntityAsync(connection, partnerTypeId, "ACME Ltd", new Dictionary<string, TypedAttributeValue>
        {
            ["businessName"] = TypedAttributeValue.FromString("ACME Ltd"),
            ["taxNumber"] = TypedAttributeValue.FromString("MK123456789"),
            ["segment"] = TypedAttributeValue.FromString("Enterprise"),
            ["country"] = TypedAttributeValue.FromString("MK"),
            ["isActive"] = TypedAttributeValue.FromBool(true),
            ["createdOn"] = TypedAttributeValue.FromDateTime(new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc))
        }, definitions, now);

        await SeedEntityAsync(connection, partnerTypeId, "Northwind Traders", new Dictionary<string, TypedAttributeValue>
        {
            ["businessName"] = TypedAttributeValue.FromString("Northwind Traders"),
            ["taxNumber"] = TypedAttributeValue.FromString("US987654321"),
            ["segment"] = TypedAttributeValue.FromString("SMB"),
            ["country"] = TypedAttributeValue.FromString("US"),
            ["isActive"] = TypedAttributeValue.FromBool(true),
            ["createdOn"] = TypedAttributeValue.FromDateTime(new DateTime(2026, 2, 15, 0, 0, 0, DateTimeKind.Utc))
        }, definitions, now);

        await SeedEntityAsync(connection, partnerTypeId, "Contoso Retail", new Dictionary<string, TypedAttributeValue>
        {
            ["businessName"] = TypedAttributeValue.FromString("Contoso Retail"),
            ["taxNumber"] = TypedAttributeValue.FromString("DE112233445"),
            ["segment"] = TypedAttributeValue.FromString("Retail"),
            ["country"] = TypedAttributeValue.FromString("DE"),
            ["isActive"] = TypedAttributeValue.FromBool(false),
            ["createdOn"] = TypedAttributeValue.FromDateTime(new DateTime(2026, 3, 10, 0, 0, 0, DateTimeKind.Utc))
        }, definitions, now);
    }

    private static async Task SeedEntityAsync(System.Data.IDbConnection connection, Guid entityTypeId, string name, Dictionary<string, TypedAttributeValue> attributes, SeedDefinition[] definitions, DateTime now)
    {
        var entityId = Guid.NewGuid();
        await connection.ExecuteAsync(
            "INSERT INTO Entities (Id, EntityTypeId, Name, CreatedAtUtc, UpdatedAtUtc) VALUES (@Id, @EntityTypeId, @Name, @Now, @Now);",
            new { Id = entityId, EntityTypeId = entityTypeId, Name = name, Now = now });

        foreach (var (key, value) in attributes)
        {
            var definition = definitions.Single(d => d.EntityTypeId == entityTypeId && d.Key == key);
            await connection.ExecuteAsync("""
                INSERT INTO AttributeValues
                    (Id, EntityId, AttributeDefinitionId, ValueString, ValueInt, ValueDecimal, ValueBool, ValueDateTime, CreatedAtUtc, UpdatedAtUtc)
                VALUES
                    (@Id, @EntityId, @AttributeDefinitionId, @ValueString, @ValueInt, @ValueDecimal, @ValueBool, @ValueDateTime, @Now, @Now);
                """, ToValueParams(Guid.NewGuid(), entityId, definition.Id, value, now));
        }
    }

    internal static object ToValueParams(Guid id, Guid entityId, Guid definitionId, TypedAttributeValue value, DateTime now) => new
    {
        Id = id,
        EntityId = entityId,
        AttributeDefinitionId = definitionId,
        value.ValueString,
        value.ValueInt,
        ValueDecimal = value.ValueDecimal?.ToString(CultureInfo.InvariantCulture),
        ValueBool = value.ValueBool.HasValue ? (int?)(value.ValueBool.Value ? 1 : 0) : null,
        ValueDateTime = value.ValueDateTime?.ToString("O", CultureInfo.InvariantCulture),
        Now = now
    };

    private static SeedDefinition Definition(Guid entityTypeId, string id, string key, string displayName, AttributeDataType type, bool required, bool searchable, bool unique) =>
        new(Guid.Parse(id), entityTypeId, key, displayName, type, required, searchable, unique);

    private sealed record SeedDefinition(Guid Id, Guid EntityTypeId, string Key, string DisplayName, AttributeDataType Type, bool IsRequired, bool IsSearchable, bool IsUnique);

    private const string SchemaSql = """
        CREATE TABLE IF NOT EXISTS EntityTypes (
            Id TEXT PRIMARY KEY,
            Key TEXT NOT NULL UNIQUE,
            DisplayName TEXT NOT NULL,
            CreatedAtUtc TEXT NOT NULL,
            UpdatedAtUtc TEXT NOT NULL
        );

        CREATE TABLE IF NOT EXISTS Entities (
            Id TEXT PRIMARY KEY,
            EntityTypeId TEXT NOT NULL REFERENCES EntityTypes(Id),
            Name TEXT NOT NULL,
            CreatedAtUtc TEXT NOT NULL,
            UpdatedAtUtc TEXT NOT NULL
        );

        CREATE TABLE IF NOT EXISTS AttributeDefinitions (
            Id TEXT PRIMARY KEY,
            EntityTypeId TEXT NOT NULL REFERENCES EntityTypes(Id),
            Key TEXT NOT NULL,
            DisplayName TEXT NOT NULL,
            Description TEXT NULL,
            AttributeDataType INTEGER NOT NULL,
            IsRequired INTEGER NOT NULL,
            IsSearchable INTEGER NOT NULL,
            IsUnique INTEGER NOT NULL,
            IsActive INTEGER NOT NULL,
            CreatedAtUtc TEXT NOT NULL,
            UpdatedAtUtc TEXT NOT NULL,
            UNIQUE(EntityTypeId, Key)
        );

        CREATE TABLE IF NOT EXISTS AttributeValues (
            Id TEXT PRIMARY KEY,
            EntityId TEXT NOT NULL REFERENCES Entities(Id) ON DELETE CASCADE,
            AttributeDefinitionId TEXT NOT NULL REFERENCES AttributeDefinitions(Id),
            ValueString TEXT NULL,
            ValueInt INTEGER NULL,
            ValueDecimal TEXT NULL,
            ValueBool INTEGER NULL,
            ValueDateTime TEXT NULL,
            CreatedAtUtc TEXT NOT NULL,
            UpdatedAtUtc TEXT NOT NULL,
            UNIQUE(EntityId, AttributeDefinitionId),
            CHECK (
                (CASE WHEN ValueString IS NOT NULL THEN 1 ELSE 0 END) +
                (CASE WHEN ValueInt IS NOT NULL THEN 1 ELSE 0 END) +
                (CASE WHEN ValueDecimal IS NOT NULL THEN 1 ELSE 0 END) +
                (CASE WHEN ValueBool IS NOT NULL THEN 1 ELSE 0 END) +
                (CASE WHEN ValueDateTime IS NOT NULL THEN 1 ELSE 0 END) = 1
            )
        );

        CREATE INDEX IF NOT EXISTS IX_Entities_EntityTypeId ON Entities(EntityTypeId);
        CREATE INDEX IF NOT EXISTS IX_AttributeDefinitions_EntityTypeId_Key ON AttributeDefinitions(EntityTypeId, Key);
        CREATE INDEX IF NOT EXISTS IX_AttributeValues_AttributeDefinitionId ON AttributeValues(AttributeDefinitionId);
        CREATE INDEX IF NOT EXISTS IX_AttributeValues_String ON AttributeValues(AttributeDefinitionId, ValueString);
        CREATE INDEX IF NOT EXISTS IX_AttributeValues_Int ON AttributeValues(AttributeDefinitionId, ValueInt);
        CREATE INDEX IF NOT EXISTS IX_AttributeValues_Decimal ON AttributeValues(AttributeDefinitionId, ValueDecimal);
        CREATE INDEX IF NOT EXISTS IX_AttributeValues_Bool ON AttributeValues(AttributeDefinitionId, ValueBool);
        CREATE INDEX IF NOT EXISTS IX_AttributeValues_DateTime ON AttributeValues(AttributeDefinitionId, ValueDateTime);
        """;
}
