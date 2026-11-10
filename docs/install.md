---
title: Install
layout: default
nav_order: 2
permalink: /install/
---

# Install

Canonical feed is nuget.org (no extra `nuget.config`). Until the first nuget.org version exists, restore from [GitHub Packages](#github-packages).

```xml
<ItemGroup>
  <PackageReference Include="FlyingTarrask.Endpoints" Version="0.1.2" />
  <PackageReference Include="FlyingTarrask.EntityFrameworkCore" Version="0.1.2" />
</ItemGroup>
```

Reference only the packages you use. Do not set `DevelopmentDependency` on these references: the attributes assemblies are runtime dependencies.

Version is `<Version>` in `Directory.Build.props` of this repository. Match the nupkg you restore; the examples on these pages track that value.

## After restore

The nupkg ships attributes under `lib/netstandard2.0/` and the generator plus `FlyingTarrask.Generators.Shared.dll` under `analyzers/dotnet/cs/`. You do not add a `ProjectReference` to the generator.

## GitHub Packages

Same package IDs at `https://nuget.pkg.github.com/FlyingTarrask/index.json`. Auth is required even for public packages (`read:packages`).

```xml
<packageSources>
  <add key="nuget.org" value="https://api.nuget.org/v3/index.json" protocolVersion="3" />
  <add key="github-flyingtarrask" value="https://nuget.pkg.github.com/FlyingTarrask/index.json" />
</packageSources>
```

Next: [Endpoints]({{ site.baseurl }}{% link endpoints.md %}) or [Entity Framework Core]({{ site.baseurl }}{% link entity-framework.md %}).
