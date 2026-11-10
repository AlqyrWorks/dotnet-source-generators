# FlyingTarrask source generators

These packages do not add a framework, a new programming model, or extra features on top of ASP.NET Core and EF Core. They only generate the wiring you would otherwise write by hand: `MapGet` / `MapPost` / …, `UseMiddleware`, `MapGroup`, `AddEndpointFilter`, `ApplyConfiguration`, `AddInterceptors`. The point is to stop forgetting a registration when you add a type.

Documentation (install, Endpoints, Entity Framework Core):

- Site: <https://flyingtarrask.github.io/dotnet-source-generators/>
- Source: [`docs/`](docs/)

## Install

Feed (auth required, even for public packages): `https://nuget.pkg.github.com/FlyingTarrask/index.json`

See [Install](docs/install.md) for `nuget.config` and `PackageReference`. Do not set `DevelopmentDependency` on these references: the attributes assemblies are runtime dependencies.

```xml
<PackageReference Include="FlyingTarrask.Endpoints" Version="0.1.2" />
<PackageReference Include="FlyingTarrask.EntityFrameworkCore" Version="0.1.2" />
```

## Maintenance

Version is `<Version>` in `Directory.Build.props`. Shared discovery code in `src/FlyingTarrask.Generators.Shared` is not a public package; it ships inside each analyzer folder.

```bash
dotnet pack src/FlyingTarrask.Endpoints.Attributes/FlyingTarrask.Endpoints.Attributes.csproj -c Release -o artifacts
dotnet pack src/FlyingTarrask.EntityFrameworkCore.Attributes/FlyingTarrask.EntityFrameworkCore.Attributes.csproj -c Release -o artifacts
```

Each nupkg must contain the attributes DLL under `lib/netstandard2.0/` and the generator plus `FlyingTarrask.Generators.Shared.dll` under `analyzers/dotnet/cs/`.

Publish only through Forgejo (`.forgejo/workflows/pack.yaml`). Tag `v*` must match `<Version>` (example: `0.1.2` → `v0.1.2`). A pre-release is a version suffix in props and on the tag (`0.1.0-alpha.1` / `v0.1.0-alpha.1`).
