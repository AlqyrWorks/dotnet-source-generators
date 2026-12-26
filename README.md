# AlqyrWorks source generators

These packages do not add a framework, a new programming model, or extra features on top of ASP.NET Core and EF Core. They only generate the wiring you would otherwise write by hand: `MapGet` / `MapPost` / …, `UseMiddleware`, `MapGroup`, `AddEndpointFilter`, `ApplyConfiguration`, `AddInterceptors`. The point is to stop forgetting a registration when you add a type.

Documentation (install, Endpoints, Entity Framework Core):

- Site: <https://alqyrworks.github.io/dotnet-source-generators/>
- Source: [`docs/`](docs/)

## Install

Canonical feed is nuget.org. Until the first nuget.org publish, restore from GitHub Packages. See [Install](docs/install.md). Do not set `DevelopmentDependency` on these references: the attributes assemblies are runtime dependencies.

```xml
<PackageReference Include="AlqyrWorks.Endpoints" Version="0.2.0" />
<PackageReference Include="AlqyrWorks.EntityFrameworkCore" Version="0.2.0" />
```

## Maintenance

Version is `<Version>` in `Directory.Build.props`. Shared discovery code in `src/AlqyrWorks.Generators.Shared` is not a public package; it ships inside each analyzer folder.

```bash
dotnet pack src/AlqyrWorks.Endpoints.Attributes/AlqyrWorks.Endpoints.Attributes.csproj -c Release -o artifacts
dotnet pack src/AlqyrWorks.EntityFrameworkCore.Attributes/AlqyrWorks.EntityFrameworkCore.Attributes.csproj -c Release -o artifacts
```

Each nupkg must contain the attributes DLL under `lib/netstandard2.0/`, `PACKAGE.md` at the root, and the generator plus `AlqyrWorks.Generators.Shared.dll` under `analyzers/dotnet/cs/`.

Publish nuget.org from GitHub Actions (`.github/workflows/publish-nuget.yml`) and GitHub Packages from Forgejo (`.forgejo/workflows/pack.yaml`). Tag `v*` must match `<Version>` (example: `0.2.0` → `v0.2.0`). See [Publish](docs/publish.md).
