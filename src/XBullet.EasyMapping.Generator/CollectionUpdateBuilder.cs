using System.Text;
using Microsoft.CodeAnalysis;

namespace XBullet.EasyMapping.Generator;

internal static class CollectionUpdateBuilder
{
    public static bool CanReuse(ITypeSymbol type) => type is INamedTypeSymbol { IsGenericType: true } named &&
        named.ContainingNamespace.ToDisplayString() == "System.Collections.Generic" &&
        named.Name is "List" or "IList" or "ICollection";

    public static string EmptyValue(ITypeSymbol type)
    {
        ConversionBuilder.TryTargetCollection(type, out var element, out var array);
        return array
            ? $"global::System.Array.Empty<{SymbolNames.Type(element)}>()"
            : $"new global::System.Collections.Generic.List<{SymbolNames.Type(element)}>()";
    }

    public static void Append(StringBuilder body, IPropertySymbol property, string target, string expression,
        MappingValueBuilder values, bool reusable, bool writable, bool allowNullCollections, string member)
    {
        ConversionBuilder.TryTargetCollection(property.Type, out var element, out _);
        var elementType = SymbolNames.Type(element);
        var empty = EmptyValue(property.Type);
        var access = target + "." + SymbolNames.Identifier(property.Name);
        var mapped = values.NewName();
        body.Append("var ").Append(mapped).Append(" = ").Append(expression).AppendLine(";");
        if (allowNullCollections && writable)
        {
            body.Append("if (").Append(mapped).AppendLine(" is null) {")
                .Append(access).AppendLine(" = null!;")
                .AppendLine("} else {");
        }

        if (reusable)
        {
            var current = values.NewName();
            var items = values.NewName();
            var item = values.NewName();
            body.Append("var ").Append(current).Append(" = (global::System.Collections.Generic.ICollection<")
                .Append(elementType).Append(">?)").Append(access).AppendLine(";")
                .Append("if (").Append(current).Append(" is not null && !").Append(current).AppendLine(".IsReadOnly) {");
            // A converter may return the destination itself or a lazy view of it.
            // Buffer before clearing so those sources retain their original contents.
            body.Append("var ").Append(items).Append(" = ").Append(mapped).Append(" is null ? global::System.Array.Empty<")
                .Append(elementType).Append(">() : global::System.Linq.Enumerable.ToArray(").Append(mapped).AppendLine(");")
                .Append(current).AppendLine(".Clear();")
                .Append("foreach (var ").Append(item).Append(" in ").Append(items).AppendLine(") {")
                .Append(current).Append(".Add(").Append(item).AppendLine(");")
                .AppendLine("}")
                .AppendLine("} else {");
        }

        if (writable)
        {
            body.Append(access).Append(" = ").Append(mapped).Append(" ?? ").Append(empty).AppendLine(";");
        }
        else
        {
            body.Append("throw new global::System.InvalidOperationException(\"Collection update target '")
                .Append(member).AppendLine("' must contain a writable collection.\");");
        }

        if (reusable)
        {
            body.AppendLine("}");
        }

        if (allowNullCollections && writable)
        {
            body.AppendLine("}");
        }
    }
}
