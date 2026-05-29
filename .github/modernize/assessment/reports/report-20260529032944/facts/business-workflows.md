# Core Business Workflows

ZavaCurrencyService provides currency exchange rate lookups and amount conversions for banking clients, enabling consumers to query live mid-rates between currency pairs and convert monetary amounts using those rates.

## Domain Entities

| Entity | Service / Bounded Context | Description | Key Relationships |
|--------|--------------------------|-------------|------------------|
| CurrencyPair | Currency Exchange | Represents a tradeable pair of ISO 4217 currency codes (base/quote), with an active/inactive flag | Has many ExchangeRates |
| ExchangeRate | Currency Exchange | Represents a mid-rate snapshot for a CurrencyPair with effective and optional expiry dates | Belongs to one CurrencyPair |
| CurrencyRateData | Currency Exchange (DTO) | Result object returned to callers carrying the resolved rate, source, and effective date | Derived from CurrencyPair + ExchangeRate |

## Service-to-Domain Mapping

| Service | Domain Context | Owned Entities | External Dependencies |
|---------|---------------|----------------|----------------------|
| ZavaCurrencyService | Currency Exchange | CurrencyPair, ExchangeRate | SQL Server (ZavaBankDB) for rate data; no external services |

ZavaCurrencyService is a self-contained bounded context. All domain entities are owned exclusively by this service. Exchange rate data is presumed to be loaded by an external feed or DBA operation — the service is read-only with respect to its domain data.

## Primary Workflows

### Workflow 1: Get Exchange Rate

A client requests the current exchange rate between two currency codes. The service normalizes the input, validates the 3-letter ISO format, queries the database for the most recent active rate, and returns the result.

**Steps:**
1. Client sends `GetRate(fromCurrency, toCurrency)` via SOAP.
2. Service normalizes both currency codes (trim whitespace, uppercase).
3. Service validates that each code is exactly 3 letters; raises `FaultException` on violation.
4. Service queries the database: joins `CurrencyPairs` (active pairs only) with `ExchangeRates` (non-expired rates), ordered by `EffectiveDate DESC`, returning the most recent match.
5. If no matching rate exists, raises `FaultException("No exchange rate found")`.
6. Returns `CurrencyRateData` with rate, source, and effective date.

### Workflow 2: Convert Currency Amount

A client requests a converted amount from one currency to another. The service validates the amount, retrieves the exchange rate via Workflow 1, applies it, and returns the rounded result.

**Steps:**
1. Client sends `ConvertAmount(amount, fromCurrency, toCurrency)` via SOAP.
2. Service validates `amount >= 0`; raises `FaultException("Amount must be non-negative")` if violated.
3. Service delegates to `GetRate(fromCurrency, toCurrency)` (Workflow 1 runs in full, including normalization and DB query).
4. Service computes `result = amount × rate.Rate`, rounded to 4 decimal places using banker's rounding (`MidpointRounding.AwayFromZero`).
5. Returns the converted `decimal` value.

### Workflow 3: List Supported Currencies

A client requests the full list of currencies supported by the system. The service queries the database for all unique currency codes in active currency pairs.

**Steps:**
1. Client sends `GetSupportedCurrencies()` via SOAP.
2. Service queries `CurrencyPairs` for all `BaseCurrency` and `QuoteCurrency` values where `IsActive = 1`, using a `UNION` to deduplicate.
3. Results are sorted alphabetically by currency code.
4. Returns `string[]` of ISO 4217 codes.

## Cross-Service Data Flows

ZavaCurrencyService does not compose data from multiple services. It is a standalone service with a single data source (SQL Server). There are no cross-service aggregation patterns, circuit breaker fallback paths, or downstream API calls. All business data flows are:

**Client → WCF Endpoint → CurrencyService (business logic) → SQL Server → Response to Client**

## Business Workflow Sequence

```mermaid
sequenceDiagram
    participant Client as "SOAP Client"
    participant Svc as "CurrencyService"
    participant DB as "SQL Server"

    Note over Client,Svc: Workflow: Convert Currency Amount
    Client->>Svc: ConvertAmount(amount, fromCurrency, toCurrency)

    alt Amount is negative
        Svc-->>Client: FaultException("Amount must be non-negative")
    else Amount is valid
        Svc->>Svc: NormalizeCurrency(fromCurrency)
        Svc->>Svc: NormalizeCurrency(toCurrency)

        alt Invalid currency code (not 3 letters)
            Svc-->>Client: FaultException("Currency code must be exactly 3 letters")
        else Codes are valid
            Svc->>DB: SELECT most recent active rate for pair
            alt No rate found
                DB-->>Svc: Empty result
                Svc-->>Client: FaultException("No exchange rate found")
            else Rate found
                DB-->>Svc: MidRate, Source, EffectiveDate
                Svc->>Svc: Round(amount x MidRate, 4 decimals)
                Svc-->>Client: decimal converted amount
            end
        end
    end
```

## Business Rules & Decision Logic

### Validation Rules

| Rule | Location | Behavior on Violation |
|------|----------|----------------------|
| Amount must be non-negative | `ConvertAmount` — checked before rate lookup | `FaultException("Amount must be non-negative.")` |
| Currency code must be exactly 3 letters (after trimming) | `NormalizeCurrency` — applied to both input codes | `FaultException("Currency code must be exactly 3 letters.")` |
| Currency code must not be null or whitespace-only | `NormalizeCurrency` — guards against empty input | `FaultException("Currency code must be exactly 3 letters.")` |

### Decision Logic

- **Rate selection**: When multiple `ExchangeRates` rows exist for a pair, only the most recent (by `EffectiveDate DESC`) non-expired rate is returned (`TOP 1` query). Rate expiry is enforced at the database query level: only rows where `ExpiryDate IS NULL OR ExpiryDate > GETDATE()` are considered.
- **Active pair filter**: Only `CurrencyPairs` where `IsActive = 1` are eligible. Inactive pairs are invisible to callers.
- **Normalization is always applied**: Both `GetRate` and `ConvertAmount` normalize currency codes through `NormalizeCurrency`, ensuring case-insensitive, whitespace-tolerant input (e.g., `"usd "` is accepted and treated as `"USD"`).

### Rounding Rule

Converted amounts are rounded to **4 decimal places** using `MidpointRounding.AwayFromZero` (round half up), which is the standard commercial rounding convention for currency calculations.

### State Transitions

ZavaCurrencyService is stateless and read-only. There are no entity lifecycle state machines or state mutations initiated by the service.

### Transactions

No explicit transaction management is configured. Each `SqlCommand` executes within its own implicit database transaction. `ConvertAmount` calls `GetRate` which opens a new `SqlConnection` — these are two separate database round-trips with no distributed transaction wrapping them. If the rate changes between the two calls (unlikely in practice), the conversion would use a rate that was not returned to the client.

### Error Handling

All business errors are surfaced as `System.ServiceModel.FaultException` (untyped), which serializes as a SOAP fault to the caller. There are no typed fault contracts (`FaultContract<T>`) defined, meaning callers cannot distinguish error types programmatically via the contract. Stack traces are included in faults in all environments (`includeExceptionDetailInFaults="true"`), which is a security concern for production deployments.

### Audit / Logging

No audit trail, structured logging, or business event logging is implemented. Errors and operations are not logged to any sink (file, Application Insights, etc.).

### Authorization

No authentication or authorization is enforced. All three WCF operations are accessible to any caller without credentials.
