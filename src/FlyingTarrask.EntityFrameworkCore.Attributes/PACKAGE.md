# FlyingTarrask.EntityFrameworkCore

Compile-time `ApplyConfiguration` and EF interceptor DI registration. Not a framework: it emits the registrations you would write by hand.

```xml
<PackageReference Include="FlyingTarrask.EntityFrameworkCore" Version="0.1.2" />
```

```csharp
modelBuilder.ApplyEntityConfigurations();
services.AddEntityInterceptors();
options.AddEntityInterceptors(sp);
```

Docs: <https://flyingtarrask.github.io/dotnet-source-generators/entity-framework/>
