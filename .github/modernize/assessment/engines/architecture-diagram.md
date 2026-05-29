# Architecture Diagram

ZavaCurrencyService is a .NET Framework 4.8 WCF (Windows Communication Foundation) service that provides currency exchange rate lookups and amount conversions, backed by a SQL Server database.

## Application Architecture

```mermaid
flowchart TD
    subgraph Client["Client Layer"]
        WCFClient["WCF / SOAP Clients"]
        HTTPClient["HTTP Clients"]
    end
    subgraph App["Application Layer - .NET Framework 4.8"]
        WCF["WCF Service - basicHttpBinding"]
        Health["Health Endpoint - IHttpHandler"]
        SvcImpl["CurrencyService - Business Logic"]
    end
    subgraph DataAccess["Data Access Layer"]
        DbCfg["DbConfig - Connection String Builder"]
        ADO["ADO.NET - SqlConnection / SqlCommand"]
    end
    subgraph Data["Data Layer"]
        SQL[("SQL Server - ZavaBankDB")]
    end
    subgraph Config["Configuration"]
        WebCfg["web.config - WCF bindings, connection strings"]
        EnvVars["Environment Variables - DB_HOST, DB_PORT, DB_NAME, DB_USER, DB_PASSWORD"]
    end

    WCFClient -->|"SOAP over HTTP"| WCF
    HTTPClient -->|"GET /health"| Health
    WCF -->|"delegates"| SvcImpl
    SvcImpl -->|"builds connection"| DbCfg
    DbCfg -->|"reads"| WebCfg
    DbCfg -->|"overrides with"| EnvVars
    DbCfg -->|"provides connection string"| ADO
    ADO -->|"SQL queries"| SQL
```

### Technology Stack Summary

| Layer | Technology | Version | Purpose |
|-------|-----------|---------|---------|
| Service Contract | WCF (Windows Communication Foundation) | .NET Framework 4.8 | SOAP/HTTP service endpoint via basicHttpBinding |
| Business Logic | C# / .NET Framework | 4.8 | Currency rate lookup, conversion, normalization |
| Data Access | ADO.NET | .NET Framework 4.8 | Direct SQL queries via SqlConnection/SqlCommand |
| Health Check | ASP.NET IHttpHandler | .NET Framework 4.8 | Lightweight liveness probe at /health |
| Data Storage | SQL Server | Compatible with SQL Server | Stores currency pairs and exchange rates |
| Configuration | web.config + Environment Variables | — | Connection string and WCF service configuration |

### Data Storage & External Services

The service relies on a single SQL Server database (`ZavaBankDB`) that stores two key tables: `CurrencyPairs` (active base/quote currency pairs) and `ExchangeRates` (mid-rates with effective dates and optional expiry dates). Database connectivity is configured via `web.config` connection strings with an override mechanism using five environment variables (`DB_HOST`, `DB_PORT`, `DB_NAME`, `DB_USER`, `DB_PASSWORD`), enabling container-friendly deployment. There are no external HTTP APIs, message brokers, or caching layers.

### Key Architectural Decisions

- **WCF with basicHttpBinding**: The service exposes a SOAP endpoint using `basicHttpBinding`, a classic .NET Framework integration pattern requiring IIS or self-hosting on Windows.
- **Direct ADO.NET data access**: Data retrieval uses raw `SqlConnection`/`SqlCommand` without an ORM or repository abstraction, with parameterized queries to prevent SQL injection.
- **Environment variable–based configuration override**: `DbConfig` checks environment variables before falling back to `web.config`, enabling containerized deployment without modifying the config file.

## Component Relationships

```mermaid
flowchart LR
    subgraph Presentation["Presentation / Endpoint"]
        WCFEndpoint["WCF Endpoint - ICurrencyService"]
        HealthEndpoint["HealthHandler - GET /health"]
    end
    subgraph Business["Business Logic"]
        CurrSvc["CurrencyService"]
    end
    subgraph Contract["Service Contract / DTOs"]
        ICS["ICurrencyService - ServiceContract"]
        CRD["CurrencyRateData - DataContract"]
    end
    subgraph DataAccess["Data Access"]
        DbCfg["DbConfig"]
        ADO["ADO.NET SqlClient"]
    end

    WCFEndpoint -->|"implements"| ICS
    ICS -->|"implemented by"| CurrSvc
    CurrSvc -->|"returns"| CRD
    CurrSvc -->|"gets connection string"| DbCfg
    CurrSvc -->|"queries via"| ADO
    DbCfg -->|"provides connection string to"| ADO
    HealthEndpoint -.->|"independent liveness check"| WCFEndpoint
```

### Component Inventory

| Component | Layer | Type | Responsibility |
|-----------|-------|------|----------------|
| ICurrencyService | Service Contract | WCF ServiceContract interface | Defines GetRate, GetSupportedCurrencies, ConvertAmount operations |
| CurrencyService | Business Logic | WCF Service implementation | Implements currency rate lookup, normalization, and amount conversion |
| CurrencyRateData | DTO | DataContract class | Serializable data transfer object for exchange rate results |
| DbConfig | Data Access | Static configuration helper | Builds SQL Server connection string from environment variables or web.config |
| HealthHandler | Presentation | IHttpHandler | Responds with "OK" to GET /health for liveness probing |
