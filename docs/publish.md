---
title: Publish
layout: default
nav_order: 5
permalink: /publish/
---

# Publish

Public packages go to [nuget.org](https://www.nuget.org). GitHub Packages stays an org feed. CI packs and pushes; do not `dotnet nuget push` from a workstation.

Tag `v*` must match `<Version>` in `Directory.Build.props` (example: `0.1.2` → `v0.1.2`). A pre-release is a version suffix in props and on the tag (`0.1.0-alpha.1` / `v0.1.0-alpha.1`). The job is `.forgejo/workflows/pack.yaml`. `workflow_dispatch` packs HEAD at the version in props (retry). Tag jobs still require the name match.

## nuget.org (canonical)

1. Create a nuget.org account with 2FA. First push owns `FlyingTarrask.Endpoints` and `FlyingTarrask.EntityFrameworkCore` forever unless you add co-owners — use an account the org can keep.
2. Create an API key with **Push** on new package IDs (first publish) and on those two IDs afterwards.
3. Store it as Forgejo Actions secret `NUGET_ORG_API_KEY`. Tag builds fail if that secret is missing.
4. After the first versions exist, optionally email account@nuget.org to reserve prefix `FlyingTarrask` (check mark on nuget.org; not required to publish).

nuget.org trusted publishing (OIDC) is GitHub Actions / GitLab, not Forgejo. This repo pushes with the API key.

IDs were unused on nuget.org when this plan landed. Re-check before the first push if this document is old.

## GitHub Packages (org)

The same job still pushes nupkgs to `https://nuget.pkg.github.com/FlyingTarrask/index.json` with secret `GH_PACKAGES_TOKEN` (`write:packages` / `read:packages`). Consumers of the public packages should use nuget.org and do not need that feed.

## Pack locally (no push)

```bash
dotnet pack src/FlyingTarrask.Endpoints.Attributes/FlyingTarrask.Endpoints.Attributes.csproj -c Release -o artifacts
dotnet pack src/FlyingTarrask.EntityFrameworkCore.Attributes/FlyingTarrask.EntityFrameworkCore.Attributes.csproj -c Release -o artifacts
```

Each nupkg must contain the attributes DLL under `lib/netstandard2.0/`, `PACKAGE.md` at the root, and the generator plus `FlyingTarrask.Generators.Shared.dll` under `analyzers/dotnet/cs/`.
