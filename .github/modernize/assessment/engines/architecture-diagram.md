# Architecture Diagram

ZavaCurrencyService is a .NET Framework 4.8 WCF SOAP service that provides currency exchange rate lookups and conversions backed by a SQL Server database.

## Application Architecture

```mermaid
flowchart TD
    subgraph Client["Client Layer"]
        SOAPClient["SOAP Client"]
        HTTPClient["HTTP Client"]
    end
    subgraph App["Application Layer - .NET Framework 4.8 / WCF"]
        WCF["WCF Service Host (basicHttpBinding)"]
        CurrSvc["CurrencyService"]
        HealthHdlr["HealthHandler (HTTP Handler)"]
    end
    subgraph Data["Data Layer"]
        ADO["ADO.NET (SqlConnection / SqlCommand)"]
        DB[("SQL Server - ZavaBankDB")]
    end

    SOAPClient -->|"SOAP/HTTP requests"| WCF
    HTTPClient -->|"GET /health"| HealthHdlr
    WCF -->|"dispatches"| CurrSvc
    CurrSvc -->|"parameterized SQL"| ADO
    ADO -->|"SQL queries"| DB
    HealthHdlr -->|"plain text OK"| HTTPClient
```

### Technology Stack Summary

| Layer | Technology | Version | Purpose |
|---|---|---|---|
| Service Hosting | WCF (basicHttpBinding) | .NET Framework 4.8 | Exposes SOAP endpoints over HTTP |
| Business Logic | C# Service Implementation | .NET Framework 4.8 | Currency rate lookup and conversion logic |
| Data Access | ADO.NET (SqlConnection/SqlCommand) | .NET Framework 4.8 | Direct SQL queries against SQL Server |
| Data Storage | SQL Server | (runtime-configured) | Stores currency pairs and exchange rates |
| Health Check | ASP.NET HTTP Handler (.ashx) | .NET Framework 4.8 | Liveness probe returning "OK" |
| Configuration | ConfigurationManager + Environment Variables | .NET Framework 4.8 | Connection string resolution |

### Data Storage & External Services

The only data store is a SQL Server database (`ZavaBankDB`) accessed directly via ADO.NET. The service queries two tables: `CurrencyPairs` (active currency pair definitions) and `ExchangeRates` (time-bound mid-rates). No external APIs, caches, or message brokers are used. The connection string is resolved at runtime from environment variables (`DB_HOST`, `DB_PORT`, `DB_NAME`, `DB_USER`, `DB_PASSWORD`), falling back to `web.config` when those variables are absent.

### Key Architectural Decisions

- **WCF SOAP over basicHttpBinding**: The service contract is defined via `[ServiceContract]`/`[OperationContract]` attributes and exposed as a SOAP endpoint, targeting interoperability with .NET Framework clients.
- **Direct ADO.NET data access**: No ORM is used; all database interactions are raw `SqlCommand` calls with parameterized queries, keeping the data layer minimal and dependency-free.
- **Environment-variable-first configuration**: `DbConfig` checks environment variables before falling back to `web.config`, making the service container-friendly.

## Component Relationships

```mermaid
flowchart LR
    subgraph Presentation["Service Contract"]
        ICurrSvc["ICurrencyService (ServiceContract)"]
    end
    subgraph Business["Business Logic"]
        CurrSvc["CurrencyService"]
    end
    subgraph DataAccess["Data Access"]
        DbCfg["DbConfig"]
        ADO["ADO.NET SqlConnection"]
    end
    subgraph Infrastructure["Infrastructure"]
        HealthHdlr["HealthHandler"]
        CurrRateData["CurrencyRateData (DataContract)"]
    end

    ICurrSvc -->|"implemented by"| CurrSvc
    CurrSvc -->|"returns"| CurrRateData
    CurrSvc -->|"resolves connection via"| DbCfg
    DbCfg -->|"opens"| ADO
    CurrSvc -->|"executes SQL via"| ADO
    HealthHdlr -.->|"independent liveness"| Infrastructure
```

### Component Inventory

| Component | Layer | Type | Responsibility |
|---|---|---|---|
| ICurrencyService | Service Contract | WCF ServiceContract Interface | Defines GetRate, GetSupportedCurrencies, and ConvertAmount operations |
| CurrencyService | Business Logic | WCF Service Implementation | Validates inputs, queries exchange rates, performs currency conversion |
| CurrencyRateData | Infrastructure | WCF DataContract DTO | Carries exchange rate response data (currencies, rate, source, date) |
| DbConfig | Data Access | Static Configuration Helper | Resolves SQL Server connection string from environment variables or web.config |
| HealthHandler | Infrastructure | ASP.NET IHttpHandler | Responds to GET /health with "OK" for health/liveness checks |
