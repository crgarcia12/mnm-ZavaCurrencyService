# Dependency Map

ZavaCurrencyService has no external NuGet package dependencies. The project relies exclusively on built-in .NET Framework 4.8 Base Class Library (BCL) assemblies declared in `ZavaCurrencyService.csproj`.

## Dependencies

```mermaid
flowchart LR
    App["ZavaCurrencyService\n.NET Framework 4.8"]

    subgraph Web["Web / Service Framework"]
        SvcModel["System.ServiceModel\nWCF - built-in"]
        SysWeb["System.Web\nASP.NET - built-in"]
    end
    subgraph DB["Database / Data Access"]
        SysData["System.Data\nADO.NET - built-in"]
    end
    subgraph Serial["Serialization"]
        RuntimeSerial["System.Runtime.Serialization\nDataContract - built-in"]
    end
    subgraph Core["Core Framework"]
        System["System\nCore BCL - built-in"]
        SysConfig["System.Configuration\nConfig API - built-in"]
        SysCore["System.Core\nLINQ and more - built-in"]
    end

    App -->|"service hosting"| Web
    App -->|"data access"| DB
    App -->|"serialization"| Serial
    App -->|"runtime"| Core
```

### Dependency Summary

| Category | Count | Key Libraries | Notes |
|----------|-------|--------------|-------|
| Web / Service Framework | 2 | System.ServiceModel (WCF), System.Web (ASP.NET) | Built-in .NET Framework 4.8 assemblies; WCF and classic ASP.NET are Windows-only |
| Database / Data Access | 1 | System.Data (ADO.NET) | Built-in; uses SqlClient for SQL Server connectivity |
| Serialization | 1 | System.Runtime.Serialization | Built-in; used for WCF DataContract/DataMember attributes |
| Core Framework | 3 | System, System.Configuration, System.Core | Built-in BCL assemblies |

### Version & Compatibility Risks

All dependencies are built-in assemblies of .NET Framework 4.8, which is in long-term support (LTS) but limited to Windows and is not the forward path for .NET modernization. `System.ServiceModel` (WCF) has no direct equivalent in .NET Core/.NET 5+; migration would require adopting CoreWCF (a community port), gRPC, or a REST API. `System.Web` (classic ASP.NET) does not exist in .NET Core at all and would need to be replaced with ASP.NET Core middleware. `System.Data.SqlClient` has been superseded by `Microsoft.Data.SqlClient` on .NET 5+ platforms. No NuGet packages are used, so there are no transitive dependency version conflicts, but the reliance on Windows-only BCL components is the primary modernization concern.

### Notable Observations

- **Zero external NuGet packages**: The project has an empty `packages.config` and uses only framework-built-in assemblies, making the dependency footprint extremely small but tightly coupled to .NET Framework.
- **WCF dependency blocks cross-platform migration**: `System.ServiceModel` (WCF server-side hosting) is Windows-only and has no .NET Core equivalent in the BCL; CoreWCF or a protocol change to REST/gRPC would be required for cross-platform deployment.
- **System.Web is incompatible with .NET Core**: The `HealthHandler` uses `System.Web.IHttpHandler`, which cannot run on .NET 5+. Migrating requires rewriting as ASP.NET Core middleware or a minimal API endpoint.
- **SQL Server driver is legacy**: `System.Data.SqlClient` (part of `System.Data`) is the legacy SQL Server driver; modern .NET recommends `Microsoft.Data.SqlClient` which supports newer authentication modes and TLS options.

## Test Dependencies

No test dependencies detected.

Total test-scope dependencies: 0

No test projects or test framework references were found in the repository. There are no unit, integration, or functional tests present. This represents a significant gap in test coverage that should be addressed before any migration effort.
