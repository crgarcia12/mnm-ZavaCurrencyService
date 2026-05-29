# Data Architecture & Persistence Layer

ZavaCurrencyService uses a direct ADO.NET data access pattern (no ORM) against a single SQL Server database, querying two runtime tables with parameterized SQL commands.

## Database Configuration

| Service/Module | DB Type | Profile | Driver | Connection | Migration Tool |
|---|---|---|---|---|---|
| ZavaCurrencyService | SQL Server | All (single profile) | System.Data.SqlClient (ADO.NET) | Resolved from environment variables (DB_HOST, DB_PORT, DB_NAME, DB_USER, DB_PASSWORD); falls back to `web.config` `ZavaBankDb` connection string | None detected |

No database migration tool (Flyway, Liquibase, EF Migrations) is configured. Schema management and seeding are external to the application. See `configuration-inventory.md` for the full property inventory.

## Data Ownership per Service

| Service | Tables Owned | ORM Framework | Caching | Notes |
|---|---|---|---|---|
| ZavaCurrencyService | CurrencyPairs, ExchangeRates | None (raw ADO.NET) | None | Schema not managed by application; no seed data scripts present |

## Entity Model

> Note: No ORM entity classes are defined. The tables below are inferred from the SQL queries in `CurrencyService.cs`. `CurrencyRateData` is a WCF response DTO, not a database entity.

```mermaid
erDiagram
    CurrencyPairs ||--o{ ExchangeRates : "has"
    CurrencyPairs {
        int PairID PK
        string BaseCurrency
        string QuoteCurrency
        bool IsActive
    }
    ExchangeRates {
        int RateID PK
        int PairID FK
        decimal MidRate
        string Source
        datetime EffectiveDate
        datetime ExpiryDate
    }
    CurrencyRateData {
        string FromCurrency
        string ToCurrency
        decimal Rate
        string Source
        datetime EffectiveDate
    }
```

## Key Repository Methods

No repository interfaces are defined. All data access is performed directly in `CurrencyService.cs` via inline ADO.NET calls.

| Service | Method | SQL Pattern | Purpose |
|---|---|---|---|
| CurrencyService | `GetRate(fromCurrency, toCurrency)` | SELECT TOP 1 … FROM CurrencyPairs JOIN ExchangeRates WHERE active, non-expired, ORDER BY EffectiveDate DESC | Returns the latest active mid-rate for a currency pair |
| CurrencyService | `GetSupportedCurrencies()` | SELECT DISTINCT BaseCurrency UNION SELECT DISTINCT QuoteCurrency FROM CurrencyPairs WHERE IsActive = 1 | Returns all unique active currency codes |
| CurrencyService | `ConvertAmount(amount, fromCurrency, toCurrency)` | Delegates to GetRate, then applies `amount × rate` | Converts an amount between two currencies using the latest rate |

All queries use `SqlCommand.Parameters.AddWithValue` for parameterization. No stored procedures, views, or batch operations are used.

## Caching Strategy

No caching is configured. Every API call results in a live database query. There is no in-memory cache, distributed cache, or query result cache. For a read-heavy exchange rate service this is a potential performance and resilience risk.

## Data Ownership Boundaries

ZavaCurrencyService is a single-service application that owns its entire database schema. There is no shared database with other services and no cross-service data access.

The database interaction is strictly read-only from the application's perspective: no INSERT, UPDATE, or DELETE statements are executed. All write operations (populating `CurrencyPairs` and `ExchangeRates`) are assumed to be performed by an external process or feed outside this codebase.

### Data Classification & Sensitivity

| Entity | Sensitive Fields | Classification | Controls in Place |
|---|---|---|---|
| CurrencyPairs | None (currency codes, active flag) | None | N/A |
| ExchangeRates | None (rates, dates, source label) | None | N/A |
| CurrencyRateData (DTO) | None | None | N/A |

No PII, PHI, or PCI data detected in the entity model. The service handles only financial exchange rate data (currency codes and rates), which is generally public market data and does not constitute personally identifiable information.
