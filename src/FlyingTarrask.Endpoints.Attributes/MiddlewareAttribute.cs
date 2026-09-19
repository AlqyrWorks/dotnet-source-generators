using System;

namespace FlyingTarrask.Endpoints;

/// <summary>
/// Marks a public type with a public static <c>Handle</c> / <c>HandleAsync</c>
/// (<c>HttpContext</c>, <c>RequestDelegate</c>, optional DI / <c>CancellationToken</c>).
/// Constructor types are other <see cref="MiddlewareAttribute"/> middleware that must
/// run first (0–N). Pipeline order is a topological sort of those edges.
/// </summary>
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class MiddlewareAttribute : Attribute
{
	public MiddlewareAttribute(params Type[] dependsOn)
	{
		DependsOn = dependsOn ?? [];
	}

	public Type[] DependsOn { get; }
}
