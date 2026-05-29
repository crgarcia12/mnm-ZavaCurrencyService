# API & Service Communication Contracts

ZavaCurrencyService exposes a single WCF SOAP service with three operations over basicHttpBinding, plus a lightweight HTTP health endpoint, with no API gateway, message broker, or inter-service communication.

## Service Catalog

| Service | Port | Category | Purpose |
|---------|------|----------|---------|
| ZavaCurrencyService (WCF) | 80 (IIS-hosted, configurable) | Business | SOAP-based currency exchange rate lookup and conversion service |
| Health Endpoint | 80 (same host) | Observability | Liveness probe returning "OK" at GET /health |

## API Endpoints Inventory

### WCF / SOAP Operations (System.ServiceModel)

| Service | Operation | Binding | Request Parameters | Response Type |
|---------|-----------|---------|-------------------|---------------|
| CurrencyService | GetRate | basicHttpBinding (SOAP) | `fromCurrency` (string), `toCurrency` (string) | `CurrencyRateData` |
| CurrencyService | GetSupportedCurrencies | basicHttpBinding (SOAP) | — | `string[]` |
| CurrencyService | ConvertAmount | basicHttpBinding (SOAP) | `amount` (decimal), `fromCurrency` (string), `toCurrency` (string) | `decimal` |

### HTTP Endpoints

| Service | Method | Path | Request Type | Response Type |
|---------|--------|------|-------------|---------------|
| HealthHandler | GET | /health | — | `text/plain` "OK" (200) |
| WCF Metadata | GET | /CurrencyService.svc?wsdl | — | WSDL XML (SOAP metadata) |

## Management & Observability Endpoints

| Service | Endpoint | Notes |
|---------|----------|-------|
| HealthHandler | GET /health | Returns "OK" plain text; accessible to all users (anonymous allowed via web.config authorization) |
| WCF WSDL | GET /CurrencyService.svc?wsdl | Auto-generated WSDL enabled by `serviceMetadata httpGetEnabled="true"` in web.config |

No custom metrics, telemetry agents, Prometheus exporters, or Application Insights instrumentation are configured.

## DTOs & Contracts

**`CurrencyRateData`** is the sole DTO. It is a WCF `[DataContract]` class (not immutable — mutable C# class with `{ get; set; }` properties) used as the response type for the `GetRate` operation. It carries exchange rate result data. For field-level details, see `data-architecture.md`.

No OpenAPI/Swagger specification, protobuf `.proto` files, or GraphQL schemas are present. Serialization is handled by the WCF `DataContractSerializer` (part of `System.Runtime.Serialization`), which is configured implicitly through `[DataContract]` and `[DataMember]` attributes.

## Communication Patterns

**Synchronous only**: All client interactions are synchronous SOAP/HTTP calls over `basicHttpBinding`. There is no asynchronous messaging, event-driven communication, message broker, or pub/sub infrastructure.

**No inter-service communication**: ZavaCurrencyService is a standalone service that communicates only with its SQL Server database (direct ADO.NET `SqlConnection`). It does not call any other internal or external HTTP services.

**No resilience patterns**: There are no circuit breakers, retry policies, timeouts, or bulkhead configurations applied to either the WCF service layer or the database connection. SQL connection failures propagate directly as unhandled exceptions or `FaultException`.

**No service discovery**: The service is hosted on IIS and accessed via a static URL. No Kubernetes DNS, Consul, or Eureka registration is present.

**Security posture**: No authentication or authorization is configured for the WCF endpoint — the `basicHttpBinding` endpoint is publicly accessible with no credential requirements. The `/health` endpoint is explicitly set to allow anonymous access in `web.config`. No TLS/HTTPS is enforced at the application level (would depend on IIS binding configuration). WCF service debug mode is enabled (`includeExceptionDetailInFaults="true"`), which exposes stack traces to callers in fault responses — a security concern in production.

## Service Technology Matrix

| Service | Web Framework | Data Access | Discovery | Gateway | Health Check | Cache | Metrics |
|---------|--------------|-------------|-----------|---------|-------------|-------|---------|
| ZavaCurrencyService | WCF basicHttpBinding (.NET Framework 4.8) | ADO.NET SqlClient | None | None | GET /health (plain text) | None | None |

## Service Communication Sequence

```mermaid
sequenceDiagram
    participant Client as "SOAP Client"
    participant WCF as "CurrencyService (WCF)"
    participant DB as "SQL Server - ZavaBankDB"

    Client->>WCF: GetRate(fromCurrency, toCurrency)
    WCF->>WCF: NormalizeCurrency(from), NormalizeCurrency(to)
    WCF->>DB: SELECT exchange rate WHERE BaseCurrency=@From AND QuoteCurrency=@To
    alt Rate found
        DB-->>WCF: Row (BaseCurrency, QuoteCurrency, MidRate, Source, EffectiveDate)
        WCF-->>Client: CurrencyRateData response
    else No rate found
        DB-->>WCF: Empty result set
        WCF-->>Client: FaultException("No exchange rate found")
    end

    Client->>WCF: ConvertAmount(amount, fromCurrency, toCurrency)
    WCF->>WCF: Validate amount >= 0
    WCF->>WCF: GetRate(fromCurrency, toCurrency)
    WCF->>DB: SELECT exchange rate
    DB-->>WCF: Rate row
    WCF->>WCF: Round(amount x rate, 4)
    WCF-->>Client: decimal result

    Client->>WCF: GetSupportedCurrencies()
    WCF->>DB: SELECT DISTINCT CurrencyCode FROM CurrencyPairs WHERE IsActive=1
    DB-->>WCF: List of currency codes
    WCF-->>Client: string[] currencies
```
