---
title: Publish
layout: default
nav_order: 5
permalink: /publish/
---

# Publish

Public packages go to [nuget.org](https://www.nuget.org). GitHub Packages stays an org feed. CI packs and pushes; do not `dotnet nuget push` from a workstation.

Tag `v*` must match `<Version>` in `Directory.Build.props` (example: `0.2.0` → `v0.2.0`). A pre-release is a version suffix in props and on the tag (`0.1.0-alpha.1` / `v0.1.0-alpha.1`). nuget.org publish is `.github/workflows/publish-nuget.yml` on tags matching `v*.*.*`. GitHub Packages publish is `.forgejo/workflows/pack.yaml`. `workflow_dispatch` on either job packs HEAD at the version in props (retry). Tag jobs still require the name match. Manual GitHub runs default to pack-only (`dry_run`); set `dry_run` to false to publish.

## nuget.org (canonical)

Publishing uses [Trusted Publishing](https://learn.microsoft.com/nuget/nuget-org/trusted-publishing) (OIDC) from GitHub Actions. The nuget.org policy is named `dotnet-source-generators` for repository `AlqyrWorks/dotnet-source-generators`, workflow file `publish-nuget.yml`, with Environment left blank. The job therefore does not set `environment:`.

1. Keep a nuget.org account with 2FA. First push owns `AlqyrWorks.Endpoints` and `AlqyrWorks.EntityFrameworkCore` forever unless you add co-owners — use an account the org can keep.
2. The workflow exchanges a GitHub OIDC token for a short-lived nuget.org API key (`NuGet/login@v1`), then `dotnet nuget push` to `https://api.nuget.org/v3/index.json`. No long-lived nuget.org API key is stored in GitHub.
3. After the first versions exist, optionally email account@nuget.org to reserve prefix `AlqyrWorks` (check mark on nuget.org; not required to publish).

IDs were unused on nuget.org when this plan landed. Re-check before the first push if this document is old.

## GitHub Packages (org)

`.forgejo/workflows/pack.yaml` pushes nupkgs to `https://nuget.pkg.github.com/AlqyrWorks/index.json` with secret `GH_PACKAGES_TOKEN` (`write:packages` / `read:packages`). Consumers of the public packages should use nuget.org and do not need that feed.

## Pack locally (no push)

```bash
dotnet pack src/AlqyrWorks.Endpoints.Attributes/AlqyrWorks.Endpoints.Attributes.csproj -c Release -o artifacts
dotnet pack src/AlqyrWorks.EntityFrameworkCore.Attributes/AlqyrWorks.EntityFrameworkCore.Attributes.csproj -c Release -o artifacts
```

Each nupkg must contain the attributes DLL under `lib/netstandard2.0/`, `PACKAGE.md` at the root, and the generator plus `AlqyrWorks.Generators.Shared.dll` under `analyzers/dotnet/cs/`.
