# AlqyrWorks.EntityFrameworkCore

Compile-time `ApplyConfiguration` and EF interceptor DI registration. Not a framework: it emits the registrations you would write by hand.

```xml
<PackageReference Include="AlqyrWorks.EntityFrameworkCore" Version="0.2.0" />
```

```csharp
modelBuilder.ApplyEntityConfigurations();
services.AddEntityInterceptors();
options.AddEntityInterceptors(sp);
```

Docs: <https://alqyrworks.github.io/dotnet-source-generators/entity-framework/>
