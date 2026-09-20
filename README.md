# FlyingTarrask source generators

These packages do not add a framework, a new programming model, or extra features on top of ASP.NET Core and EF Core. They only generate the wiring you would otherwise write by hand: `MapGet` / `MapPost` / …, `UseMiddleware`, `MapGroup`, `ApplyConfiguration`, `AddInterceptors`. The point is to stop forgetting a registration when you add a type.

Two independent packages on GitHub Packages:

- [`FlyingTarrask.Endpoints`](#flyingtarraskendpoints) — HTTP endpoints, route groups, middleware
- [`FlyingTarrask.EntityFrameworkCore`](#flyingtarraskentityframeworkcore) — entity configurations and interceptors

Feed (auth required, even for public packages):

```text
https://nuget.pkg.github.com/FlyingTarrask/index.json
```

```xml
<packageSources>
  <add key="github-flyingtarrask" value="https://nuget.pkg.github.com/FlyingTarrask/index.json" />
</packageSources>
```

Do not set `DevelopmentDependency` on these references: the attributes assemblies are runtime dependencies.

---

## FlyingTarrask.Endpoints

```xml
<PackageReference Include="FlyingTarrask.Endpoints" Version="0.1.1" />
```

Call `MapEndpoints` once. It registers `[Middleware]` types, then maps `[RouteGroup]` and HTTP endpoints.

```csharp
var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();
app.MapEndpoints();
app.Run();
```

Without the generator you would keep a growing list of `app.MapGet(...)`, `app.MapGroup(...)`, and `app.UseMiddleware<T>()` in `Program.cs`. With it, a public type plus an attribute is enough; `MapEndpoints` picks the type up at compile time.

### HTTP endpoints

Public non-generic class, `[Get]` / `[Post]` / `[Put]` / `[Patch]` / `[Delete]` / `[Head]` / `[Options]`, and one public static `Handle` or `HandleAsync`. The generator uses the `Delegate` overload of `Map*`, so parameter binding, filters, and OpenAPI metadata on that method apply. Optional `Configure(RouteHandlerBuilder)` receives the builder (`WithName`, `Produces`, `AddEndpointFilter`, …).

```csharp
[Get("/items/{id}")]
public static class GetItem
{
	public static IResult Handle(int id) => Results.Ok(id);

	public static void Configure(RouteHandlerBuilder builder) =>
		builder.WithName("GetItem").Produces<int>();
}

[Post("/items")]
public static class CreateItem
{
	public static IResult Handle(Item body) => Results.Created($"/items/{body.Id}", body);
}
```

### Route groups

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

### Middleware

`[Middleware]` types have one public static `Handle` / `HandleAsync` that returns `Task` or `ValueTask` and takes `HttpContext` plus `RequestDelegate`. Extra parameters come from DI; `CancellationToken` uses `RequestAborted`. Constructor types on `[Middleware(typeof(Other))]` run first (topological order; cycles fail with `FTM002`).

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

---

## FlyingTarrask.EntityFrameworkCore

```xml
<PackageReference Include="FlyingTarrask.EntityFrameworkCore" Version="0.1.1" />
```

### Entity configurations

Mark public concrete `IEntityTypeConfiguration<T>` types that have a public parameterless constructor. Call `ApplyEntityConfigurations` once on the `ModelBuilder`. Do not put the attribute on open generic bases.

Without the generator you would list every `builder.ApplyConfiguration(new ItemConfiguration())` in `OnModelCreating`. The attribute is the discovery hook; the extension emits those calls.

```csharp
[EntityConfiguration]
public sealed class ItemConfiguration : IEntityTypeConfiguration<Item>
{
	public void Configure(EntityTypeBuilder<Item> builder) => builder.HasKey(x => x.Id);
}

public sealed class AppDbContext : DbContext
{
	public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
	{
	}

	protected override void OnModelCreating(ModelBuilder modelBuilder)
	{
		modelBuilder.ApplyEntityConfigurations();
	}
}
```

### Interceptors

Mark public concrete `IInterceptor` types (including `ISaveChangesInterceptor`). Call `AddEntityInterceptors` on the service collection and again on the `DbContext` options with the `IServiceProvider`. Constructor parameters are resolved from DI (`AddScoped`); the generator does not `new` the type.

Without the generator you would keep a `Type[]` of interceptors, `AddScoped` each one, and `AddInterceptors(GetRequiredService(...))`. Registration order is ordinal by fully qualified type name.

```csharp
[Interceptor]
public sealed class CreatedAtInterceptor : ISaveChangesInterceptor
{
	public InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
	{
		return result;
	}
}

services.AddEntityInterceptors();
services.AddDbContextPool<AppDbContext>((sp, options) =>
{
	options.UseNpgsql(connectionString);
	options.AddEntityInterceptors(sp);
});
```

---

## Maintenance

Version is `<Version>` in `Directory.Build.props`. Shared discovery code in `src/FlyingTarrask.Generators.Shared` is not a public package; it ships inside each analyzer folder.

Pack:

```bash
dotnet pack src/FlyingTarrask.Endpoints.Attributes/FlyingTarrask.Endpoints.Attributes.csproj -c Release -o artifacts
dotnet pack src/FlyingTarrask.EntityFrameworkCore.Attributes/FlyingTarrask.EntityFrameworkCore.Attributes.csproj -c Release -o artifacts
```

Each nupkg must contain the attributes DLL under `lib/netstandard2.0/` and the generator plus `FlyingTarrask.Generators.Shared.dll` under `analyzers/dotnet/cs/`.

Publish only through Forgejo (`.forgejo/workflows/pack.yaml`). Tag `v*` must match `<Version>` (example: `0.1.0` → `v0.1.0`). A pre-release is a version suffix in props and on the tag (`0.1.0-alpha.1` / `v0.1.0-alpha.1`).
