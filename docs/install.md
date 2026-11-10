---
title: Install
layout: default
nav_order: 2
permalink: /install/
---

# Install

Packages are on GitHub Packages. Authentication is required even when the packages are public.

## NuGet feed

```text
https://nuget.pkg.github.com/FlyingTarrask/index.json
```

`nuget.config` at the solution root (or user-level config):

```xml
<?xml version="1.0" encoding="utf-8"?>
<configuration>
  <packageSources>
    <add key="nuget.org" value="https://api.nuget.org/v3/index.json" protocolVersion="3" />
    <add key="github-flyingtarrask" value="https://nuget.pkg.github.com/FlyingTarrask/index.json" />
  </packageSources>
</configuration>
```

A GitHub PAT with `read:packages` is enough to restore.

## Package references

Reference only the packages you use. Do not set `DevelopmentDependency` on these references: the attributes assemblies are runtime dependencies.

```xml
<ItemGroup>
  <PackageReference Include="FlyingTarrask.Endpoints" Version="0.1.2" />
  <PackageReference Include="FlyingTarrask.EntityFrameworkCore" Version="0.1.2" />
</ItemGroup>
```

Version is `<Version>` in `Directory.Build.props` of this repository. Match the nupkg you restore; the examples on these pages track that value.

## After restore

The nupkg ships attributes under `lib/netstandard2.0/` and the generator plus `FlyingTarrask.Generators.Shared.dll` under `analyzers/dotnet/cs/`. You do not add a `ProjectReference` to the generator.

Next: [Endpoints]({{ site.baseurl }}{% link endpoints.md %}) or [Entity Framework Core]({{ site.baseurl }}{% link entity-framework.md %}).
