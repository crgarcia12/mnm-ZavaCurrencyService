# Data Architecture & Persistence Layer

ZavaCurrencyService uses raw ADO.NET (no ORM) against a single SQL Server database, with two inferred tables — `CurrencyPairs` and `ExchangeRates` — accessed via parameterized `SqlCommand` queries.

## Database Configuration

| Service/Module | DB Type | Profile | Driver | Connection | Migration Tool |
|---------------|---------|---------|--------|-----------|----------------|
| ZavaCurrencyService | SQL Server | All (single profile) | System.Data.SqlClient (ADO.NET, built-in .NET Framework 4.8) | Connection string from environment variables (DB_HOST, DB_PORT, DB_NAME, DB_USER, DB_PASSWORD) or `web.config` fallback (`ZavaBankDb` named connection string pointing to `sqlserver:1433/ZavaBankDB`) | None — no migration tool configured; schema must be managed manually or externally |

No Flyway, Liquibase, EF Migrations, or any other schema migration tool is present. Schema creation and seeding are entirely manual. For the full property inventory, see `configuration-inventory.md`.

## Data Ownership per Service

| Service | Tables Owned | ORM Framework | Caching | Notes |
|---------|-------------|---------------|---------|-------|
| ZavaCurrencyService | CurrencyPairs, ExchangeRates | None (direct ADO.NET) | None | Tables are inferred from SQL queries in CurrencyService.cs; no formal entity classes or DbContext exist |

## Entity Model

> Note: No ORM entity classes are defined. The following entity structure is inferred from the SQL queries in `CurrencyService.cs`. Actual column types and constraints may differ from the schema defined in the database.

```mermaid
erDiagram
    CurrencyPairs ||--o{ ExchangeRates : "has"

    CurrencyPairs {
        int PairID PK
        string BaseCurrency
        string QuoteCurrency
        bit IsActive
    }

    ExchangeRates {
        int RateID PK
        int PairID FK
        decimal MidRate
        string Source
        datetime EffectiveDate
        datetime ExpiryDate "nullable; NULL means no expiry"
    }

    CurrencyRateData {
        string FromCurrency
        string ToCurrency
        decimal Rate
        string Source
        datetime EffectiveDate
    }
```

`CurrencyRateData` is the WCF `[DataContract]` DTO used to return query results to callers; it is not persisted to the database.

## Key Repository Methods

There are no repository interfaces or ORM abstractions. Data access is performed inline within `CurrencyService` using `SqlConnection` and `SqlCommand`. The following table documents the equivalent logical operations:

| Service | Method | SQL Operation | Purpose |
|---------|--------|---------------|---------|
| CurrencyService | `GetRate(fromCurrency, toCurrency)` | `SELECT TOP 1` from `CurrencyPairs INNER JOIN ExchangeRates` filtered by active pair and non-expired rate, ordered by `EffectiveDate DESC` | Retrieve the most recent mid-rate for a currency pair |
| CurrencyService | `GetSupportedCurrencies()` | `SELECT DISTINCT` union of `BaseCurrency` and `QuoteCurrency` from active `CurrencyPairs`, ordered alphabetically | Return all supported ISO 4217 currency codes |
| CurrencyService | `ConvertAmount(amount, fromCurrency, toCurrency)` | Delegates to `GetRate()` (no additional SQL) | Convert an amount using the current exchange rate |

No batch queries, stored procedures, or named queries are used. All queries use `AddWithValue` parameterization.

## Caching Strategy

No caching is implemented. Every call to `GetRate` or `GetSupportedCurrencies` opens a new `SqlConnection` and executes a live database query. There are no second-level cache, query result cache, distributed cache, or in-process memory cache mechanisms configured. For a read-heavy exchange rate service, the absence of caching is a notable performance gap — exchange rates change infrequently relative to query frequency.

## Data Ownership Boundaries

ZavaCurrencyService is the sole service in this repository and has exclusive ownership of the `ZavaBankDB` SQL Server database. There is no shared database, database-per-service topology, or cross-service data access pattern — all data access originates from this single service.

The schema is not version-controlled or managed by a migration tool, meaning changes must be applied manually to the database server. This creates a risk of schema drift between environments (development, staging, production).

Read/write patterns are read-only from the application's perspective: no `INSERT`, `UPDATE`, or `DELETE` statements are issued by the service. Exchange rate data is presumably loaded by an external process or manual DBA operation.

### Data Classification & Sensitivity

| Entity | Sensitive Fields | Classification | Controls in Place |
|--------|----------------|----------------|-------------------|
| CurrencyPairs | None | None | N/A |
| ExchangeRates | None | None | N/A |
| CurrencyRateData (DTO) | None | None | N/A |

No PII, PHI, or PCI data is stored or transmitted by this service. The data handled (currency codes, exchange rates, effective dates) is financial reference data with no personal identifiers. However, the database credentials are stored in plain text in `web.config` (`User Id=sa;****** which is a security concern independent of data classification. Environment variable overrides are available but also transmitted in plain text unless the container runtime provides secret management.
