# Configuration & Externalized Settings Inventory

ZavaCurrencyService uses two configuration sources — `web.config` and runtime environment variables — with no profiles, feature flags, external config server, or secret management infrastructure.

## Configuration Sources

| Source | Type | Path/Location | Notes |
|--------|------|--------------|-------|
| web.config | XML application config | `/web.config` | Primary config: WCF service model, ASP.NET settings, fallback connection string |
| Environment Variables | OS / container env | Runtime (DB_HOST, DB_PORT, DB_NAME, DB_USER, DB_PASSWORD) | Override the `web.config` connection string when all five are set |
| Dockerfile | Container build config | `/Dockerfile` | Defines base image (mono:6.12), build steps, and container runtime (xsp4 on port 8080) |

No Spring Cloud Config, Azure App Configuration, AWS AppConfig, Consul KV, HashiCorp Vault, or Azure KeyVault integration is present.

## Build Profiles

| Profile | Activation | Purpose | Key Dependencies/Plugins |
|---------|-----------|---------|--------------------------|
| Debug (csproj) | Default (MSBuild `Configuration` property) | Development build with debug symbols | `<compilation debug="true" />` in web.config |
| Release (csproj) | Manual (`-p:Configuration=Release`) | Production-optimized build | Standard MSBuild Release defaults |
| Mono (Dockerfile) | Dockerfile `RUN mcs ...` | Cross-platform Linux build using Mono Compiler Service | `mono:6.12` base image; `mcs` C# compiler; `xsp4` web server |

No Maven, Gradle, or npm build profiles. The `.csproj` file uses old-style MSBuild format (ToolsVersion="4.0") without SDK-style profiles.

## Runtime Profiles

No ASP.NET Core environment profiles (`ASPNETCORE_ENVIRONMENT`) or profile-specific config files (`appsettings.Development.json`, `appsettings.Production.json`) are present. The project targets .NET Framework 4.8 (or Mono 6.12 in Docker), which does not support `IConfiguration` profile-based overrides natively.

| Profile | Activation Method | Config Files | Key Overrides |
|---------|-----------------|-------------|--------------|
| Default (IIS/IIS Express) | Default; no explicit profile | web.config | Uses `ZavaBankDb` connection string from web.config |
| Container (Mono/xsp4) | Docker container ENV vars present | web.config + environment variables | DB_HOST, DB_PORT, DB_NAME, DB_USER, DB_PASSWORD override the web.config connection string when all five are populated |

## Properties Inventory

### ZavaCurrencyService

| Property Key | Default Value | Profile/Source | Notes |
|-------------|--------------|---------------|-------|
| `ZavaBankDb` connection string | `Server=sqlserver,1433;Database=ZavaBankDB;User Id=sa;******;TrustServerCertificate=true;` | web.config `<connectionStrings>` | Fallback used when environment variables are absent |
| `DB_HOST` | _(none)_ | Environment variable | SQL Server hostname; overrides web.config when all 5 DB_* vars set |
| `DB_PORT` | _(none)_ | Environment variable | SQL Server port (typically 1433) |
| `DB_NAME` | _(none)_ | Environment variable | Database name |
| `DB_USER` | _(none)_ | Environment variable | SQL Server login user |
| `DB_PASSWORD` | _(none)_ | Environment variable | SQL Server login password |
| `compilation debug` | `true` | web.config `<system.web>` | Debug compilation enabled; should be `false` in production |
| `targetFramework` | `4.8` | web.config `<compilation>` and `<httpRuntime>` | ASP.NET target framework version |
| `customErrors mode` | `Off` | web.config `<system.web>` | Error details exposed to clients; should be `On` or `RemoteOnly` in production |
| `serviceMetadata httpGetEnabled` | `true` | web.config `<system.serviceModel>` | WSDL endpoint enabled for the WCF service |
| `serviceDebug includeExceptionDetailInFaults` | `true` | web.config `<system.serviceModel>` | Stack traces included in SOAP faults; security risk in production |
| `multipleSiteBindingsEnabled` | `true` | web.config `<serviceHostingEnvironment>` | Allows WCF to host under multiple IIS site bindings |

## Startup Parameters & Resource Requirements

| Service | Runtime Options | Memory | Instance Count | Notes |
|---------|---------------|--------|---------------|-------|
| ZavaCurrencyService (IIS) | Standard IIS app pool; no explicit JVM-equivalent params | Not specified | Not specified | Relies on IIS application pool settings |
| ZavaCurrencyService (Docker/Mono) | `xsp4 --port 8080 --address 0.0.0.0 --nonstop` | Not specified in Dockerfile or Compose | Not specified | No Docker Compose file present; no `mem_limit` or CPU constraints defined |

No JVM heap settings, `-D` system properties, or Kubernetes resource requests/limits are configured.

## Startup Dependency Chain

ZavaCurrencyService has no declared service-level startup dependencies. It connects to SQL Server at request time (no connection validation at startup). There are no `depends_on` Docker Compose entries, Kubernetes readiness probes, `dockerize` wait-for-TCP mechanisms, or Spring Cloud Config retry configurations.

**Effective startup order:**
1. SQL Server must be available before the first incoming request — no startup-time check enforces this.
2. ZavaCurrencyService starts (xsp4 or IIS) and begins accepting requests.
3. The `/health` endpoint responds immediately with "OK" regardless of database connectivity — the health check does not verify SQL Server availability.

## Secrets & Sensitive Configuration

| Secret Reference | Type | Storage |
|----------------|------|---------|
| `ZavaBankDb` connection string password | Database credential | Plain text in `web.config` (`****** |
| `DB_PASSWORD` environment variable | Database credential | Container/OS environment variable (plain text) |
| `DB_USER` environment variable | Database username | Container/OS environment variable (plain text) |

> ⚠️ The `web.config` contains a hard-coded SA (system administrator) password in plain text. This is a critical security risk. No encryption (DPAPI, Jasypt, Sealed Secrets) or external secret store (Azure KeyVault, HashiCorp Vault, AWS Secrets Manager) is configured.

### Secrets Provisioning Workflow

There is no automated secrets provisioning workflow. Secrets are currently handled in one of two ways:

1. **Static (web.config)**: The database password is hard-coded directly in `web.config` as plain text. This is committed to source control and accessible to anyone with repository access.
2. **Environment variables (container)**: When running in a container, secrets can be injected as environment variables (`DB_HOST`, `DB_PORT`, `DB_NAME`, `DB_USER`, `DB_PASSWORD`). This relies entirely on the container orchestration platform (e.g., Docker run `-e` flags, Kubernetes `env`/`envFrom` with a Secret object, or a CI/CD pipeline secret injection) — no identity-based access model or managed identity is used.

No service principal, managed identity, RBAC policy, or Key Vault reference is configured. The recommended remediation is to remove the plain-text credential from `web.config`, use a secrets manager or Kubernetes Secret, and reference it via environment variable injection at runtime.

## Feature Flags

No feature flag framework (Spring Feature Flags, .NET FeatureManagement, LaunchDarkly, Unleash, or custom toggles) is configured. No `@ConditionalOnProperty`, conditional compilation symbols, or A/B testing infrastructure is present.

| Flag Name | Default | Controlled By |
|-----------|---------|--------------|
| _(none detected)_ | — | — |

## Framework & Runtime Versions

| Component | Version | Source |
|-----------|---------|--------|
| Target Framework | .NET Framework 4.8 | `ZavaCurrencyService.csproj` (`TargetFrameworkVersion=v4.8`) |
| ASP.NET | 4.8 | `web.config` (`targetFramework="4.8"`) |
| WCF (System.ServiceModel) | Built-in .NET Framework 4.8 | `ZavaCurrencyService.csproj` `<Reference>` |
| C# Language | MSBuild default for .NET 4.8 (C# 7.3) | `ZavaCurrencyService.csproj` (MSBuild ToolsVersion="4.0") |
| Mono Runtime (container) | 6.12 | `Dockerfile` (`FROM mono:6.12`) |
| Mono XSP4 Web Server | Bundled with Mono 6.12 | `Dockerfile` (`apt-get install mono-xsp4`) |
| Docker Base Image | mono:6.12 (Debian Buster-based) | `Dockerfile` |
| MSBuild / Mono Compiler | mcs (Mono C# compiler bundled in mono:6.12) | `Dockerfile` (`RUN mcs ...`) |
