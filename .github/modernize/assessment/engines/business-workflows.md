# Core Business Workflows

ZavaCurrencyService is a single-service currency exchange utility that provides real-time exchange rate lookups and amount conversions for clients of the Zava Bank platform.

## Domain Entities

| Entity | Service / Bounded Context | Description | Key Relationships |
|---|---|---|---|
| CurrencyPair | Currency Exchange | Represents an active trading pair between a base and quote currency | Has zero or many ExchangeRates |
| ExchangeRate | Currency Exchange | A time-bound mid-rate record for a currency pair with an effective date and optional expiry | Belongs to one CurrencyPair |
| CurrencyRateData | Currency Exchange | Response DTO representing the resolved rate for a client-requested currency pair | Derived from CurrencyPair + ExchangeRate |

## Service-to-Domain Mapping

| Service | Domain Context | Owned Entities | External Dependencies |
|---|---|---|---|
| ZavaCurrencyService | Currency Exchange | CurrencyPair, ExchangeRate | SQL Server database (read-only access to rate data) |

ZavaCurrencyService is a self-contained single-service application with no cross-service dependencies.

## Primary Workflows

### Workflow 1: Get Exchange Rate

A client requests the current exchange rate between two currencies. The service normalizes the currency codes, queries the database for the most recent active rate for the pair, and returns the rate along with its source and effective date.

**Steps:**
1. Client sends `GetRate(fromCurrency, toCurrency)` via SOAP
2. Service normalizes both currency codes (trim, uppercase, validate 3-letter format)
3. Service queries `CurrencyPairs` joined with `ExchangeRates` for the latest non-expired, active rate
4. If a rate is found, `CurrencyRateData` is returned to the client
5. If no rate exists, a business fault (`FaultException`) is raised

### Workflow 2: Convert Currency Amount

A client requests the converted value of an amount from one currency to another.

**Steps:**
1. Client sends `ConvertAmount(amount, fromCurrency, toCurrency)` via SOAP
2. Service validates that `amount` is non-negative
3. Service delegates to `GetRate` workflow to retrieve the current rate
4. Service multiplies `amount × rate`, rounding to 4 decimal places (MidpointRounding.AwayFromZero)
5. Converted decimal result is returned to the client

### Workflow 3: List Supported Currencies

A client queries the full list of tradeable currency codes available in the system.

**Steps:**
1. Client sends `GetSupportedCurrencies()` via SOAP
2. Service queries the union of all distinct `BaseCurrency` and `QuoteCurrency` values in active `CurrencyPairs`
3. Sorted list of unique currency codes is returned as a `string[]`

## Cross-Service Data Flows

ZavaCurrencyService has no inter-service communication. All data originates from a single SQL Server database. Currency pair and rate data is assumed to be populated by an external feed or batch process outside this service; the service is read-only with respect to the database.

## Business Workflow Sequence

```mermaid
sequenceDiagram
    participant Client as "SOAP Client"
    participant Svc as "CurrencyService"
    participant DB as "SQL Server"

    Client->>Svc: ConvertAmount(100, "usd", "eur")
    Svc->>Svc: Validate amount >= 0
    alt amount is negative
        Svc-->>Client: FaultException "Amount must be non-negative"
    else valid amount
        Svc->>Svc: NormalizeCurrency("usd") = "USD"
        Svc->>Svc: NormalizeCurrency("eur") = "EUR"
        Svc->>DB: SELECT latest active rate for USD/EUR
        alt Rate found
            DB-->>Svc: MidRate, Source, EffectiveDate
            Svc->>Svc: Round(100 x MidRate, 4 decimals)
            Svc-->>Client: Converted decimal result
        else No rate found
            Svc-->>Client: FaultException "No exchange rate found for USD/EUR"
        end
    end
```

## Business Rules & Decision Logic

**Validation Rules:**
- Currency codes must be non-null, non-whitespace, and exactly 3 characters long; violation raises a `FaultException("Currency code must be exactly 3 letters")`
- Conversion amounts must be non-negative; negative amounts raise a `FaultException("Amount must be non-negative")`
- Currency codes are normalized (trimmed and uppercased) before any lookup, making input case-insensitive

**Decision Logic:**
- Rate resolution selects the most recently effective, non-expired rate (`ExpiryDate IS NULL OR ExpiryDate > GETDATE()`) ordered by `EffectiveDate DESC`; only rates on active pairs (`IsActive = 1`) are eligible
- If no qualifying rate exists, the service raises a fault rather than returning a default or estimated value

**Computed Values:**
- Converted amounts are computed as `Round(amount × MidRate, 4, MidpointRounding.AwayFromZero)`, applying banker's-rounding-avoidance for financial accuracy

**Transactions:**
- No explicit transaction management is used; all operations are single read-only queries with no state mutation

**Error Handling:**
- All business error conditions are surfaced as WCF `FaultException` (untyped), which results in a SOAP Fault delivered to the client
- No dead-letter handling or compensating actions exist (the service is read-only)

**Authorization:**
- No authentication or authorization is enforced; all three operations and the health check are accessible by any caller without credentials
