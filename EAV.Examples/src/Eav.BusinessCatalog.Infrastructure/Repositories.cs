using System.Globalization;
using System.Text;
using Dapper;
using Eav.BusinessCatalog.Application.Abstractions;
using Eav.BusinessCatalog.Domain;
using static Eav.BusinessCatalog.Infrastructure.SqliteMapping;

namespace Eav.BusinessCatalog.Infrastructure;

public sealed class SqliteEntityTypeReader(ISqliteConnectionFactory connectionFactory) : IEntityTypeReader
{
    public async Task<EntityType?> GetByKeyAsync(string key, CancellationToken cancellationToken)
    {
        using var connection = await connectionFactory.OpenConnectionAsync(cancellationToken);
        var row = await connection.QuerySingleOrDefaultAsync<EntityTypeRow>(
            "SELECT Id, Key, DisplayName, CreatedAtUtc, UpdatedAtUtc FROM EntityTypes WHERE Key = @Key;",
            new { Key = key });
        return row is null ? null : Map(row);
    }

    public async Task<IReadOnlyList<EntityType>> ListAsync(CancellationToken cancellationToken)
    {
        using var connection = await connectionFactory.OpenConnectionAsync(cancellationToken);
        var rows = await connection.QueryAsync<EntityTypeRow>(
            "SELECT Id, Key, DisplayName, CreatedAtUtc, UpdatedAtUtc FROM EntityTypes ORDER BY DisplayName;");
        return rows.Select(Map).ToArray();
    }

    private static EntityType Map(EntityTypeRow row) =>
        new(Guid.Parse(row.Id), row.Key, row.DisplayName, ParseUtc(row.CreatedAtUtc), ParseUtc(row.UpdatedAtUtc));

    private sealed record EntityTypeRow(string Id, string Key, string DisplayName, string CreatedAtUtc, string UpdatedAtUtc);
}

public sealed class SqliteAttributeDefinitionRepository(ISqliteConnectionFactory connectionFactory) : IAttributeDefinitionRepository
{
    public async Task<AttributeDefinition?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        using var connection = await connectionFactory.OpenConnectionAsync(cancellationToken);
        var row = await connection.QuerySingleOrDefaultAsync<AttributeDefinitionRow>($"{SelectSql} WHERE Id = @Id;", new { Id = id });
        return row is null ? null : Map(row);
    }

    public async Task<AttributeDefinition?> GetByKeyAsync(Guid entityTypeId, string key, CancellationToken cancellationToken)
    {
        using var connection = await connectionFactory.OpenConnectionAsync(cancellationToken);
        var row = await connection.QuerySingleOrDefaultAsync<AttributeDefinitionRow>($"{SelectSql} WHERE EntityTypeId = @EntityTypeId AND Key = @Key;", new { EntityTypeId = entityTypeId, Key = key });
        return row is null ? null : Map(row);
    }

    public async Task<IReadOnlyList<AttributeDefinition>> ListByEntityTypeAsync(Guid entityTypeId, bool activeOnly, CancellationToken cancellationToken)
    {
        using var connection = await connectionFactory.OpenConnectionAsync(cancellationToken);
        var sql = $"{SelectSql} WHERE EntityTypeId = @EntityTypeId" + (activeOnly ? " AND IsActive = 1" : "") + " ORDER BY Key;";
        var rows = await connection.QueryAsync<AttributeDefinitionRow>(sql, new { EntityTypeId = entityTypeId });
        return rows.Select(Map).ToArray();
    }

    public async Task<AttributeDefinition> CreateAsync(AttributeDefinition definition, CancellationToken cancellationToken)
    {
        using var connection = await connectionFactory.OpenConnectionAsync(cancellationToken);
        await connection.ExecuteAsync("""
            INSERT INTO AttributeDefinitions
                (Id, EntityTypeId, Key, DisplayName, Description, AttributeDataType, IsRequired, IsSearchable, IsUnique, IsActive, CreatedAtUtc, UpdatedAtUtc)
            VALUES
                (@Id, @EntityTypeId, @Key, @DisplayName, @Description, @AttributeDataType, @IsRequired, @IsSearchable, @IsUnique, @IsActive, @CreatedAtUtc, @UpdatedAtUtc);
            """, ToParams(definition));
        return definition;
    }

    public async Task<AttributeDefinition> UpdateAsync(AttributeDefinition definition, CancellationToken cancellationToken)
    {
        using var connection = await connectionFactory.OpenConnectionAsync(cancellationToken);
        await connection.ExecuteAsync("""
            UPDATE AttributeDefinitions
            SET DisplayName = @DisplayName,
                Description = @Description,
                AttributeDataType = @AttributeDataType,
                IsRequired = @IsRequired,
                IsSearchable = @IsSearchable,
                IsUnique = @IsUnique,
                IsActive = @IsActive,
                UpdatedAtUtc = @UpdatedAtUtc
            WHERE Id = @Id;
            """, ToParams(definition));
        return definition;
    }

    public async Task DeactivateAsync(Guid id, DateTime updatedAtUtc, CancellationToken cancellationToken)
    {
        using var connection = await connectionFactory.OpenConnectionAsync(cancellationToken);
        await connection.ExecuteAsync(
            "UPDATE AttributeDefinitions SET IsActive = 0, UpdatedAtUtc = @UpdatedAtUtc WHERE Id = @Id;",
            new { Id = id, UpdatedAtUtc = updatedAtUtc });
    }

    public async Task<bool> HasValuesAsync(Guid attributeDefinitionId, CancellationToken cancellationToken)
    {
        using var connection = await connectionFactory.OpenConnectionAsync(cancellationToken);
        return await connection.ExecuteScalarAsync<int>(
            "SELECT COUNT(1) FROM AttributeValues WHERE AttributeDefinitionId = @AttributeDefinitionId LIMIT 1;",
            new { AttributeDefinitionId = attributeDefinitionId }) > 0;
    }

    private static object ToParams(AttributeDefinition definition) => new
    {
        definition.Id,
        definition.EntityTypeId,
        definition.Key,
        definition.DisplayName,
        definition.Description,
        AttributeDataType = (int)definition.AttributeDataType,
        definition.IsRequired,
        definition.IsSearchable,
        definition.IsUnique,
        definition.IsActive,
        definition.CreatedAtUtc,
        definition.UpdatedAtUtc
    };

    private static AttributeDefinition Map(AttributeDefinitionRow row) =>
        new(
            Guid.Parse(row.Id),
            Guid.Parse(row.EntityTypeId),
            row.Key,
            row.DisplayName,
            row.Description,
            (AttributeDataType)(int)row.AttributeDataType,
            row.IsRequired != 0,
            row.IsSearchable != 0,
            row.IsUnique != 0,
            row.IsActive != 0,
            ParseUtc(row.CreatedAtUtc),
            ParseUtc(row.UpdatedAtUtc));

    private sealed record AttributeDefinitionRow(
        string Id,
        string EntityTypeId,
        string Key,
        string DisplayName,
        string? Description,
        long AttributeDataType,
        long IsRequired,
        long IsSearchable,
        long IsUnique,
        long IsActive,
        string CreatedAtUtc,
        string UpdatedAtUtc);

    private const string SelectSql = """
        SELECT Id, EntityTypeId, Key, DisplayName, Description, AttributeDataType, IsRequired, IsSearchable, IsUnique, IsActive, CreatedAtUtc, UpdatedAtUtc
        FROM AttributeDefinitions
        """;
}

public sealed class SqliteCatalogEntityRepository(ISqliteConnectionFactory connectionFactory) : ICatalogEntityRepository
{
    public async Task<CatalogEntity?> GetAsync(Guid id, Guid entityTypeId, CancellationToken cancellationToken)
    {
        using var connection = await connectionFactory.OpenConnectionAsync(cancellationToken);
        var row = await connection.QuerySingleOrDefaultAsync<CatalogEntityRow>(
            "SELECT Id, EntityTypeId, Name, CreatedAtUtc, UpdatedAtUtc FROM Entities WHERE Id = @Id AND EntityTypeId = @EntityTypeId;",
            new { Id = id, EntityTypeId = entityTypeId });
        return row is null ? null : Map(row);
    }

    public async Task<CatalogEntity> CreateAsync(CatalogEntity entity, IReadOnlyList<AttributeValue> values, CancellationToken cancellationToken)
    {
        using var connection = await connectionFactory.OpenConnectionAsync(cancellationToken);
        using var transaction = connection.BeginTransaction();
        await connection.ExecuteAsync(
            "INSERT INTO Entities (Id, EntityTypeId, Name, CreatedAtUtc, UpdatedAtUtc) VALUES (@Id, @EntityTypeId, @Name, @CreatedAtUtc, @UpdatedAtUtc);",
            entity,
            transaction);
        foreach (var value in values)
        {
            await InsertValueAsync(connection, transaction, value);
        }

        transaction.Commit();
        return entity;
    }

    public async Task<CatalogEntity> UpdateAsync(CatalogEntity entity, IReadOnlyList<AttributeValue> upsertValues, IReadOnlyList<Guid> removeAttributeDefinitionIds, CancellationToken cancellationToken)
    {
        using var connection = await connectionFactory.OpenConnectionAsync(cancellationToken);
        using var transaction = connection.BeginTransaction();
        await connection.ExecuteAsync(
            "UPDATE Entities SET Name = @Name, UpdatedAtUtc = @UpdatedAtUtc WHERE Id = @Id AND EntityTypeId = @EntityTypeId;",
            entity,
            transaction);

        foreach (var value in upsertValues)
        {
            await connection.ExecuteAsync("""
                INSERT INTO AttributeValues
                    (Id, EntityId, AttributeDefinitionId, ValueString, ValueInt, ValueDecimal, ValueBool, ValueDateTime, CreatedAtUtc, UpdatedAtUtc)
                VALUES
                    (@Id, @EntityId, @AttributeDefinitionId, @ValueString, @ValueInt, @ValueDecimal, @ValueBool, @ValueDateTime, @Now, @Now)
                ON CONFLICT(EntityId, AttributeDefinitionId) DO UPDATE SET
                    ValueString = excluded.ValueString,
                    ValueInt = excluded.ValueInt,
                    ValueDecimal = excluded.ValueDecimal,
                    ValueBool = excluded.ValueBool,
                    ValueDateTime = excluded.ValueDateTime,
                    UpdatedAtUtc = excluded.UpdatedAtUtc;
                """, ToValueParams(value), transaction);
        }

        foreach (var definitionId in removeAttributeDefinitionIds)
        {
            await connection.ExecuteAsync(
                "DELETE FROM AttributeValues WHERE EntityId = @EntityId AND AttributeDefinitionId = @AttributeDefinitionId;",
                new { EntityId = entity.Id, AttributeDefinitionId = definitionId },
                transaction);
        }

        transaction.Commit();
        return entity;
    }

    public async Task<bool> DeleteAsync(Guid id, Guid entityTypeId, CancellationToken cancellationToken)
    {
        using var connection = await connectionFactory.OpenConnectionAsync(cancellationToken);
        var affected = await connection.ExecuteAsync(
            "DELETE FROM Entities WHERE Id = @Id AND EntityTypeId = @EntityTypeId;",
            new { Id = id, EntityTypeId = entityTypeId });
        return affected > 0;
    }

    public async Task<bool> UniqueAttributeValueExistsAsync(Guid entityTypeId, Guid attributeDefinitionId, TypedAttributeValue value, Guid? excludingEntityId, CancellationToken cancellationToken)
    {
        using var connection = await connectionFactory.OpenConnectionAsync(cancellationToken);
        var column = ColumnFor(value.DataType);
        var parameterValue = StorageValue(value);
        var sql = $"""
            SELECT COUNT(1)
            FROM AttributeValues av
            INNER JOIN Entities e ON e.Id = av.EntityId
            WHERE e.EntityTypeId = @EntityTypeId
              AND av.AttributeDefinitionId = @AttributeDefinitionId
              AND av.{column} = @Value
              AND (@ExcludingEntityId IS NULL OR e.Id <> @ExcludingEntityId);
            """;
        return await connection.ExecuteScalarAsync<int>(sql, new { EntityTypeId = entityTypeId, AttributeDefinitionId = attributeDefinitionId, Value = parameterValue, ExcludingEntityId = excludingEntityId }) > 0;
    }

    private static Task InsertValueAsync(System.Data.IDbConnection connection, System.Data.IDbTransaction transaction, AttributeValue value) =>
        connection.ExecuteAsync("""
            INSERT INTO AttributeValues
                (Id, EntityId, AttributeDefinitionId, ValueString, ValueInt, ValueDecimal, ValueBool, ValueDateTime, CreatedAtUtc, UpdatedAtUtc)
            VALUES
                (@Id, @EntityId, @AttributeDefinitionId, @ValueString, @ValueInt, @ValueDecimal, @ValueBool, @ValueDateTime, @Now, @Now);
            """, ToValueParams(value), transaction);

    private static object ToValueParams(AttributeValue value) =>
        SqliteDatabaseInitializer.ToValueParams(value.Id, value.EntityId, value.AttributeDefinitionId, value.Value, value.UpdatedAtUtc);

    internal static string ColumnFor(AttributeDataType type) => type switch
    {
        AttributeDataType.String => "ValueString",
        AttributeDataType.Int => "ValueInt",
        AttributeDataType.Decimal => "ValueDecimal",
        AttributeDataType.Bool => "ValueBool",
        AttributeDataType.DateTime => "ValueDateTime",
        _ => throw new InvalidOperationException("Unsupported attribute data type.")
    };

    internal static object StorageValue(TypedAttributeValue value) => value.DataType switch
    {
        AttributeDataType.String => value.ValueString!,
        AttributeDataType.Int => value.ValueInt!.Value,
        AttributeDataType.Decimal => value.ValueDecimal!.Value.ToString(CultureInfo.InvariantCulture),
        AttributeDataType.Bool => value.ValueBool!.Value ? 1 : 0,
        AttributeDataType.DateTime => value.ValueDateTime!.Value.ToString("O", CultureInfo.InvariantCulture),
        _ => throw new InvalidOperationException("Unsupported attribute data type.")
    };
}

public sealed class SqliteEavQueryService(ISqliteConnectionFactory connectionFactory) : IEavQueryService
{
    public async Task<EntityDetails?> GetDetailsAsync(Guid entityTypeId, Guid entityId, CancellationToken cancellationToken)
    {
        using var connection = await connectionFactory.OpenConnectionAsync(cancellationToken);
        var entityRow = await connection.QuerySingleOrDefaultAsync<CatalogEntityRow>(
            "SELECT Id, EntityTypeId, Name, CreatedAtUtc, UpdatedAtUtc FROM Entities WHERE Id = @EntityId AND EntityTypeId = @EntityTypeId;",
            new { EntityId = entityId, EntityTypeId = entityTypeId });
        if (entityRow is null)
        {
            return null;
        }

        var entity = Map(entityRow);
        var attributes = await LoadAttributesAsync(connection, entity.Id);
        return new EntityDetails(entity, attributes);
    }

    public async Task<IReadOnlyList<EntityDetails>> ListAsync(Guid entityTypeId, IReadOnlyList<AttributeFilter> filters, CancellationToken cancellationToken)
    {
        using var connection = await connectionFactory.OpenConnectionAsync(cancellationToken);
        var parameters = new DynamicParameters();
        parameters.Add("EntityTypeId", entityTypeId);

        var sql = new StringBuilder("SELECT Id, EntityTypeId, Name, CreatedAtUtc, UpdatedAtUtc FROM Entities e WHERE e.EntityTypeId = @EntityTypeId");
        for (var i = 0; i < filters.Count; i++)
        {
            var filter = filters[i];
            var definitionParam = $"DefinitionId{i}";
            var valueParam = $"Value{i}";
            var column = SqliteCatalogEntityRepository.ColumnFor(filter.Definition.AttributeDataType);
            sql.Append($"""
                 AND EXISTS (
                    SELECT 1
                    FROM AttributeValues av{i}
                    WHERE av{i}.EntityId = e.Id
                      AND av{i}.AttributeDefinitionId = @{definitionParam}
                      AND av{i}.{column} = @{valueParam}
                )
                """);
            parameters.Add(definitionParam, filter.Definition.Id);
            parameters.Add(valueParam, SqliteCatalogEntityRepository.StorageValue(filter.Value));
        }

        sql.Append(" ORDER BY e.Name;");
        var entityRows = (await connection.QueryAsync<CatalogEntityRow>(sql.ToString(), parameters)).ToArray();
        var entities = entityRows.Select(Map).ToArray();
        var result = new List<EntityDetails>(entities.Length);
        foreach (var entity in entities)
        {
            result.Add(new EntityDetails(entity, await LoadAttributesAsync(connection, entity.Id)));
        }

        return result;
    }

    private static async Task<IReadOnlyDictionary<string, TypedAttributeValue>> LoadAttributesAsync(System.Data.IDbConnection connection, Guid entityId)
    {
        var rows = await connection.QueryAsync<AttributeValueRow>("""
            SELECT ad.Key,
                   ad.AttributeDataType,
                   av.ValueString,
                   av.ValueInt,
                   av.ValueDecimal,
                   av.ValueBool,
                   av.ValueDateTime
            FROM AttributeValues av
            INNER JOIN AttributeDefinitions ad ON ad.Id = av.AttributeDefinitionId
            WHERE av.EntityId = @EntityId AND ad.IsActive = 1
            ORDER BY ad.Key;
            """, new { EntityId = entityId });

        return rows.ToDictionary(
            x => x.Key,
            x => TypedAttributeValue.FromStorage(
                (AttributeDataType)(int)x.AttributeDataType,
                x.ValueString,
                x.ValueInt.HasValue ? (int)x.ValueInt.Value : null,
                x.ValueDecimal,
                x.ValueBool.HasValue ? x.ValueBool.Value != 0 : null,
                x.ValueDateTime is null ? null : ParseUtc(x.ValueDateTime)),
            StringComparer.Ordinal);
    }

    private sealed record AttributeValueRow(
        string Key,
        long AttributeDataType,
        string? ValueString,
        long? ValueInt,
        string? ValueDecimal,
        long? ValueBool,
        string? ValueDateTime);
}

internal sealed record CatalogEntityRow(string Id, string EntityTypeId, string Name, string CreatedAtUtc, string UpdatedAtUtc);

internal static class SqliteMapping
{
    public static CatalogEntity Map(CatalogEntityRow row) =>
        new(Guid.Parse(row.Id), Guid.Parse(row.EntityTypeId), row.Name, ParseUtc(row.CreatedAtUtc), ParseUtc(row.UpdatedAtUtc));

    public static DateTime ParseUtc(string value) =>
        DateTime.Parse(value, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal);
}
