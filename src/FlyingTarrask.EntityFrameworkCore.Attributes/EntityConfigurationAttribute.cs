using System;

namespace FlyingTarrask.EntityFrameworkCore;

/// <summary>
/// Marks a public concrete <c>IEntityTypeConfiguration&lt;T&gt;</c> with a
/// public parameterless constructor. The generator emits
/// <c>builder.ApplyConfiguration(new T())</c> on
/// <c>ApplyEntityConfigurations(this ModelBuilder)</c>.
/// Do not put this on open generic bases such as <c>BaseConfiguration&lt;T&gt;</c>.
/// </summary>
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class EntityConfigurationAttribute : Attribute
{
}
