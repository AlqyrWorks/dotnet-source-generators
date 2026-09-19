# FlyingTarrask source generators

NuGet packages on GitHub Packages (`FlyingTarrask.Endpoints`, `FlyingTarrask.EntityFrameworkCore`).

## Usage

Feed (auth required, even for public packages):

```text
https://nuget.pkg.github.com/FlyingTarrask/index.json
```

```xml
<packageSources>
  <add key="github-flyingtarrask" value="https://nuget.pkg.github.com/FlyingTarrask/index.json" />
</packageSources>
```

```xml
<PackageReference Include="FlyingTarrask.Endpoints" Version="0.1.0" />
<PackageReference Include="FlyingTarrask.EntityFrameworkCore" Version="0.1.0" />
```

Do not set `DevelopmentDependency` on these references: the attributes assemblies are runtime dependencies.

### Endpoints

Call `MapEndpoints` once. It registers `[Middleware]` types, then maps `[RouteGroup]` and HTTP endpoints.

```csharp
app.MapEndpoints();
```

HTTP types are public non-generic classes with `[Get]` / `[Post]` / `[Put]` / `[Patch]` / `[Delete]` / `[Head]` / `[Options]` and one public static `Handle` or `HandleAsync`. The generator uses the `Delegate` overload of `Map*`, so RDF binding, filters, and OpenAPI metadata on that method apply. Optional `Configure(RouteHandlerBuilder)` receives the builder (`WithName`, `Produces`, `AddEndpointFilter`, …).

```csharp
[Get("/items/{id}")]
public static class GetItem
{
	public static IResult Handle(int id) => Results.Ok(id);

	public static void Configure(RouteHandlerBuilder builder) =>
		builder.WithName("GetItem").Produces<int>();
}
```

`[RouteGroup("prefix")]` types only have `Configure(RouteGroupBuilder)` (no `Handle`). Empty prefix is valid. Nest an endpoint or another group with `[UseGroup(typeof(TheGroup))]`. Cycles and self-references fail the build (`FTE003`).

```csharp
[RouteGroup("/api")]
public static class ApiGroup
{
	public static void Configure(RouteGroupBuilder group) => group.RequireAuthorization();
}

[Get("/items")]
[UseGroup(typeof(ApiGroup))]
public static class ListItems
{
	public static IResult Handle() => Results.Ok();
}
```

`[Middleware]` types have one public static `Handle` / `HandleAsync` that returns `Task` or `ValueTask` and takes `HttpContext` plus `RequestDelegate`. Extra parameters are resolved from DI; `CancellationToken` uses `RequestAborted`. Constructor types on `[Middleware(typeof(Other))]` run first (topological order; cycles fail with `FTM002`).

```csharp
[Middleware]
public static class RequestId
{
	public static Task Handle(HttpContext context, RequestDelegate next)
	{
		context.Response.Headers["X-Request-Id"] = Guid.NewGuid().ToString("N");
		return next(context);
	}
}
```

### Entity Framework Core

Mark public concrete `IEntityTypeConfiguration<T>` types that have a public parameterless constructor. Do not put the attribute on open generic bases.

```csharp
[EntityConfiguration]
public sealed class ItemConfiguration : IEntityTypeConfiguration<Item>
{
	public void Configure(EntityTypeBuilder<Item> builder) => builder.HasKey(x => x.Id);
}
```

```csharp
protected override void OnModelCreating(ModelBuilder modelBuilder)
{
	modelBuilder.ApplyEntityConfigurations();
}
```

## Maintenance

Version is `<Version>` in `Directory.Build.props`. Shared discovery code in `src/FlyingTarrask.Generators.Shared` is not a public package; it ships inside each analyzer folder.

Pack:

```bash
dotnet pack src/FlyingTarrask.Endpoints.Attributes/FlyingTarrask.Endpoints.Attributes.csproj -c Release -o artifacts
dotnet pack src/FlyingTarrask.EntityFrameworkCore.Attributes/FlyingTarrask.EntityFrameworkCore.Attributes.csproj -c Release -o artifacts
```

Each nupkg must contain the attributes DLL under `lib/netstandard2.0/` and the generator plus `FlyingTarrask.Generators.Shared.dll` under `analyzers/dotnet/cs/`.

Publish only through Forgejo (`.forgejo/workflows/pack.yaml`). Tag `v*` must match `<Version>` (example: `0.1.0` → `v0.1.0`). A pre-release is a version suffix in props and on the tag (`0.1.0-alpha.1` / `v0.1.0-alpha.1`).
