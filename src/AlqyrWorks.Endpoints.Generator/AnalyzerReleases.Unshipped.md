; Unshipped analyzer release
; https://github.com/dotnet/roslyn-analyzers/blob/main/src/Microsoft.CodeAnalysis.Analyzers/ReleaseTrackingAnalyzers.Help.md

### New Rules

Rule ID | Category | Severity | Notes
--------|----------|----------|-------
FTE001 | AlqyrWorks.Endpoints | Error | Invalid HTTP endpoint type
FTE002 | AlqyrWorks.Endpoints | Error | Invalid route group type
FTE003 | AlqyrWorks.Endpoints | Error | Route group cycle
FTE004 | AlqyrWorks.Endpoints | Error | Invalid endpoint filter type
FTE005 | AlqyrWorks.Endpoints | Error | Invalid UseFilter target
FTE006 | AlqyrWorks.Endpoints | Error | Global endpoint filter cannot be attached
FTM001 | AlqyrWorks.Endpoints | Error | Invalid HTTP middleware type
FTM002 | AlqyrWorks.Endpoints | Error | Middleware dependency cycle
