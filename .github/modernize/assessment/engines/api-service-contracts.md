# API & Service Communication Contracts

ZavaCurrencyService exposes three SOAP operations via a single WCF endpoint and one HTTP health check, forming a minimal two-endpoint API surface with no REST or async communication.

## Service Catalog

| Service | Port | Category | Purpose |
|---|---|---|---|
| ZavaCurrencyService | 8080 | Business | WCF SOAP service providing currency exchange rate lookup and conversion |

## API Endpoints Inventory

> Note: The service uses WCF/SOAP rather than REST. Operations are exposed at a single endpoint URL with protocol-level dispatching.

| Service | Protocol | Endpoint / Operation | Request Type | Response Type |
|---|---|---|---|---|
| ZavaCurrencyService | SOAP (basicHttpBinding) | `CurrencyService.svc` — `GetRate` | `fromCurrency: string, toCurrency: string` | `CurrencyRateData` |
| ZavaCurrencyService | SOAP (basicHttpBinding) | `CurrencyService.svc` — `GetSupportedCurrencies` | _(none)_ | `string[]` |
| ZavaCurrencyService | SOAP (basicHttpBinding) | `CurrencyService.svc` — `ConvertAmount` | `amount: decimal, fromCurrency: string, toCurrency: string` | `decimal` |
| ZavaCurrencyService | HTTP GET | `/health` | _(none)_ | `text/plain "OK"` |

WSDL is auto-published at `CurrencyService.svc?wsdl` via `serviceMetadata httpGetEnabled="true"`.

## Management & Observability Endpoints

| Service | Endpoint | Notes |
|---|---|---|
| ZavaCurrencyService | `GET /health` | Returns HTTP 200 with plain-text "OK"; implemented as a custom `IHttpHandler` |
| ZavaCurrencyService | `GET /CurrencyService.svc?wsdl` | WCF metadata endpoint; auto-published by `serviceMetadata httpGetEnabled="true"` |

No metrics collection (Prometheus, Application Insights, etc.) is configured.

## DTOs & Contracts

One data transfer object is defined:

- **`CurrencyRateData`** — WCF response DTO decorated with `[DataContract]`/`[DataMember]` attributes. It serves as the response type of the `GetRate` operation. It is a mutable class (not a C# record). For full field definitions see `data-architecture.md`.

No OpenAPI/Swagger specification is present. No protobuf schemas or GraphQL schemas exist. Serialization is handled by the WCF `DataContractSerializer` using `System.Runtime.Serialization`.

## Communication Patterns

**Synchronous (SOAP)**: All client-to-service communication is synchronous HTTP SOAP over `basicHttpBinding`. There is no REST API, no gRPC, and no asynchronous messaging.

**No resilience policies**: No circuit breaker, retry, or timeout configuration is present beyond the default WCF transport timeouts. No Polly or similar resilience library is used.

**No service discovery**: The service is addressed by a hardcoded URL; no service registry (Consul, Eureka, Kubernetes DNS) is used.

**No API gateway**: There is no gateway or proxy layer in front of the service.

**Security posture**: No authentication or transport security is configured. The WCF binding is plain HTTP with no TLS, and no WCF security mode is set (defaults to `None`). The health endpoint explicitly grants access to all anonymous users (`<allow users="*" />`). All endpoints are publicly accessible with no authorization checks.

## Service Technology Matrix

| Service | Web | Data Access | Discovery | Gateway | Health Check | Cache | Metrics |
|---|---|---|---|---|---|---|---|
| ZavaCurrencyService | WCF / System.Web | ADO.NET (SqlClient) | None | None | Custom IHttpHandler `/health` | None | None |

## Service Communication Sequence

```mermaid
sequenceDiagram
    participant Client as "SOAP Client"
    participant WCF as "WCF Endpoint (CurrencyService.svc)"
    participant Svc as "CurrencyService"
    participant DB as "SQL Server (ZavaBankDB)"

    Client->>WCF: SOAP GetRate(fromCurrency, toCurrency)
    WCF->>Svc: GetRate("USD", "EUR")
    Svc->>Svc: NormalizeCurrency(fromCurrency)
    Svc->>Svc: NormalizeCurrency(toCurrency)
    Svc->>DB: SELECT rate FROM CurrencyPairs JOIN ExchangeRates
    alt Rate found
        DB-->>Svc: BaseCurrency, QuoteCurrency, MidRate, Source, EffectiveDate
        Svc-->>WCF: CurrencyRateData
        WCF-->>Client: SOAP Response (CurrencyRateData)
    else No rate found
        Svc-->>WCF: FaultException("No exchange rate found")
        WCF-->>Client: SOAP Fault
    end

    Client->>WCF: SOAP ConvertAmount(amount, fromCurrency, toCurrency)
    WCF->>Svc: ConvertAmount(100, "USD", "EUR")
    alt amount less than 0
        Svc-->>WCF: FaultException("Amount must be non-negative")
        WCF-->>Client: SOAP Fault
    else valid amount
        Svc->>Svc: GetRate(fromCurrency, toCurrency)
        Svc->>DB: SELECT rate ...
        DB-->>Svc: rate
        Svc->>Svc: Round(amount x rate, 4)
        Svc-->>WCF: decimal result
        WCF-->>Client: SOAP Response (decimal)
    end

    Client->>WCF: HTTP GET /health
    WCF-->>Client: 200 OK "OK"
```
