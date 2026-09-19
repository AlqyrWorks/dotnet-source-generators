using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Threading;
using FlyingTarrask.Generators.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace FlyingTarrask.Endpoints.Generator;

[Generator(LanguageNames.CSharp)]
public sealed class EndpointGenerator : IIncrementalGenerator
{
	private const string RouteGroupAttributeName = "FlyingTarrask.Endpoints.RouteGroupAttribute";
	private const string UseGroupAttributeName = "FlyingTarrask.Endpoints.UseGroupAttribute";
	private const string HttpMethodAttributeName = "FlyingTarrask.Endpoints.HttpMethodAttribute";

	private static readonly (string Attribute, string MapMethod, string? HttpMethod)[] Verbs =
	[
		("FlyingTarrask.Endpoints.GetAttribute", "MapGet", null),
		("FlyingTarrask.Endpoints.PostAttribute", "MapPost", null),
		("FlyingTarrask.Endpoints.PutAttribute", "MapPut", null),
		("FlyingTarrask.Endpoints.PatchAttribute", "MapPatch", null),
		("FlyingTarrask.Endpoints.DeleteAttribute", "MapDelete", null),
		("FlyingTarrask.Endpoints.HeadAttribute", "MapMethods", "HEAD"),
		("FlyingTarrask.Endpoints.OptionsAttribute", "MapMethods", "OPTIONS"),
	];

	private static readonly DiagnosticDescriptor InvalidEndpoint = new(
		"FTE001",
		"Invalid HTTP endpoint type",
		"'{0}' cannot be mapped: {1}",
		"FlyingTarrask.Endpoints",
		DiagnosticSeverity.Error,
		isEnabledByDefault: true);

	private static readonly DiagnosticDescriptor InvalidGroup = new(
		"FTE002",
		"Invalid route group type",
		"'{0}' cannot be mapped as a route group: {1}",
		"FlyingTarrask.Endpoints",
		DiagnosticSeverity.Error,
		isEnabledByDefault: true);

	private static readonly DiagnosticDescriptor GroupCycle = new(
		"FTE003",
		"Route group cycle",
		"Route group cycle involving: {0}",
		"FlyingTarrask.Endpoints",
		DiagnosticSeverity.Error,
		isEnabledByDefault: true);

	public void Initialize(IncrementalGeneratorInitializationContext context)
	{
		var groups = context.SyntaxProvider.ForAttributeWithMetadataName(
				RouteGroupAttributeName,
				static (node, _) => TypeDiscovery.IsTypeDeclaration(node),
				static (ctx, ct) => GetGroupHit(ctx, ct))
			.Where(static hit => hit is not null)
			.Select(static (hit, _) => hit!.Value)
			.Collect();

		context.RegisterSourceOutput(groups.Combine(CollectHits(context)), static (spc, pair) => Emit(spc, pair.Left, pair.Right));
	}

	private static IncrementalValueProvider<ImmutableArray<Hit>> CollectHits(IncrementalGeneratorInitializationContext context)
	{
		var batches = new IncrementalValueProvider<ImmutableArray<Hit>>[Verbs.Length];
		for (var i = 0; i < Verbs.Length; i++)
		{
			var (attribute, mapMethod, httpMethod) = Verbs[i];
			batches[i] = context.SyntaxProvider.ForAttributeWithMetadataName(
					attribute,
					static (node, _) => TypeDiscovery.IsTypeDeclaration(node),
					(ctx, ct) => GetHit(ctx, ct, mapMethod, httpMethod))
				.Where(static hit => hit is not null)
				.Select(static (hit, _) => hit!.Value)
				.Collect();
		}

		var merged = batches[0];
		for (var i = 1; i < batches.Length; i++)
		{
			merged = merged.Combine(batches[i]).Select(static (pair, _) => pair.Left.AddRange(pair.Right));
		}

		return merged;
	}

	private static Hit? GetHit(
		GeneratorAttributeSyntaxContext context,
		CancellationToken cancellationToken,
		string mapMethod,
		string? httpMethod)
	{
		cancellationToken.ThrowIfCancellationRequested();
		if (context.TargetSymbol is not INamedTypeSymbol type)
		{
			return null;
		}

		var name = TypeDiscovery.FullyQualifiedName(type);
		if (TypeDiscovery.HasAttribute(type, RouteGroupAttributeName))
		{
			return new Hit(name, mapMethod, "", httpMethod, hasConfigure: false, "", "annotated as [RouteGroup]; groups cannot be HTTP endpoints");
		}

		var typeError = TypeDiscovery.ValidatePublicConcreteNonGenericClass(type);
		if (typeError is not null)
		{
			return new Hit(name, mapMethod, "", httpMethod, hasConfigure: false, "", typeError);
		}

		if (!TryReadHandle(type, out var handleName, out var handleError))
		{
			return new Hit(name, mapMethod, "", httpMethod, hasConfigure: false, "", handleError);
		}

		var path = ReadPath(context);
		if (path is null)
		{
			return new Hit(name, mapMethod, "", httpMethod, hasConfigure: false, "", "attribute path is missing or empty");
		}

		if (!TryReadUseGroup(type, out var groupType, out var useGroupError))
		{
			return new Hit(name, mapMethod, path, httpMethod, hasConfigure: false, "", useGroupError);
		}

		return new Hit(name, mapMethod, path, httpMethod, HasConfigure(type, context.SemanticModel.Compilation, "Microsoft.AspNetCore.Builder.RouteHandlerBuilder"), groupType, handleName: handleName);
	}

	private static GroupHit? GetGroupHit(GeneratorAttributeSyntaxContext context, CancellationToken cancellationToken)
	{
		cancellationToken.ThrowIfCancellationRequested();
		if (context.TargetSymbol is not INamedTypeSymbol type)
		{
			return null;
		}

		var name = TypeDiscovery.FullyQualifiedName(type);
		if (HasHttpMethodAttribute(type))
		{
			return new GroupHit(name, "", "", false, "annotated as an HTTP endpoint; groups cannot declare [Get]/[Post]/…");
		}

		var typeError = TypeDiscovery.ValidatePublicConcreteNonGenericClass(type);
		if (typeError is not null)
		{
			return new GroupHit(name, "", "", false, typeError);
		}

		if (!HasConfigure(type, context.SemanticModel.Compilation, "Microsoft.AspNetCore.Routing.RouteGroupBuilder"))
		{
			return new GroupHit(name, "", "", false, "no public static Configure(RouteGroupBuilder) method");
		}

		if (!TryReadUseGroup(type, out var parentType, out var useGroupError))
		{
			return new GroupHit(name, "", "", false, useGroupError);
		}

		if (string.Equals(parentType, name, StringComparison.Ordinal))
		{
			return new GroupHit(name, "", parentType, false, "[UseGroup] cannot target the same type");
		}

		return new GroupHit(name, ReadPrefix(context), parentType, true);
	}

	private static string ReadPrefix(GeneratorAttributeSyntaxContext context)
	{
		if (context.Attributes.IsDefaultOrEmpty)
		{
			return "";
		}

		var args = context.Attributes[0].ConstructorArguments;
		if (args.Length == 0 || args[0].Value is not string prefix)
		{
			return "";
		}

		return prefix;
	}

	private static string? ReadPath(GeneratorAttributeSyntaxContext context)
	{
		if (context.Attributes.IsDefaultOrEmpty)
		{
			return null;
		}

		var args = context.Attributes[0].ConstructorArguments;
		if (args.Length == 0 || args[0].Value is not string path || string.IsNullOrWhiteSpace(path))
		{
			return null;
		}

		return path;
	}

	private static bool TryReadUseGroup(INamedTypeSymbol type, out string groupType, out string error)
	{
		groupType = "";
		error = "";
		AttributeData? found = null;
		foreach (var attr in type.GetAttributes())
		{
			if (!TypeDiscovery.IsAttribute(attr, UseGroupAttributeName))
			{
				continue;
			}

			if (found is not null)
			{
				error = "more than one [UseGroup]";
				return false;
			}

			found = attr;
		}

		if (found is null)
		{
			return true;
		}

		if (found.ConstructorArguments.Length == 0 || found.ConstructorArguments[0].Value is not INamedTypeSymbol named || named.TypeKind == TypeKind.Error)
		{
			error = "[UseGroup] type could not be resolved";
			return false;
		}

		groupType = TypeDiscovery.FullyQualifiedName(named);
		return true;
	}

	private static bool HasHttpMethodAttribute(INamedTypeSymbol type)
	{
		foreach (var attr in type.GetAttributes())
		{
			for (var current = attr.AttributeClass; current is not null; current = current.BaseType)
			{
				if (current.ToDisplayString() == HttpMethodAttributeName)
				{
					return true;
				}
			}
		}

		return false;
	}

	private static bool TryReadHandle(INamedTypeSymbol type, out string handleName, out string error)
	{
		handleName = "";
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

		handleName = handle.Name;
		error = "";
		return true;
	}

	private static bool HasConfigure(INamedTypeSymbol type, Compilation compilation, string builderMetadataName)
	{
		var builder = compilation.GetTypeByMetadataName(builderMetadataName);
		if (builder is null)
		{
			return false;
		}

		foreach (var member in type.GetMembers("Configure"))
		{
			if (member is IMethodSymbol { DeclaredAccessibility: Accessibility.Public, IsStatic: true, Parameters.Length: 1 } method
			    && method.ReturnsVoid
			    && SymbolEqualityComparer.Default.Equals(method.Parameters[0].Type, builder))
			{
				return true;
			}
		}

		return false;
	}

	private static void Emit(SourceProductionContext context, ImmutableArray<GroupHit> groups, ImmutableArray<Hit> hits)
	{
		foreach (var group in groups)
		{
			if (group.Error is { Length: > 0 } error)
			{
				context.ReportDiagnostic(Diagnostic.Create(InvalidGroup, Location.None, group.TypeName, error));
			}
		}

		foreach (var hit in hits)
		{
			if (hit.Error is { Length: > 0 } error)
			{
				context.ReportDiagnostic(Diagnostic.Create(InvalidEndpoint, Location.None, hit.TypeName, error));
			}
		}

		var validGroups = groups.Where(g => g.Error is not { Length: > 0 }).ToList();
		var byName = new Dictionary<string, GroupHit>(StringComparer.Ordinal);
		foreach (var group in validGroups)
		{
			byName[group.TypeName] = group;
		}

		var ready = new List<GroupHit>();
		foreach (var group in validGroups)
		{
			if (group.ParentType is { Length: > 0 } parent && !byName.ContainsKey(parent))
			{
				context.ReportDiagnostic(Diagnostic.Create(
					InvalidGroup,
					Location.None,
					group.TypeName,
					$"[UseGroup] target '{parent}' is not a [RouteGroup] type"));
				continue;
			}

			ready.Add(group);
		}

		var ordered = TopologicalSort(ready, out var cycle);
		if (cycle.Count > 0)
		{
			context.ReportDiagnostic(Diagnostic.Create(
				GroupCycle,
				Location.None,
				string.Join(", ", cycle.OrderBy(n => n, StringComparer.Ordinal))));
		}

		var mappedGroups = new HashSet<string>(ordered.Select(g => g.TypeName), StringComparer.Ordinal);
		var validHits = new List<Hit>();
		foreach (var hit in hits.Where(h => h.Error is not { Length: > 0 }))
		{
			if (hit.GroupType is not { Length: > 0 } groupType)
			{
				validHits.Add(hit);
				continue;
			}

			if (!mappedGroups.Contains(groupType))
			{
				context.ReportDiagnostic(Diagnostic.Create(
					InvalidEndpoint,
					Location.None,
					hit.TypeName,
					$"[UseGroup] target '{groupType}' is not a [RouteGroup] type"));
				continue;
			}

			validHits.Add(hit);
		}

		var used = new HashSet<string>(StringComparer.Ordinal);
		foreach (var hit in validHits)
		{
			for (var current = hit.GroupType; current is { Length: > 0 };)
			{
				if (!used.Add(current) || !byName.TryGetValue(current, out var group))
				{
					break;
				}

				current = group.ParentType;
			}
		}

		var groupVars = new Dictionary<string, string>(StringComparer.Ordinal);
		var lines = new List<string>();
		var index = 0;
		foreach (var group in ordered)
		{
			if (!used.Contains(group.TypeName))
			{
				continue;
			}

			var varName = "__rg" + index++;
			groupVars[group.TypeName] = varName;
			var parent = group.ParentType is { Length: > 0 } p ? groupVars[p] : "app";
			var prefix = SymbolDisplay.FormatLiteral(group.Prefix, quote: true);
			lines.Add($"\t\tvar {varName} = {parent}.MapGroup({prefix});");
			if (group.HasConfigure)
			{
				lines.Add($"\t\t{group.TypeName}.Configure({varName});");
			}
		}

		foreach (var hit in validHits
			         .OrderBy(h => h.TypeName, StringComparer.Ordinal)
			         .ThenBy(h => h.Path, StringComparer.Ordinal))
		{
			var target = hit.GroupType is { Length: > 0 } gt ? groupVars[gt] : "app";
			lines.Add(ToMapping(hit, target));
		}

		var body = string.Join("\n", lines);
		context.AddSource("EndpointExtensions.g.cs", $$"""
			// <auto-generated/>
			#nullable enable

			namespace FlyingTarrask.Endpoints;

			public static partial class FlyingTarraskExtensions
			{
				public static global::Microsoft.AspNetCore.Builder.WebApplication MapEndpoints(this global::Microsoft.AspNetCore.Builder.WebApplication app)
				{
					UseMiddlewares(app);
					MapRoutes(app);
					return app;
				}

				static void MapRoutes(global::Microsoft.AspNetCore.Routing.IEndpointRouteBuilder app)
				{
			{{body}}
				}
			}

			""");
	}

	private static List<GroupHit> TopologicalSort(List<GroupHit> groups, out List<string> cycle)
	{
		cycle = [];
		var byName = groups.ToDictionary(g => g.TypeName, StringComparer.Ordinal);
		var indegree = groups.ToDictionary(g => g.TypeName, _ => 0, StringComparer.Ordinal);
		var dependents = groups.ToDictionary(g => g.TypeName, _ => new List<string>(), StringComparer.Ordinal);

		foreach (var group in groups)
		{
			if (group.ParentType is not { Length: > 0 } parent || !byName.ContainsKey(parent))
			{
				continue;
			}

			indegree[group.TypeName]++;
			dependents[parent].Add(group.TypeName);
		}

		var queue = new SortedSet<string>(
			indegree.Where(p => p.Value == 0).Select(p => p.Key),
			StringComparer.Ordinal);
		var ordered = new List<GroupHit>(groups.Count);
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

		if (ordered.Count != groups.Count)
		{
			cycle = indegree.Where(p => p.Value > 0).Select(p => p.Key).ToList();
			return [];
		}

		return ordered;
	}

	private static string ToMapping(Hit hit, string target)
	{
		var path = SymbolDisplay.FormatLiteral(hit.Path, quote: true);
		var map = hit.MapMethod == "MapMethods"
			? $"{target}.MapMethods({path}, new[] {{ {SymbolDisplay.FormatLiteral(hit.HttpMethod ?? "", quote: true)} }}, {hit.TypeName}.{hit.HandleName})"
			: $"{target}.{hit.MapMethod}({path}, {hit.TypeName}.{hit.HandleName})";

		if (!hit.HasConfigure)
		{
			return $"\t\t{map};";
		}

		return $"\t\t{hit.TypeName}.Configure({map});";
	}

	private readonly struct Hit
	{
		public Hit(string typeName, string mapMethod, string path, string? httpMethod, bool hasConfigure, string groupType, string? error = null, string handleName = "")
		{
			TypeName = typeName;
			MapMethod = mapMethod;
			Path = path;
			HttpMethod = httpMethod;
			HasConfigure = hasConfigure;
			GroupType = groupType;
			HandleName = handleName;
			Error = error;
		}

		public string TypeName { get; }
		public string MapMethod { get; }
		public string Path { get; }
		public string? HttpMethod { get; }
		public bool HasConfigure { get; }
		public string GroupType { get; }
		public string HandleName { get; }
		public string? Error { get; }
	}

	private readonly struct GroupHit
	{
		public GroupHit(string typeName, string prefix, string parentType, bool hasConfigure, string? error = null)
		{
			TypeName = typeName;
			Prefix = prefix;
			ParentType = parentType;
			HasConfigure = hasConfigure;
			Error = error;
		}

		public string TypeName { get; }
		public string Prefix { get; }
		public string ParentType { get; }
		public bool HasConfigure { get; }
		public string? Error { get; }
	}
}
