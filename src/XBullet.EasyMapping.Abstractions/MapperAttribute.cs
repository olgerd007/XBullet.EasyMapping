using System.Diagnostics;

namespace XBullet.EasyMapping;

/// <summary>Generates implementations of partial mapping methods in this class.</summary>
[Conditional("MAPPER_PRESERVE_ATTRIBUTES")]
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class MapperAttribute : Attribute
{
    /// <summary>Controls whether unused source properties require an explicit ignore.</summary>
    public MappingCoverage Coverage { get; set; } = MappingCoverage.Target;

    /// <summary>Allows identical reference member types to share instances when no converter is declared. Collection members follow their own mapping policy.</summary>
    public bool AllowReferenceAssignment
    {
        get; set;
    }

    /// <summary>Guards generated member access against null, using default member values and empty collections for missing sources. Root-source handling is unchanged.</summary>
    public bool NullSafeMemberMapping
    {
        get; set;
    }

    /// <summary>Clears and refills mutable target collections during updates. Null collections become empty unless AllowNullCollections is enabled; creation mappings are unchanged.</summary>
    public bool ReuseTargetCollections
    {
        get; set;
    }

    /// <summary>Allows null collection assignments during updates with ReuseTargetCollections enabled. Getter-only collections are cleared instead.</summary>
    public bool AllowNullCollections
    {
        get; set;
    }

    /// <summary>Requires an approved model-shape snapshot supplied through AdditionalFiles.</summary>
    public bool RequireModelApproval
    {
        get; set;
    }
}
