# Dependency Map

ZavaCurrencyService has no third-party NuGet packages; it relies entirely on .NET Framework 4.8 built-in assemblies (BCL and framework libraries shipped with the runtime).

## Dependencies

```mermaid
flowchart LR
    App["ZavaCurrencyService"]

    subgraph Web["Web Frameworks"]
        SystemWeb["System.Web (ASP.NET) v4.8"]
        SystemSvcModel["System.ServiceModel (WCF) v4.8"]
    end
    subgraph DB["Database / ORM"]
        SystemData["System.Data (ADO.NET) v4.8"]
    end
    subgraph Util["Utilities / BCL"]
        System["System (BCL) v4.8"]
        SystemCore["System.Core (LINQ) v4.8"]
        SystemConfig["System.Configuration v4.8"]
        SystemRtSer["System.Runtime.Serialization v4.8"]
    end

    App -->|"web / WCF hosting"| Web
    App -->|"database access"| DB
    App -->|"utilities"| Util
```

### Dependency Summary

| Category | Count | Key Libraries | Notes |
|---|---|---|---|
| Web Frameworks | 2 | System.Web (ASP.NET), System.ServiceModel (WCF) | Legacy .NET Framework 4.8 assemblies; no upgrade path without rewrite |
| Database / ORM | 1 | System.Data (ADO.NET) | Direct SQL via SqlConnection/SqlCommand; no ORM layer |
| Utilities / BCL | 4 | System, System.Core, System.Configuration, System.Runtime.Serialization | Core .NET Framework runtime assemblies |

### Version & Compatibility Risks

All dependencies are .NET Framework 4.8 in-box assemblies with no third-party NuGet packages declared. While .NET Framework 4.8 remains supported by Microsoft, it is in maintenance mode and will not receive new features. `System.ServiceModel` (WCF) and `System.Web` (ASP.NET) are not available in .NET Core/.NET 5+; migrating to modern .NET requires replacing WCF with gRPC or ASP.NET Core minimal APIs and removing the `System.Web` dependency entirely. The `System.Data.SqlClient` namespace used for database access should be replaced with `Microsoft.Data.SqlClient` when targeting .NET 6+.

### Notable Observations

- **Zero third-party NuGet packages**: The service has no external library dependencies, making dependency management trivial but also indicating a very thin application stack reliant on aging framework primitives.
- **WCF (System.ServiceModel) is not portable**: WCF server-side hosting is unavailable in .NET Core/.NET 5+. Modernization requires migrating the SOAP contract to a different protocol (REST, gRPC) or using the community `CoreWCF` library.
- **System.Web dependency**: `System.Web` ties the application to IIS/Windows hosting and is incompatible with .NET Core. The `HealthHandler` (IHttpHandler) must be rewritten as ASP.NET Core middleware or a minimal API endpoint.
- **No logging framework**: The service uses no structured logging library (e.g., Serilog, NLog, Microsoft.Extensions.Logging), which limits observability and cloud-readiness.

## Test Dependencies

No test-scoped dependencies detected.

Total test-scope dependencies: 0

No test framework or test projects were found in the repository. The service has no automated test coverage, which is a significant risk for modernization efforts.
