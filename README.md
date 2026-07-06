# Eav.BusinessCatalog

`Eav.BusinessCatalog` is a .NET 10 Web API that demonstrates a moderately realistic Entity-Attribute-Value architecture for business catalog data. It exposes clean Product and Business Partner APIs while storing dynamic attributes in normalized EAV tables.

## Purpose

The project is designed to show backend engineering judgment around API design, persistence boundaries, validation, testing, and maintainable architecture. It intentionally avoids Entity Framework and uses Dapper with SQLite so the EAV mapping is explicit and easy to inspect.

## What EAV Is

Entity-Attribute-Value is a data modeling pattern where flexible attributes are represented as metadata and values instead of fixed columns. It is useful when different entity types need different fields or when fields can be configured at runtime.

In this project:

- `EntityTypes` defines supported entity categories such as `product` and `businessPartner`.
- `Entities` stores common entity fields such as `Id`, `Name`, and timestamps.
- `AttributeDefinitions` stores metadata for dynamic attributes.
- `AttributeValues` stores typed values for each entity and attribute definition.

## Why EAV Here

Products and business partners often have attributes that vary by domain, tenant, market, or integration. EAV allows the API to support dynamic fields such as `sku`, `brand`, `taxNumber`, or `segment` without changing the public API shape or adding database columns for every new attribute.

## Trade-Offs

EAV adds flexibility, but it makes validation, uniqueness, querying, indexing, and reporting more complex than fixed relational columns. This project keeps the design practical by supporting exact-match filtering, typed value columns, metadata-driven validation, and application-level uniqueness checks for dynamic attributes.

## Architecture

```text
src/
  Eav.BusinessCatalog.Api             Minimal APIs, Swagger, exception handling, DI
  Eav.BusinessCatalog.Application     Use cases, DTOs, validation, abstractions
  Eav.BusinessCatalog.Domain          Entities, enum, value object, domain guards
  Eav.BusinessCatalog.Infrastructure  SQLite, Dapper, schema, repositories, seed data

tests/
  Eav.BusinessCatalog.UnitTests
  Eav.BusinessCatalog.IntegrationTests
```

The API uses Clean Architecture with vertical use-case services. Endpoint handlers stay thin, SQL stays in Infrastructure, and domain/application logic does not depend on SQLite or Dapper.

## Database Schema

The SQLite database is initialized automatically on startup.

Core tables:

- `EntityTypes`: seeded with `product` and `businessPartner`.
- `Entities`: stores shared entity fields.
- `AttributeDefinitions`: stores dynamic attribute metadata, including type, required/searchable/unique flags, and active state.
- `AttributeValues`: stores one typed value per row using `ValueString`, `ValueInt`, `ValueDecimal`, `ValueBool`, or `ValueDateTime`.

`AttributeValues` has a check constraint to ensure exactly one typed value column is populated. Search indexes are added for each typed value column.

## Attribute Type Handling

Supported attribute types:

- `String`
- `Int`
- `Decimal`
- `Bool`
- `DateTime`

Clients send and receive attributes as JSON key/value pairs. The server maps those values to typed EAV storage based on `AttributeDefinitions`.

## API Overview

Products:

```http
POST   /api/products
GET    /api/products
GET    /api/products/{id}
PUT    /api/products/{id}
DELETE /api/products/{id}
```

Business Partners:

```http
POST   /api/business-partners
GET    /api/business-partners
GET    /api/business-partners/{id}
PUT    /api/business-partners/{id}
DELETE /api/business-partners/{id}
```

Admin:

```http
GET    /api/admin/entity-types
GET    /api/admin/attribute-definitions?entityType=product
POST   /api/admin/attribute-definitions
GET    /api/admin/attribute-definitions/{id}
PUT    /api/admin/attribute-definitions/{id}
DELETE /api/admin/attribute-definitions/{id}
```

## Example Product Request

```json
{
  "name": "Premium Charging Cable",
  "attributes": {
    "sku": "CAB-001",
    "brand": "VoltPro",
    "price": 49.99,
    "weightKg": 0.45,
    "isActive": true,
    "releaseDate": "2026-01-01T00:00:00Z"
  }
}
```

## Example Business Partner Response

```json
{
  "id": "4f8f5f6e-3c5d-4e6a-8f6e-0d89a1e4d001",
  "name": "ACME Ltd",
  "attributes": {
    "businessName": "ACME Ltd",
    "taxNumber": "MK123456789",
    "segment": "Enterprise",
    "country": "MK",
    "isActive": true,
    "createdOn": "2026-01-01T00:00:00Z"
  },
  "createdAtUtc": "2026-01-01T00:00:00Z",
  "updatedAtUtc": "2026-01-01T00:00:00Z"
}
```

## Filtering

Filtering supports exact matches on searchable dynamic attributes:

```http
GET /api/products?attribute.brand=VoltPro
GET /api/products?attribute.price=49.99
GET /api/business-partners?attribute.segment=Enterprise
GET /api/business-partners?attribute.country=MK&attribute.isActive=true
```

Multiple attribute filters are combined with `AND`. Unknown, non-searchable, or incorrectly typed filters return validation problem details.

## Validation

The API validates:

- Entity name is required.
- Unknown attributes are rejected.
- Required attributes must be provided.
- Attribute value JSON types must match metadata.
- Unique attributes such as `sku` and `taxNumber` are enforced per entity type.
- Attribute keys must be camelCase.
- Attribute definition data type cannot be changed once values exist.
- Attribute definitions are deactivated instead of hard-deleted through the public API.

## Run Locally

```powershell
dotnet run --project src/Eav.BusinessCatalog.Api/Eav.BusinessCatalog.Api.csproj
```

Swagger is available at:

```text
https://localhost:<port>/swagger
```

The local SQLite database is created as `eav-business-catalog.db`.

## Run Tests

```powershell
dotnet test Eav.BusinessCatalog.sln
```

Integration tests use temporary SQLite database files and do not require Docker.

## Technologies

- .NET 10
- ASP.NET Core Minimal APIs
- SQLite
- Dapper
- FluentValidation
- Swagger/OpenAPI
- xUnit
- FluentAssertions
- Microsoft.AspNetCore.Mvc.Testing

## Design Decisions

- Public APIs hide raw EAV rows and expose normal JSON DTOs.
- SQL is isolated in Infrastructure.
- Dynamic filters use only validated metadata and parameterized values.
- Decimal values are stored as invariant-culture text for deterministic exact matching.
- Dynamic uniqueness is enforced in application logic because generic unique indexes across typed EAV columns are not portable or simple in SQLite.
- Admin endpoints are intentionally unauthenticated for a local portfolio sample.