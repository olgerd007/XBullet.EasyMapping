using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace XBullet.EasyMapping.Generator;

internal sealed class ProjectionBuilder
{
    private readonly CSharpCompilation _compilation;
    private readonly IMethodSymbol _method;
    private readonly IMethodSymbol[] _methods;
    private readonly HashSet<string> _explicitHelpers;
    private readonly bool _nullSafe;
    private readonly Func<string> _newName;
    private readonly Func<IMethodSymbol, string, string> _inline;
    private readonly Action<DiagnosticDescriptor, string[]> _report;

    public ProjectionBuilder(Compilation compilation, IMethodSymbol method, IMethodSymbol[] methods,
        HashSet<string> explicitHelpers, bool nullSafe, Func<string> newName,
        Func<IMethodSymbol, string, string> inline, Action<DiagnosticDescriptor, string[]> report)
    {
        _compilation = (CSharpCompilation)compilation;
        _method = method;
        _methods = methods;
        _explicitHelpers = explicitHelpers;
        _nullSafe = nullSafe;
        _newName = newName;
        _inline = inline;
        _report = report;
    }

    public static bool TryQueryableElement(ITypeSymbol type, out ITypeSymbol element)
    {
        if (type is INamedTypeSymbol { IsGenericType: true } named &&
            named.OriginalDefinition.ToDisplayString() == "System.Linq.IQueryable<T>")
        {
            element = named.TypeArguments[0];
            return true;
        }

        element = type;
        return false;
    }

    public static string NullCheck(ITypeSymbol type, string expression) => type.IsReferenceType
        ? "((object?)(" + expression + ")) == null"
        : "!(" + expression + ").HasValue";

    public string Build(PropertyMapping mapping, ITypeSymbol target, string member, ITypeSymbol sourceType,
        string sourceName, SourceCoverageValidator coverage)
    {
        if (mapping.UsesWholeSource)
        {
            foreach (var name in mapping.ConsumedSources)
            {
                coverage.RecordMapped(name);
            }

            return Convert(sourceType, target, sourceName, member, mapping.Use);
        }

        if (mapping.Source is { } source)
        {
            coverage.RecordMapped(source.RootName);
            var access = source.ProjectionAccess(sourceName, _nullSafe, out var missingReceiver);
            if (missingReceiver is not null && !SymbolNames.IsNullable(target) && !_nullSafe)
            {
                return Fail(member, "nullable source requires a nullable target or NullSafeMemberMapping");
            }

            var converted = Convert(source.ValueType, target, access, member, mapping.Use);
            return missingReceiver is null ? converted :
                "(" + missingReceiver + " ? " + NullValue(target) + " : (" + SymbolNames.Type(target) + ")(" + converted + "))";
        }

        if (mapping.Constant is { } constant)
        {
            if (constant.Kind is TypedConstantKind.Array or TypedConstantKind.Type)
            {
                return Fail(member, "only scalar constants are supported in projections");
            }

            if (ConstantValueBuilder.TryBuild(constant, target, out var expression, out var error))
            {
                return expression;
            }

            return Fail(member, error);
        }

        return Fail(member, "generated-value helpers cannot be translated; use a scalar constant or a source member");
    }

    private string Convert(ITypeSymbol source, ITypeSymbol target, string expression, string member, string? use = null)
    {
        // A relational collection navigation represents rows, not a nullable entity.
        // Honor non-nullable collection contracts rather than forcing EF to load the
        // collection's entities just to test whether the collection itself is null.
        var nullable = SymbolNames.IsNullable(source) ||
            (_nullSafe && source.IsReferenceType && !ConversionBuilder.TryElement(source, out _));
        if (nullable && !SymbolNames.IsNullable(target) && !_nullSafe)
        {
            return Fail(member, "nullable source requires a nullable target or NullSafeMemberMapping");
        }

        var input = nullable ? "(" + expression + "!)" + (source.IsValueType ? ".Value" : "") : expression;
        var converted = ConvertNonNull(source, target, input, member, use);
        if (nullable)
        {
            return "(" + NullCheck(source, expression) + " ? " + NullValue(target) + " : (" + SymbolNames.Type(target) + ")(" + converted + "))";
        }

        return SymbolNames.IsNullable(target) ? "(" + SymbolNames.Type(target) + ")(" + converted + ")" : converted;
    }

    private string NullValue(ITypeSymbol target)
    {
        if (_nullSafe && ConversionBuilder.TryTargetCollection(target, out var element, out var array))
        {
            return array ? "new " + SymbolNames.Type(element) + "[0]" :
                "new global::System.Collections.Generic.List<" + SymbolNames.Type(element) + ">()";
        }

        return "default(" + SymbolNames.Type(target) + ")" +
            (target.IsReferenceType && !SymbolNames.IsNullable(target) ? "!" : "");
    }

    private string ConvertNonNull(ITypeSymbol source, ITypeSymbol target, string expression, string member, string? use)
    {
        var candidates = _methods.Where(candidate => !candidate.ReturnsVoid && candidate.Parameters.Length == 1 &&
            candidate.TypeParameters.Length == 0 && !candidate.IsAsync && candidate.RefKind == RefKind.None &&
            (!_method.IsStatic || candidate.IsStatic) &&
            candidate.Parameters[0].RefKind == RefKind.None &&
            (use is null ? !_explicitHelpers.Contains(candidate.Name) : candidate.Name == use) &&
            SymbolEqualityComparer.Default.Equals(SymbolNames.NonNullable(source), SymbolNames.NonNullable(Element(candidate.Parameters[0].Type))) &&
            SymbolEqualityComparer.Default.Equals(SymbolNames.NonNullable(target), SymbolNames.NonNullable(Element(candidate.ReturnType)))).ToArray();
        var exact = candidates.Where(candidate =>
            SymbolEqualityComparer.IncludeNullability.Equals(source, Element(candidate.Parameters[0].Type)) &&
            SymbolEqualityComparer.IncludeNullability.Equals(target, Element(candidate.ReturnType))).ToArray();
        if (exact.Length > 0)
        {
            candidates = exact;
        }

        // Object declarations carry the configuration when a query wrapper exists for the same pair.
        var objects = candidates.Where(candidate => !TryQueryableElement(candidate.ReturnType, out _)).ToArray();
        if (use is null && objects.Length > 0)
        {
            candidates = objects;
        }

        if (candidates.Length > 0 || use is not null)
        {
            if (candidates.Length != 1)
            {
                return Fail(member, "select one unambiguous generated mapping for this type pair with MapProperty.Use");
            }

            var candidate = candidates[0];
            if (!candidate.IsPartialDefinition || candidate.PartialImplementationPart is not null)
            {
                return Fail(member, "handwritten helper '" + candidate.Name + "' cannot be translated; declare a generated nested mapping instead");
            }

            return _inline(candidate, expression);
        }

        source = SymbolNames.NonNullable(source);
        target = SymbolNames.NonNullable(target);
        if (TryQueryableElement(source, out _) || TryQueryableElement(target, out _))
        {
            return Fail(member, "IQueryable members require a separate query projection method");
        }

        if (ConversionBuilder.TryElement(source, out var sourceElement) &&
            ConversionBuilder.TryTargetCollection(target, out var targetElement, out var array))
        {
            var item = _newName();
            var value = Convert(sourceElement, targetElement, item, member + "[]");
            return "global::System.Linq.Enumerable." + (array ? "ToArray" : "ToList") +
                "(global::System.Linq.Enumerable.Select(" + expression + ", " + item + " => " + value + "))";
        }

        if (SymbolEqualityComparer.Default.Equals(source, target) &&
            (source.IsValueType || source.SpecialType == SpecialType.System_String))
        {
            return expression;
        }

        var conversion = _compilation.ClassifyConversion(source, target);
        if (conversion.IsImplicit && conversion.IsNumeric)
        {
            return "(" + SymbolNames.Type(target) + ")(" + expression + ")";
        }

        return Fail(member, "declare a generated nested mapping; reference assignment and arbitrary conversions are unsupported in projections");
    }

    private static ITypeSymbol Element(ITypeSymbol type) => TryQueryableElement(type, out var element) ? element : type;

    private string Fail(string member, string reason)
    {
        _report(MappingDiagnostics.Projection, ["Cannot project '" + member + "' in mapping '" + _method.Name + "': " + reason]);
        return "default!";
    }
}
