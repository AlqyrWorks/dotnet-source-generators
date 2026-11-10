---
title: Entity Framework Core
layout: default
nav_order: 4
permalink: /entity-framework/
---

# FlyingTarrask.EntityFrameworkCore

Generates `ApplyConfiguration` calls and EF interceptor DI registration from public types.

```xml
<PackageReference Include="FlyingTarrask.EntityFrameworkCore" Version="0.1.2" />
```

## Entity configurations

Mark public concrete `IEntityTypeConfiguration<T>` types that have a public parameterless constructor. Call `ApplyEntityConfigurations` once on the `ModelBuilder`. Do not put the attribute on open generic bases.

Without the generator you would list every `builder.ApplyConfiguration(new ItemConfiguration())` in `OnModelCreating`. Invalid types fail the build with `FEC001`.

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

## Interceptors

Mark public concrete `IInterceptor` types (including `ISaveChangesInterceptor`). Call `AddEntityInterceptors` on the service collection and again on the `DbContext` options with the `IServiceProvider`. Constructor parameters are resolved from DI (`AddScoped`); the generator does not `new` the type.

Without the generator you would keep a `Type[]` of interceptors, `AddScoped` each one, and `AddInterceptors(GetRequiredService(...))`. Registration order is ordinal by fully qualified type name. Invalid types fail the build with `FEC002`.

```csharp
[Interceptor]
public sealed class CreatedAtInterceptor : ISaveChangesInterceptor
{
	public InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
	{
		return result;
	}

	public ValueTask<InterceptionResult<int>> SavingChangesAsync(
		DbContextEventData eventData,
		InterceptionResult<int> result,
		CancellationToken cancellationToken = default)
	{
		return ValueTask.FromResult(SavingChanges(eventData, result));
	}
}

services.AddEntityInterceptors();
services.AddDbContextPool<AppDbContext>((sp, options) =>
{
	options.UseNpgsql(connectionString);
	options.AddEntityInterceptors(sp);
});
```

An interceptor with constructor parameters is registered the same way; DI supplies the arguments:

```csharp
[Interceptor]
public sealed class OwnedByUserInterceptor(ICurrentUser user) : ISaveChangesInterceptor
{
	// ...
}
```

## Diagnostics

| Id | When |
| --- | --- |
| `FEC001` | Configuration type is not a public concrete `IEntityTypeConfiguration<T>` with a public parameterless constructor |
| `FEC002` | Interceptor type is not a public concrete `IInterceptor` with a public constructor |
