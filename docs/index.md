---
title: Home
layout: default
nav_order: 1
description: Source generators that emit the registrations you would otherwise write by hand.
permalink: /
---

# FlyingTarrask source generators

These packages do not add a framework, a new programming model, or extra features on top of ASP.NET Core and EF Core. They only generate the wiring you would otherwise write by hand: `MapGet` / `MapPost` / …, `UseMiddleware`, `MapGroup`, `AddEndpointFilter`, `ApplyConfiguration`, `AddInterceptors`. The point is to stop forgetting a registration when you add a type.

Two independent NuGet packages:

| Package | What it generates |
| --- | --- |
| [FlyingTarrask.Endpoints]({{ site.baseurl }}{% link endpoints.md %}) | `MapEndpoints` — HTTP endpoints, route groups, filters, middleware |
| [FlyingTarrask.EntityFrameworkCore]({{ site.baseurl }}{% link entity-framework.md %}) | `ApplyEntityConfigurations` and `AddEntityInterceptors` |

Start with [Install]({{ site.baseurl }}{% link install.md %}).
