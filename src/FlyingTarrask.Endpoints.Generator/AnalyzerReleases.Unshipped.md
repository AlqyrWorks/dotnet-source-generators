; Unshipped analyzer release
; https://github.com/dotnet/roslyn-analyzers/blob/main/src/Microsoft.CodeAnalysis.Analyzers/ReleaseTrackingAnalyzers.Help.md

### New Rules

Rule ID | Category | Severity | Notes
--------|----------|----------|-------
FTE001 | FlyingTarrask.Endpoints | Error | Invalid HTTP endpoint type
FTE002 | FlyingTarrask.Endpoints | Error | Invalid route group type
FTE003 | FlyingTarrask.Endpoints | Error | Route group cycle
FTE004 | FlyingTarrask.Endpoints | Error | Invalid endpoint filter type
FTE005 | FlyingTarrask.Endpoints | Error | Invalid UseFilter target
FTE006 | FlyingTarrask.Endpoints | Error | Global endpoint filter cannot be attached
FTM001 | FlyingTarrask.Endpoints | Error | Invalid HTTP middleware type
FTM002 | FlyingTarrask.Endpoints | Error | Middleware dependency cycle
