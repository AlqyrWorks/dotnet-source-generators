using System;

namespace FlyingTarrask.Endpoints;

/// <summary>
/// Marks a public type with a public static <c>Handle</c> or <c>HandleAsync</c>
/// method. The generator emits <c>MapGet</c>/<c>MapPost</c>/… with the
/// <c>Delegate</c> overload (not <c>RequestDelegate</c>), so RDF binding,
/// filters, and OpenAPI metadata on that method apply. Optional
/// <c>Configure(RouteHandlerBuilder)</c> receives that builder
/// (<c>WithName</c>/<c>Produces</c>/<c>AddEndpointFilter</c>/…).
/// Place the type on a <see cref="RouteGroupAttribute"/> with <see cref="UseGroupAttribute"/>.
/// </summary>
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public abstract class HttpMethodAttribute : Attribute
{
	protected HttpMethodAttribute(string path)
	{
		Path = path;
	}

	public string Path { get; }
}

public sealed class GetAttribute : HttpMethodAttribute
{
	public GetAttribute(string path) : base(path)
	{
	}
}

public sealed class PostAttribute : HttpMethodAttribute
{
	public PostAttribute(string path) : base(path)
	{
	}
}

public sealed class PutAttribute : HttpMethodAttribute
{
	public PutAttribute(string path) : base(path)
	{
	}
}

public sealed class PatchAttribute : HttpMethodAttribute
{
	public PatchAttribute(string path) : base(path)
	{
	}
}

public sealed class DeleteAttribute : HttpMethodAttribute
{
	public DeleteAttribute(string path) : base(path)
	{
	}
}

public sealed class HeadAttribute : HttpMethodAttribute
{
	public HeadAttribute(string path) : base(path)
	{
	}
}

public sealed class OptionsAttribute : HttpMethodAttribute
{
	public OptionsAttribute(string path) : base(path)
	{
	}
}
