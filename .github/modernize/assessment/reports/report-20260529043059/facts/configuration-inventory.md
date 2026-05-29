# Configuration & Externalized Settings Inventory

ZavaCurrencyService has a minimal configuration surface consisting of a single `web.config` file and environment variable overrides, with no Spring profiles, appsettings environments, or external config servers.

## Configuration Sources

| Source | Type | Path/Location | Notes |
|---|---|---|---|
| web.config | XML Application Config | `web.config` | Primary configuration; connection strings, WCF service model, ASP.NET httpRuntime, health handler registration |
| Environment Variables | Runtime overrides | Process/container environment | DB_HOST, DB_PORT, DB_NAME, DB_USER, DB_PASSWORD — take precedence over web.config connection string when all five are set |
| Dockerfile | Container build definition | `Dockerfile` | Defines base image (mono:6.12), build steps, exposed port, and startup command |

No Spring Cloud Config, Azure App Configuration, AWS AppConfig, Consul KV, HashiCorp Vault, or Azure KeyVault references detected.

## Build Profiles

| Profile | Activation | Purpose | Key Dependencies/Plugins |
|---|---|---|---|
| Debug | Default MSBuild configuration | Development build with debug symbols | Standard .NET Framework 4.8 compilation |
| Release | Manual (`/p:Configuration=Release`) | Optimized production build | Standard .NET Framework 4.8 compilation |

The Dockerfile overrides the standard MSBuild build by compiling with the Mono C# compiler (`mcs`) directly, targeting the Mono runtime.

## Runtime Profiles

No ASP.NET-level runtime profiles (e.g., `appsettings.Development.json`, `ASPNETCORE_ENVIRONMENT`) are configured. The service uses a single `web.config` for all environments, with connection string resolution overridden at runtime via environment variables.

| Profile | Activation Method | Config Files | Key Overrides |
|---|---|---|---|
| Default (all environments) | None (single profile) | `web.config` | Connection string: overridable via DB_* environment variables |

## Properties Inventory

### ZavaCurrencyService

| Property Key | Default / Value | Source |
|---|---|---|
| ConnectionStrings.ZavaBankDb | `Server=sqlserver,1433;Database=ZavaBankDB;User Id=sa;******;TrustServerCertificate=true;` | web.config |
| DB_HOST | _(none)_ | Environment variable |
| DB_PORT | _(none)_ | Environment variable |
| DB_NAME | _(none)_ | Environment variable |
| DB_USER | _(none)_ | Environment variable |
| DB_PASSWORD | _(none)_ | Environment variable |
| system.web / compilation debug | `true` | web.config |
| system.web / targetFramework | `4.8` | web.config |
| system.web / httpRuntime targetFramework | `4.8` | web.config |
| system.web / customErrors mode | `Off` | web.config |
| system.serviceModel / binding | `basicHttpBinding` | web.config |
| system.serviceModel / serviceMetadata httpGetEnabled | `true` | web.config |
| system.serviceModel / serviceDebug includeExceptionDetailInFaults | `true` | web.config |
| system.serviceModel / serviceHostingEnvironment multipleSiteBindingsEnabled | `true` | web.config |
| system.webServer / health handler path | `health` | web.config |

## Startup Parameters & Resource Requirements

| Service | Runtime Options | Exposed Port | Notes |
|---|---|---|---|
| ZavaCurrencyService | None (Mono xsp4 defaults) | 8080 | Started via `xsp4 --port 8080 --address 0.0.0.0 --nonstop` inside Docker; no JVM/heap settings (Mono runtime) |

No CPU or memory limits are specified in the Dockerfile or any detected orchestration configuration.

## Startup Dependency Chain

ZavaCurrencyService has no automated startup dependency management. The service will start and accept requests immediately; any request that requires database access will fail at query time if SQL Server is not yet available, returning a WCF `FaultException`.

| Order | Service | Waits For | Mechanism |
|---|---|---|---|
| 1 | SQL Server | _(external)_ | None (no health check or wait-for mechanism) |
| 2 | ZavaCurrencyService | Nothing | Starts unconditionally; DB errors surface at request time |

No `dockerize`, Kubernetes readiness probes, or Docker Compose `depends_on` health checks are configured.

## Secrets & Sensitive Configuration

| Secret Reference | Type | Storage |
|---|---|---|
| ConnectionStrings.ZavaBankDb Password field | SQL Server password | Hardcoded in `web.config` as `****** — plaintext |
| DB_PASSWORD | SQL Server password | Container/process environment variable (runtime override) |
| DB_USER | SQL Server username | Container/process environment variable (runtime override) |

> ⚠️ The `web.config` contains a hardcoded plaintext database password (`Zava123!`). This is a security risk; the credential should be removed from source control and provided exclusively via the environment variable override path.

### Secrets Provisioning Workflow

No automated secrets provisioning workflow is configured. In the default configuration, credentials are embedded in `web.config` in plaintext. When the environment-variable override path is used (all five DB_* variables set), secrets must be injected into the container at runtime via the orchestration platform (e.g., Docker `-e` flags, Kubernetes Secrets mounted as environment variables). No managed identity, Key Vault, or secrets manager integration is present.

## Feature Flags

No feature flag framework is detected. No `@ConditionalOnProperty`, LaunchDarkly, Unleash, .NET FeatureManagement, or custom toggle patterns are present.

## Framework & Runtime Versions

| Component | Version | Source |
|---|---|---|
| .NET Framework | 4.8 | `ZavaCurrencyService.csproj` TargetFrameworkVersion |
| WCF (System.ServiceModel) | 4.8 (in-box) | `ZavaCurrencyService.csproj` reference |
| ASP.NET (System.Web) | 4.8 (in-box) | `ZavaCurrencyService.csproj` reference |
| ADO.NET (System.Data) | 4.8 (in-box) | `ZavaCurrencyService.csproj` reference |
| C# Language | (MSBuild default for .NET 4.8) | `ZavaCurrencyService.csproj` |
| Mono Runtime (Docker) | 6.12 | `Dockerfile` base image `mono:6.12` |
| Mono XSP4 (HTTP server) | bundled with Mono 6.12 | `Dockerfile` apt-get install mono-xsp4 |
| Docker Base Image | `mono:6.12` (Debian Buster) | `Dockerfile` |
