using System;

namespace FlyingTarrask.EntityFrameworkCore;

/// <summary>
/// Marks a public concrete <c>IInterceptor</c> (including
/// <c>ISaveChangesInterceptor</c>). The generator emits
/// <c>AddScoped&lt;T&gt;</c> on <c>AddEntityInterceptors(this IServiceCollection)</c>
/// and <c>AddInterceptors(GetRequiredService&lt;T&gt;())</c> on
/// <c>AddEntityInterceptors(this DbContextOptionsBuilder, IServiceProvider)</c>.
/// Do not put this on abstract bases. Constructor parameters are resolved from DI.
/// </summary>
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class InterceptorAttribute : Attribute
{
}
