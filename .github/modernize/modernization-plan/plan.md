# Modernization Plan: Migrate ZavaCurrencyService to Azure

**Project**: ZavaCurrencyService

---

## Technical Framework

- **Language**: C# (.NET Framework 4.8)
- **Framework**: ASP.NET Web Forms with WCF service endpoints
- **Build Tool**: MSBuild
- **Database**: SQL Server via connection strings
- **Key Dependencies**: System.Data.SqlClient, System.ServiceModel

---

## Overview

> This migration modernizes ZavaCurrencyService for Azure readiness. The
> application currently relies on local SQL Server style configuration and
> legacy connection handling. The new architecture will:
>
> - Move database connectivity to Azure SQL with cloud-ready authentication
> - Externalize runtime configuration for secure cloud deployments
> - Deploy the service to Azure Container Apps for managed operations
>
> The migration follows a phased approach across data access,
> security hardening, and deployment readiness.

---

## Migration Impact Summary

| Application | Original Service | New Azure Service | Authentication | Comments |
|-------------|------------------|-------------------|----------------|----------|
| ZavaCurrencyService | SQL Server | Azure SQL Database | Managed Identity | Modernize DB and deploy to Azure |
