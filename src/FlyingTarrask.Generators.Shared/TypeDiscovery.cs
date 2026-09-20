using System;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace FlyingTarrask.Generators.Shared;

public static class TypeDiscovery
{
	public static bool IsTypeDeclaration(SyntaxNode node) => node is TypeDeclarationSyntax;

	public static string FullyQualifiedName(INamedTypeSymbol type) =>
		type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);

	public static bool IsEffectivelyPublic(INamedTypeSymbol type)
	{
		for (var current = type; current is not null; current = current.ContainingType)
		{
			if (current.DeclaredAccessibility != Accessibility.Public || !current.TypeParameters.IsDefaultOrEmpty)
			{
				return false;
			}
		}

		return true;
	}

	public static string? ValidatePublicConcreteNonGenericClass(INamedTypeSymbol type)
	{
		if (type.IsFileLocal || type.TypeKind != TypeKind.Class || (type.IsAbstract && !type.IsStatic))
		{
			return "not a public class";
		}

		if (!type.TypeParameters.IsDefaultOrEmpty || !IsEffectivelyPublic(type))
		{
			return "not a public non-generic type";
		}

		return null;
	}

	public static bool IsAttribute(AttributeData attr, string metadataName) =>
		attr.AttributeClass?.ToDisplayString() == metadataName;

	public static bool HasAttribute(INamedTypeSymbol type, string metadataName)
	{
		foreach (var attr in type.GetAttributes())
		{
			if (IsAttribute(attr, metadataName))
			{
				return true;
			}
		}

		return false;
	}

	public static bool HasPublicParameterlessConstructor(INamedTypeSymbol type)
	{
		foreach (var ctor in type.InstanceConstructors)
		{
			if (ctor.DeclaredAccessibility == Accessibility.Public && ctor.Parameters.Length == 0)
			{
				return true;
			}
		}

		return false;
	}

	public static bool ImplementsUnboundGenericInterface(INamedTypeSymbol type, string containingNamespace, string metadataName)
	{
		foreach (var iface in type.AllInterfaces)
		{
			var def = iface.OriginalDefinition;
			if (string.Equals(def.MetadataName, metadataName, StringComparison.Ordinal)
			    && string.Equals(def.ContainingNamespace.ToDisplayString(), containingNamespace, StringComparison.Ordinal))
			{
				return true;
			}
		}

		return false;
	}

	public static bool ImplementsInterface(INamedTypeSymbol type, string containingNamespace, string metadataName)
	{
		foreach (var iface in type.AllInterfaces)
		{
			if (string.Equals(iface.MetadataName, metadataName, StringComparison.Ordinal)
			    && iface.TypeParameters.IsDefaultOrEmpty
			    && string.Equals(iface.ContainingNamespace.ToDisplayString(), containingNamespace, StringComparison.Ordinal))
			{
				return true;
			}
		}

		return false;
	}

	public static bool HasPublicConstructor(INamedTypeSymbol type)
	{
		foreach (var ctor in type.InstanceConstructors)
		{
			if (ctor.DeclaredAccessibility == Accessibility.Public)
			{
				return true;
			}
		}

		return false;
	}
}
