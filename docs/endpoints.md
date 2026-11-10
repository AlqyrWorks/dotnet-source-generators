---
title: Endpoints
layout: default
nav_order: 3
permalink: /endpoints/
---

# FlyingTarrask.Endpoints

Generates `MapGet` / `MapPost` / …, `MapGroup`, and pipeline middleware from public types. Call `MapEndpoints` once.

```xml
<PackageReference Include="FlyingTarrask.Endpoints" Version="0.1.2" />
```

```csharp
var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();
app.MapEndpoints();
app.Run();
```

Without the generator you would keep a growing list of `app.MapGet(...)`, `app.MapGroup(...)`, and `app.UseMiddleware<T>()` in `Program.cs`. A public type plus an attribute is enough; `MapEndpoints` picks it up at compile time.

## HTTP endpoints

Public non-generic class, one of `[Get]` / `[Post]` / `[Put]` / `[Patch]` / `[Delete]` / `[Head]` / `[Options]`, and one public static `Handle` or `HandleAsync`. The generator uses the `Delegate` overload of `Map*`, so parameter binding, filters, and OpenAPI metadata on that method apply. Optional `Configure(RouteHandlerBuilder)` receives the builder (`WithName`, `Produces`, `AddEndpointFilter`, …).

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

Invalid types fail the build with `FTE001`.

## Route groups

`[RouteGroup("prefix")]` types only have `Configure(RouteGroupBuilder)` (no `Handle`). Empty prefix is valid. Nest an endpoint or another group with `[UseGroup(typeof(TheGroup))]`. Cycles and self-references fail the build (`FTE003`). Invalid group types are `FTE002`.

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

## Filters

`[EndpointFilter]` types only have `Configure(IEndpointConventionBuilder)` (the same `AddEndpointFilter` surface on a route and on a group). Attach one with `[UseFilter(typeof(TheFilter))]` on an HTTP endpoint or on a `[RouteGroup]`. Repeat `[UseFilter]` for more than one; declaration order is registration order. A filter that nobody references is not emitted.

`[GlobalEndpointFilter]` uses the same `Configure` and is applied to every endpoint `MapEndpoints` maps, on a root `MapGroup("")`. It cannot be passed to `[UseFilter]`. Endpoints mapped outside `MapEndpoints` are unchanged. Several global filters are registered in type-name order. On the way back from the handler, the outermost filter sees the final return value: globals, then ancestor groups, then the endpoint's `[UseFilter]`s, then that endpoint's `Configure(RouteHandlerBuilder)`.

```csharp
[GlobalEndpointFilter]
public static class Audit
{
	public static void Configure(IEndpointConventionBuilder builder) =>
		builder.AddEndpointFilter((context, next) => next(context));
}

[EndpointFilter]
public static class Extra
{
	public static void Configure(IEndpointConventionBuilder builder) =>
		builder.AddEndpointFilter((context, next) => next(context));
}

[Get("/items")]
[UseFilter(typeof(Extra))]
public static class ListItems
{
	public static IResult Handle() => Results.Ok();
}
```

Invalid filter types are `FTE004`. A `[UseFilter]` target that is not an `[EndpointFilter]` is `FTE005`. Attaching a `[GlobalEndpointFilter]`, or combining the two attributes, is `FTE006`.

## Middleware

`[Middleware]` types have one public static `Handle` / `HandleAsync` that returns `Task` or `ValueTask` and takes `HttpContext` plus `RequestDelegate`. Extra parameters come from DI; `CancellationToken` uses `RequestAborted`. Constructor types on `[Middleware(typeof(Other))]` run first (topological order; cycles fail with `FTM002`). Invalid middleware types are `FTM001`.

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

[Middleware(typeof(RequestId))]
public static class Timing
{
	public static async Task Handle(HttpContext context, RequestDelegate next, ILogger<Timing> logger)
	{
		var start = Stopwatch.GetTimestamp();
		await next(context);
		logger.LogInformation("Elapsed {Elapsed}", Stopwatch.GetElapsedTime(start));
	}
}
```

`MapEndpoints` registers middleware first, then maps groups and HTTP endpoints.

## Diagnostics

| Id | When |
| --- | --- |
| `FTE001` | HTTP type is not a public non-generic class with a single `Handle` / `HandleAsync` |
| `FTE002` | Route group type is invalid (for example it has `Handle`) |
| `FTE003` | `[UseGroup]` cycle or self-reference |
| `FTE004` | Endpoint filter type is invalid |
| `FTE005` | `[UseFilter]` target is not an `[EndpointFilter]` |
| `FTE006` | `[GlobalEndpointFilter]` is attached or combined with `[EndpointFilter]` |
| `FTM001` | Middleware type is invalid |
| `FTM002` | `[Middleware(typeof(...))]` cycle |
