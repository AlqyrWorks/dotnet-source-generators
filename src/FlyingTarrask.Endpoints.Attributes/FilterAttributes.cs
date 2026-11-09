using System;

namespace FlyingTarrask.Endpoints;

/// <summary>
/// Marks a public type that only has <c>Configure(IEndpointConventionBuilder)</c>.
/// Attach it to an HTTP endpoint or a <see cref="RouteGroupAttribute"/> type with <see cref="UseFilterAttribute"/>.
/// </summary>
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class EndpointFilterAttribute : Attribute
{
}

/// <summary>
/// Marks a public type that only has <c>Configure(IEndpointConventionBuilder)</c>.
/// The generator applies it to every endpoint it maps, on a root <c>MapGroup("")</c>.
/// It cannot be attached with <see cref="UseFilterAttribute"/>.
/// </summary>
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class GlobalEndpointFilterAttribute : Attribute
{
}

/// <summary>
/// Attaches an <see cref="EndpointFilterAttribute"/> type to an HTTP endpoint or a route group.
/// Repeat the attribute to attach more than one. Declaration order is the registration order.
/// </summary>
[AttributeUsage(AttributeTargets.Class, Inherited = false, AllowMultiple = true)]
public sealed class UseFilterAttribute : Attribute
{
	public UseFilterAttribute(Type filter)
	{
		Filter = filter;
	}

	public Type Filter { get; }
}
