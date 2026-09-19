using System;

namespace FlyingTarrask.Endpoints;

/// <summary>
/// Marks a public type that only has <c>Configure(RouteGroupBuilder)</c>
/// (no <c>Handle</c>). The generator emits <c>MapGroup(prefix)</c> and
/// passes the builder to <c>Configure(RouteGroupBuilder)</c>
/// (<c>Microsoft.AspNetCore.Routing.RouteGroupBuilder</c>). Nest with <see cref="UseGroupAttribute"/>.
/// Empty prefix is valid (conventions / filters without a path segment).
/// Named <c>RouteGroup</c> so it is not confused with IdP user groups.
/// </summary>
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class RouteGroupAttribute : Attribute
{
	public RouteGroupAttribute(string prefix = "")
	{
		Prefix = prefix ?? "";
	}

	public string Prefix { get; }
}

/// <summary>
/// Places an HTTP endpoint (or a nested <see cref="RouteGroupAttribute"/> type)
/// on another route group. Pass the group class, not an instance.
/// </summary>
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class UseGroupAttribute : Attribute
{
	public UseGroupAttribute(Type group)
	{
		Group = group;
	}

	public Type Group { get; }
}
