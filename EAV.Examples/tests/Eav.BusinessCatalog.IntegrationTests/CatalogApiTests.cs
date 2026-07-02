using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;

namespace Eav.BusinessCatalog.IntegrationTests;

public sealed class CatalogApiTests : IClassFixture<ApiFactory>
{
    private readonly HttpClient _client;

    public CatalogApiTests(ApiFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Product_crud_and_filtering_work()
    {
        var create = await _client.PostAsJsonAsync("/api/products", new
        {
            name = "Test Cable",
            attributes = new
            {
                sku = "TEST-CAB-001",
                brand = "VoltPro",
                price = 77.25m,
                weightKg = 0.50m,
                isActive = true,
                releaseDate = "2026-01-01T00:00:00Z"
            }
        });
        create.StatusCode.Should().Be(HttpStatusCode.Created, await create.Content.ReadAsStringAsync());
        var created = await ReadJsonAsync(create);
        var id = created.RootElement.GetProperty("id").GetGuid();

        var get = await _client.GetAsync($"/api/products/{id}");
        get.StatusCode.Should().Be(HttpStatusCode.OK);
        var fetched = await ReadJsonAsync(get);
        fetched.RootElement.GetProperty("attributes").GetProperty("sku").GetString().Should().Be("TEST-CAB-001");

        var filter = await _client.GetAsync("/api/products?attribute.brand=VoltPro&attribute.isActive=true");
        filter.StatusCode.Should().Be(HttpStatusCode.OK);
        var filtered = await ReadJsonAsync(filter);
        filtered.RootElement.GetProperty("count").GetInt32().Should().BeGreaterThan(0);

        var update = await _client.PutAsJsonAsync($"/api/products/{id}", new
        {
            name = "Updated Test Cable",
            attributes = new
            {
                sku = "TEST-CAB-001",
                brand = "VoltPro",
                price = 80.00m,
                isActive = true
            }
        });
        update.StatusCode.Should().Be(HttpStatusCode.OK);
        var updated = await ReadJsonAsync(update);
        updated.RootElement.GetProperty("name").GetString().Should().Be("Updated Test Cable");
        updated.RootElement.GetProperty("attributes").TryGetProperty("weightKg", out _).Should().BeFalse();

        var delete = await _client.DeleteAsync($"/api/products/{id}");
        delete.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var missing = await _client.GetAsync($"/api/products/{id}");
        missing.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Business_partner_crud_and_filtering_work()
    {
        var create = await _client.PostAsJsonAsync("/api/business-partners", new
        {
            name = "Globex Corp",
            attributes = new
            {
                businessName = "Globex Corp",
                taxNumber = "MK555000111",
                segment = "Enterprise",
                country = "MK",
                isActive = true,
                createdOn = "2026-04-01T00:00:00Z"
            }
        });
        create.StatusCode.Should().Be(HttpStatusCode.Created, await create.Content.ReadAsStringAsync());
        var created = await ReadJsonAsync(create);
        var id = created.RootElement.GetProperty("id").GetGuid();

        (await _client.GetAsync($"/api/business-partners/{id}")).StatusCode.Should().Be(HttpStatusCode.OK);

        var filter = await _client.GetAsync("/api/business-partners?attribute.segment=Enterprise&attribute.country=MK");
        filter.StatusCode.Should().Be(HttpStatusCode.OK);
        var filtered = await ReadJsonAsync(filter);
        filtered.RootElement.GetProperty("count").GetInt32().Should().BeGreaterThan(0);

        var update = await _client.PutAsJsonAsync($"/api/business-partners/{id}", new
        {
            name = "Globex Updated",
            attributes = new
            {
                businessName = "Globex Updated",
                taxNumber = "MK555000111",
                segment = "Enterprise",
                country = "MK",
                isActive = false,
                createdOn = "2026-04-01T00:00:00Z"
            }
        });
        update.StatusCode.Should().Be(HttpStatusCode.OK);

        (await _client.DeleteAsync($"/api/business-partners/{id}")).StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task Validation_and_unique_attribute_errors_return_expected_status_codes()
    {
        var unknown = await _client.PostAsJsonAsync("/api/products", new
        {
            name = "Invalid Product",
            attributes = new
            {
                sku = "INVALID-001",
                brand = "VoltPro",
                price = 10.00m,
                isActive = true,
                unsupported = "nope"
            }
        });
        unknown.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var missingRequired = await _client.PostAsJsonAsync("/api/products", new
        {
            name = "Missing SKU",
            attributes = new
            {
                brand = "VoltPro",
                price = 10.00m,
                isActive = true
            }
        });
        missingRequired.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var duplicate = await _client.PostAsJsonAsync("/api/products", new
        {
            name = "Duplicate SKU",
            attributes = new
            {
                sku = "CAB-001",
                brand = "VoltPro",
                price = 10.00m,
                isActive = true
            }
        });
        duplicate.StatusCode.Should().Be(HttpStatusCode.Conflict);

        var invalidFilter = await _client.GetAsync("/api/products?attribute.price=not-a-decimal");
        invalidFilter.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Attribute_definition_admin_endpoints_work()
    {
        var key = $"color{Guid.NewGuid():N}"[..12];
        var create = await _client.PostAsJsonAsync("/api/admin/attribute-definitions", new
        {
            entityTypeKey = "product",
            key,
            displayName = "Color",
            description = "Visible product color",
            attributeDataType = "String",
            isRequired = false,
            isSearchable = true,
            isUnique = false
        });
        create.StatusCode.Should().Be(HttpStatusCode.Created, await create.Content.ReadAsStringAsync());
        var created = await ReadJsonAsync(create);
        var id = created.RootElement.GetProperty("id").GetGuid();

        (await _client.GetAsync($"/api/admin/attribute-definitions/{id}")).StatusCode.Should().Be(HttpStatusCode.OK);

        var list = await _client.GetAsync("/api/admin/attribute-definitions?entityType=product");
        list.StatusCode.Should().Be(HttpStatusCode.OK);

        var update = await _client.PutAsJsonAsync($"/api/admin/attribute-definitions/{id}", new
        {
            displayName = "Product Color",
            description = "Visible product color",
            attributeDataType = "String",
            isRequired = false,
            isSearchable = true,
            isUnique = false,
            isActive = true
        });
        update.StatusCode.Should().Be(HttpStatusCode.OK);

        (await _client.DeleteAsync($"/api/admin/attribute-definitions/{id}")).StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    private static async Task<JsonDocument> ReadJsonAsync(HttpResponseMessage response)
    {
        var stream = await response.Content.ReadAsStreamAsync();
        return await JsonDocument.ParseAsync(stream);
    }
}
