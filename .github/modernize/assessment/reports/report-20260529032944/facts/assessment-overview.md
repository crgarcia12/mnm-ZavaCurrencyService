# Assessment Overview

This document provides navigation links to the supplementary architectural and technical analysis documents generated as part of the assessment of ZavaCurrencyService.

## Supplementary Documents

| Document | Description |
|----------|-------------|
| [Architecture Diagram](./architecture-diagram.md) | Two-layer visualization of the application architecture: high-level component overview (WCF service, ADO.NET data access, SQL Server) and detailed component relationship diagram with technology stack summary. |
| [Dependency Map](./dependency-map.md) | Visual map of all external dependencies grouped by functional category. Documents that ZavaCurrencyService uses only built-in .NET Framework 4.8 BCL assemblies with no external NuGet packages, and highlights WCF and System.Web as migration blockers. |
| [API & Service Communication Contracts](./api-service-contracts.md) | Full inventory of WCF SOAP operations (GetRate, GetSupportedCurrencies, ConvertAmount), the HTTP health endpoint, DTOs, communication patterns, and a sequence diagram of primary request flows. |
| [Data Architecture & Persistence Layer](./data-architecture.md) | Database configuration, inferred entity model (CurrencyPairs, ExchangeRates), ADO.NET data access patterns, caching strategy (none), and data classification analysis. |
| [Configuration & Externalized Settings Inventory](./configuration-inventory.md) | Comprehensive inventory of all configuration sources (web.config, environment variables, Dockerfile), build profiles, runtime profiles, secrets handling, and framework/runtime version matrix. |
| [Core Business Workflows](./business-workflows.md) | End-to-end documentation of the three primary business workflows (GetRate, ConvertAmount, GetSupportedCurrencies), domain entities, business rules, validation logic, and a workflow sequence diagram. |
