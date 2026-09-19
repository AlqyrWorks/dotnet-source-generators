using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Threading;
using FlyingTarrask.Generators.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace FlyingTarrask.Endpoints.Generator;

[Generator(LanguageNames.CSharp)]
public sealed class MiddlewareGenerator : IIncrementalGenerator
{
	private const string AttributeName = "FlyingTarrask.Endpoints.MiddlewareAttribute";

	private static readonly DiagnosticDescriptor InvalidMiddleware = new(
		"FTM001",
		"Invalid HTTP middleware type",
		"'{0}' cannot be mapped: {1}",
		"FlyingTarrask.Endpoints",
		DiagnosticSeverity.Error,
		isEnabledByDefault: true);

	private static readonly DiagnosticDescriptor DependencyCycle = new(
		"FTM002",
		"Middleware dependency cycle",
		"Middleware dependency cycle involving: {0}",
		"FlyingTarrask.Endpoints",
		DiagnosticSeverity.Error,
		isEnabledByDefault: true);

	public void Initialize(IncrementalGeneratorInitializationContext context)
	{
		var hits = context.SyntaxProvider.ForAttributeWithMetadataName(
				AttributeName,
				static (node, _) => TypeDiscovery.IsTypeDeclaration(node),
				static (ctx, ct) => GetHit(ctx, ct))
			.Where(static hit => hit is not null)
			.Select(static (hit, _) => hit!.Value)
			.Collect();

		context.RegisterSourceOutput(hits, static (spc, collected) => Emit(spc, collected));
	}

	private static Hit? GetHit(GeneratorAttributeSyntaxContext context, CancellationToken cancellationToken)
	{
		cancellationToken.ThrowIfCancellationRequested();
		if (context.TargetSymbol is not INamedTypeSymbol type)
		{
			return null;
		}

		var name = TypeDiscovery.FullyQualifiedName(type);
		var typeError = TypeDiscovery.ValidatePublicConcreteNonGenericClass(type);
		if (typeError is not null)
		{
			return new Hit(name, "", "", false, "", typeError);
		}

		if (!TryReadHandle(type, context.SemanticModel.Compilation, out var handleName, out var valueTask, out var paramSpec, out var handleError))
		{
			return new Hit(name, "", "", false, "", handleError);
		}

		if (!TryReadDependsOn(context, out var dependsOn, out var dependsError))
		{
			return new Hit(name, handleName, paramSpec, valueTask, "", dependsError);
		}

		return new Hit(name, handleName, paramSpec, valueTask, dependsOn);
	}

	private static bool TryReadDependsOn(GeneratorAttributeSyntaxContext context, out string dependsOn, out string error)
	{
		dependsOn = "";
		error = "";
		if (context.Attributes.IsDefaultOrEmpty)
		{
			return true;
		}

		var names = new List<string>();
		foreach (var arg in context.Attributes[0].ConstructorArguments)
		{
			if (arg.Kind == TypedConstantKind.Array)
			{
				foreach (var item in arg.Values)
				{
					if (!TryAddDependency(item, names, out error))
					{
						return false;
					}
				}

				continue;
			}

			if (!TryAddDependency(arg, names, out error))
			{
				return false;
			}
		}

		dependsOn = string.Join("\n", names.Distinct(StringComparer.Ordinal));
		return true;
	}

	private static bool TryAddDependency(TypedConstant constant, List<string> names, out string error)
	{
		error = "";
		if (constant.IsNull)
		{
			return true;
		}

		if (constant.Value is not INamedTypeSymbol named || named.TypeKind == TypeKind.Error)
		{
			error = "DependsOn contains a type that could not be resolved";
			return false;
		}

		names.Add(TypeDiscovery.FullyQualifiedName(named));
		return true;
	}

	private static bool TryReadHandle(
		INamedTypeSymbol type,
		Compilation compilation,
		out string handleName,
		out bool valueTask,
		out string paramSpec,
		out string error)
	{
		handleName = "";
		valueTask = false;
		paramSpec = "";
		error = "";

		var httpContext = compilation.GetTypeByMetadataName("Microsoft.AspNetCore.Http.HttpContext");
		var requestDelegate = compilation.GetTypeByMetadataName("Microsoft.AspNetCore.Http.RequestDelegate");
		var cancellationToken = compilation.GetTypeByMetadataName("System.Threading.CancellationToken");
		var serviceProvider = compilation.GetTypeByMetadataName("System.IServiceProvider");
		var task = compilation.GetTypeByMetadataName("System.Threading.Tasks.Task");
		var valueTaskType = compilation.GetTypeByMetadataName("System.Threading.Tasks.ValueTask");
		if (httpContext is null || requestDelegate is null || task is null)
		{
			error = "ASP.NET Core HttpContext/RequestDelegate/Task types are not referenced";
			return false;
		}

		IMethodSymbol? handle = null;
		foreach (var member in type.GetMembers())
		{
			if (member is not IMethodSymbol { DeclaredAccessibility: Accessibility.Public, IsStatic: true, MethodKind: MethodKind.Ordinary } method
			    || method.Name is not ("Handle" or "HandleAsync")
			    || !method.TypeParameters.IsDefaultOrEmpty)
			{
				continue;
			}

			if (handle is not null)
			{
				error = "more than one public static Handle/HandleAsync method";
				return false;
			}

			handle = method;
		}

		if (handle is null)
		{
			error = "no public static Handle or HandleAsync method";
			return false;
		}

		if (SymbolEqualityComparer.Default.Equals(handle.ReturnType, valueTaskType))
		{
			valueTask = true;
		}
		else if (!SymbolEqualityComparer.Default.Equals(handle.ReturnType, task) || handle.ReturnType is INamedTypeSymbol { IsGenericType: true })
		{
			error = "Handle/HandleAsync must return Task or ValueTask";
			return false;
		}

		var modes = new List<string>(handle.Parameters.Length);
		var sawContext = false;
		var sawNext = false;
		foreach (var parameter in handle.Parameters)
		{
			if (parameter.RefKind != RefKind.None || parameter.IsParams)
			{
				error = "Handle/HandleAsync parameters cannot be ref/out/params";
				return false;
			}

			var parameterType = parameter.Type;
			if (SymbolEqualityComparer.Default.Equals(parameterType, httpContext))
			{
				if (sawContext)
				{
					error = "Handle/HandleAsync has more than one HttpContext parameter";
					return false;
				}

				sawContext = true;
				modes.Add("ctx");
				continue;
			}

			if (SymbolEqualityComparer.Default.Equals(parameterType, requestDelegate))
			{
				if (sawNext)
				{
					error = "Handle/HandleAsync has more than one RequestDelegate parameter";
					return false;
				}

				sawNext = true;
				modes.Add("next");
				continue;
			}

			if (cancellationToken is not null && SymbolEqualityComparer.Default.Equals(parameterType, cancellationToken))
			{
				modes.Add("ct");
				continue;
			}

			if (serviceProvider is not null && SymbolEqualityComparer.Default.Equals(parameterType, serviceProvider))
			{
				modes.Add("sp");
				continue;
			}

			modes.Add("di:" + parameterType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat));
		}

		if (!sawContext || !sawNext)
		{
			error = "Handle/HandleAsync must take HttpContext and RequestDelegate";
			return false;
		}

		handleName = handle.Name;
		paramSpec = string.Join("\n", modes);
		return true;
	}

	private static void Emit(SourceProductionContext context, ImmutableArray<Hit> hits)
	{
		foreach (var hit in hits)
		{
			if (hit.Error is { Length: > 0 } error)
			{
				context.ReportDiagnostic(Diagnostic.Create(InvalidMiddleware, Location.None, hit.TypeName, error));
			}
		}

		var valid = hits.Where(h => h.Error is not { Length: > 0 }).ToList();
		var names = new HashSet<string>(valid.Select(h => h.TypeName), StringComparer.Ordinal);

		var ready = new List<Hit>();
		foreach (var hit in valid)
		{
			var missing = Split(hit.DependsOn).FirstOrDefault(d => !names.Contains(d));
			if (missing is null)
			{
				ready.Add(hit);
				continue;
			}

			context.ReportDiagnostic(Diagnostic.Create(
				InvalidMiddleware,
				Location.None,
				hit.TypeName,
				$"depends on '{missing}' which is not a [Middleware] type"));
		}

		var ordered = TopologicalSort(ready, out var cycle);
		if (cycle.Count > 0)
		{
			context.ReportDiagnostic(Diagnostic.Create(
				DependencyCycle,
				Location.None,
				string.Join(", ", cycle.OrderBy(n => n, StringComparer.Ordinal))));
		}

		var body = string.Join(
			"\n",
			ordered.Select(ToUse));

		context.AddSource("MiddlewareExtensions.g.cs", $$"""
			// <auto-generated/>
			#nullable enable

			namespace FlyingTarrask.Endpoints;

			public static partial class FlyingTarraskExtensions
			{
				static void UseMiddlewares(global::Microsoft.AspNetCore.Builder.IApplicationBuilder app)
				{
			{{body}}
				}
			}

			""");
	}

	private static List<Hit> TopologicalSort(List<Hit> hits, out List<string> cycle)
	{
		cycle = [];
		var byName = hits.ToDictionary(h => h.TypeName, StringComparer.Ordinal);
		var indegree = hits.ToDictionary(h => h.TypeName, h => 0, StringComparer.Ordinal);
		var dependents = hits.ToDictionary(h => h.TypeName, _ => new List<string>(), StringComparer.Ordinal);

		foreach (var hit in hits)
		{
			foreach (var dep in Split(hit.DependsOn))
			{
				if (!byName.ContainsKey(dep) || string.Equals(dep, hit.TypeName, StringComparison.Ordinal))
				{
					indegree[hit.TypeName]++;
					continue;
				}

				indegree[hit.TypeName]++;
				dependents[dep].Add(hit.TypeName);
			}
		}

		var queue = new SortedSet<string>(
			indegree.Where(p => p.Value == 0).Select(p => p.Key),
			StringComparer.Ordinal);
		var ordered = new List<Hit>(hits.Count);
		while (queue.Count > 0)
		{
			var name = queue.Min;
			queue.Remove(name);
			ordered.Add(byName[name]);
			foreach (var next in dependents[name].OrderBy(n => n, StringComparer.Ordinal))
			{
				indegree[next]--;
				if (indegree[next] == 0)
				{
					queue.Add(next);
				}
			}
		}

		if (ordered.Count != hits.Count)
		{
			cycle = indegree.Where(p => p.Value > 0).Select(p => p.Key).ToList();
			return [];
		}

		return ordered;
	}

	private static IEnumerable<string> Split(string value) =>
		string.IsNullOrEmpty(value)
			? []
			: value.Split(['\n'], StringSplitOptions.RemoveEmptyEntries);

	private static string ToUse(Hit hit)
	{
		var call = $"{hit.TypeName}.{hit.HandleName}({string.Join(", ", ArgList(hit.ParamSpec))})";
		if (hit.ReturnsValueTask)
		{
			call = $"{call}.AsTask()";
		}

		var needsWrapper = hit.ReturnsValueTask || hit.ParamSpec.Split('\n').Any(static p => p is not "ctx" and not "next");
		if (!needsWrapper)
		{
			return $"\t\tapp.Use({hit.TypeName}.{hit.HandleName});";
		}

		return $"\t\tapp.Use(static (global::Microsoft.AspNetCore.Http.HttpContext context, global::Microsoft.AspNetCore.Http.RequestDelegate next) => {call});";
	}

	private static IEnumerable<string> ArgList(string paramSpec)
	{
		foreach (var line in Split(paramSpec))
		{
			if (line == "ctx")
			{
				yield return "context";
			}
			else if (line == "next")
			{
				yield return "next";
			}
			else if (line == "ct")
			{
				yield return "context.RequestAborted";
			}
			else if (line == "sp")
			{
				yield return "context.RequestServices";
			}
			else if (line.StartsWith("di:", StringComparison.Ordinal))
			{
				yield return $"global::Microsoft.Extensions.DependencyInjection.ServiceProviderServiceExtensions.GetRequiredService<{line.Substring(3)}>(context.RequestServices)";
			}
		}
	}

	private readonly struct Hit
	{
		public Hit(string typeName, string handleName, string paramSpec, bool returnsValueTask, string dependsOn, string? error = null)
		{
			TypeName = typeName;
			HandleName = handleName;
			ParamSpec = paramSpec;
			ReturnsValueTask = returnsValueTask;
			DependsOn = dependsOn;
			Error = error;
		}

		public string TypeName { get; }
		public string HandleName { get; }
		public string ParamSpec { get; }
		public bool ReturnsValueTask { get; }
		public string DependsOn { get; }
		public string? Error { get; }
	}
}
