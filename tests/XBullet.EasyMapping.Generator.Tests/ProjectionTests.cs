using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Xunit;

namespace XBullet.EasyMapping.Generator.Tests;

public sealed class ProjectionTests
{
    [Fact]
    public void Queries_reuse_object_configuration_and_inline_nullable_children_and_collections()
    {
        GeneratorTestCompilation.VerifyRuntime("""
            using System;
            using System.Collections.Generic;
            using System.Linq;
            using System.Linq.Expressions;
            using XBullet.EasyMapping;
            public record Child(int Id, string Name);
            public record ChildDto(long Id, string Label);
            public record Input(int Id, Child? Customer, List<Child?> Items, int? Count);
            public record Output(long Id, string? CustomerName, ChildDto? Customer, List<ChildDto?> Items, long? Count);
            [Mapper] public static partial class M {
                [MapProperty("Customer.Name", "CustomerName")]
                public static partial Output Map(Input source);
                [MapProperty("Name", "Label")]
                private static partial ChildDto? MapChild(Child? source);
                public static partial IQueryable<Output> Project(this IQueryable<Input> source);
            }
            public static class Scenario {
                public static bool Verify() {
                    var child = new Child(7, "Ada");
                    var inputs = new[] { new Input(2, child, new() { child }, 9), new Input(1, null, new(), null) };
                    var source = inputs.AsQueryable();
                    var query = source.OrderBy(x => x.Id).Project();
                    var select = (MethodCallExpression)query.Expression;
                    if (select.Method.DeclaringType != typeof(Queryable)) return false;
                    var expression = (LambdaExpression)((UnaryExpression)select.Arguments[1]).Operand;
                    if (expression.ToString().Contains("MapChild")) return false;
                    var result = query.ToList();
                    return result[0].CustomerName == null && result[0].Customer == null && result[0].Count == null &&
                        result[1].CustomerName == "Ada" && result[1].Customer!.Label == "Ada" &&
                        result[1].Items.Single()!.Id == 7 && result[1].Count == 9 &&
                        !ReferenceEquals(result[1].Customer, result[1].Items[0]);
                }
            }
            """);
    }

    [Fact]
    public void Query_only_declarations_inline_other_query_declarations()
    {
        GeneratorTestCompilation.VerifyRuntime("""
            using System.Linq;
            using XBullet.EasyMapping;
            public record Child(int Id);
            public record ChildDto(long Id);
            public record Input(Child Child, Child[] Children);
            public record Output(ChildDto Child, ChildDto[] Children);
            [Mapper] public static partial class M {
                public static partial IQueryable<Output> Project(this IQueryable<Input> source);
                private static partial IQueryable<ChildDto> Children(IQueryable<Child> source);
            }
            public static class Scenario {
                public static bool Verify() {
                    var child = new Child(3);
                    var result = new[] { new Input(child, new[] { child }) }.AsQueryable().Project().Single();
                    return result.Child.Id == 3 && result.Children.Single().Id == 3;
                }
            }
            """);
    }

    [Fact]
    public void Instance_queries_support_constants_required_members_and_nested_target_constructors()
    {
        GeneratorTestCompilation.VerifyRuntime("""
            using System.Linq;
            using XBullet.EasyMapping;
            public record Input(int Id, string Name);
            public record Details(string Name, int Version);
            public class Output {
                public required long Id { get; init; }
                public required Details Details { get; init; }
            }
            [Mapper(Coverage = MappingCoverage.Both)] public partial class M {
                [MapProperty("Name", "Details.Name")]
                [MapConstant("Details.Version", 2)]
                public partial IQueryable<Output> Project(IQueryable<Input> source);
            }
            public static class Scenario {
                public static bool Verify() {
                    var result = new M().Project(new[] { new Input(4, "Ada") }.AsQueryable()).Single();
                    return result.Id == 4 && result.Details == new Details("Ada", 2);
                }
            }
            """);
    }

    [Fact]
    public void Null_safe_queries_handle_missing_paths_nullable_values_and_collections()
    {
        GeneratorTestCompilation.VerifyRuntime("""
            using System.Collections.Generic;
            using System.Linq;
            using XBullet.EasyMapping;
            public record Child(int Id);
            public record Input(Child? Child, int? Count, List<int?>? Values);
            public record Output(long Id, long Count, List<long> Values);
            [Mapper(NullSafeMemberMapping = true)] public static partial class M {
                [MapProperty("Child.Id", "Id")]
                public static partial IQueryable<Output> Project(this IQueryable<Input> source);
            }
            public static class Scenario {
                public static bool Verify() {
                    var missing = new[] { new Input(null, null, null) }.AsQueryable().Project().Single();
                    var present = new[] { new Input(new Child(7), 2, new() { null, 3 }) }.AsQueryable().Project().Single();
                    return missing.Id == 0 && missing.Count == 0 && missing.Values.Count == 0 &&
                        present.Id == 7 && present.Count == 2 && present.Values.SequenceEqual(new long[] { 0, 3 });
                }
            }
            """);
    }

    [Fact]
    public void Explicit_query_configuration_overrides_object_configuration()
    {
        GeneratorTestCompilation.VerifyRuntime("""
            using System.Linq;
            using XBullet.EasyMapping;
            public record Input(int First, int Second);
            public record Output(int Value);
            [Mapper] public static partial class M {
                [MapProperty("First", "Value")] public static partial Output Map(Input source);
                [MapProperty("Second", "Value")] public static partial IQueryable<Output> Project(IQueryable<Input> source);
            }
            public static class Scenario {
                public static bool Verify() => M.Project(new[] { new Input(1, 2) }.AsQueryable()).Single().Value == 2;
            }
            """);
    }

    [Fact]
    public void Queries_are_deferred_and_null_query_arguments_fail_immediately()
    {
        GeneratorTestCompilation.VerifyRuntime("""
            using System;
            using System.Linq;
            using XBullet.EasyMapping;
            public record Input(int Id);
            public record Output(int Id);
            [Mapper] public static partial class M { public static partial IQueryable<Output> Project(this IQueryable<Input> source); }
            public static class Scenario {
                public static bool Verify() {
                    var inputs = new System.Collections.Generic.List<Input>();
                    var query = inputs.AsQueryable().Project();
                    inputs.Add(new Input(7));
                    try { M.Project(null!); return false; }
                    catch (ArgumentNullException error) { return error.ParamName == "source" && query.Single().Id == 7; }
                }
            }
            """);
    }

    [Theory]
    [InlineData("[MapProperty(\"Id\", \"Id\", Use = nameof(Convert))]", "private static int Convert(int value) => value + 1;")]
    [InlineData("", "private static int Convert(int value) => value + 1;")]
    [InlineData("[MapGeneratedValue(\"Id\", Use = nameof(Next))]", "private static int Next() => 1;")]
    [InlineData("[MapProperty(\"Id\", Use = nameof(Convert), Sources = new[] { \"Id\" })]", "private static int Convert(Input source) => source.Id;")]
    public void Handwritten_and_generated_value_helpers_are_projection_errors(string attribute, string helper)
    {
        var (driver, _) = GeneratorTestCompilation.Generate($$"""
            using System.Linq;
            using XBullet.EasyMapping;
            public record Input(int Id);
            public record Output(int Id);
            [Mapper] public static partial class M {
                {{attribute}} public static partial IQueryable<Output> Project(IQueryable<Input> source);
                {{helper}}
            }
            """);

        Assert.Contains(driver.GetRunResult().Diagnostics, diagnostic => diagnostic.Id == "EMAP012");
        Assert.Empty(Assert.Single(driver.GetRunResult().Results).GeneratedSources);
    }

    [Theory]
    [InlineData("IQueryable<Output> Project(IQueryable<Input>? source)")]
    [InlineData("IQueryable<Output>? Project(IQueryable<Input> source)")]
    [InlineData("IQueryable<Output> Project(IQueryable<Input?> source)")]
    [InlineData("IQueryable<Output?> Project(IQueryable<Input> source)")]
    [InlineData("IQueryable<Output> Project<T>(IQueryable<Input> source)")]
    [InlineData("Output Project(IQueryable<Input> source)")]
    [InlineData("IQueryable<Output> Project(Input source)")]
    [InlineData("void Project(IQueryable<Input> source, Output target)")]
    [InlineData("IQueryable<int> Project(IQueryable<Input> source)")]
    public void Invalid_query_signatures_fail_with_a_generator_diagnostic(string signature)
    {
        var (driver, _) = GeneratorTestCompilation.Generate($$"""
            using System.Linq;
            using XBullet.EasyMapping;
            public record Input(int Id);
            public record Output(int Id);
            [Mapper] public static partial class M { public static partial {{signature}}; }
            """);

        Assert.Contains(driver.GetRunResult().Diagnostics, diagnostic => diagnostic.Id == "EMAP002");
        Assert.Empty(Assert.Single(driver.GetRunResult().Results).GeneratedSources);
    }

    [Fact]
    public void Recursive_query_mappings_fail_before_emission()
    {
        var (driver, _) = GeneratorTestCompilation.Generate("""
            using System.Linq;
            using XBullet.EasyMapping;
            public record Input(Input? Child);
            public record Output(Output? Child);
            [Mapper] public static partial class M { public static partial IQueryable<Output> Project(IQueryable<Input> source); }
            """);

        Assert.Contains(driver.GetRunResult().Diagnostics, diagnostic => diagnostic.Id == "EMAP008");
        Assert.Empty(Assert.Single(driver.GetRunResult().Results).GeneratedSources);
    }

    [Fact]
    public void Strict_coverage_is_enforced_for_query_elements()
    {
        var (driver, _) = GeneratorTestCompilation.Generate("""
            using System.Linq;
            using XBullet.EasyMapping;
            public record Input(int Id, string Secret);
            public record Output(int Id);
            [Mapper(Coverage = MappingCoverage.Both)] public static partial class M {
                public static partial IQueryable<Output> Project(IQueryable<Input> source);
            }
            """);

        var error = Assert.Single(driver.GetRunResult().Diagnostics);
        Assert.Equal("EMAP010", error.Id);
        Assert.Contains("Secret", error.GetMessage());
    }

    [Fact]
    public void Query_approvals_describe_element_models_instead_of_query_internals()
    {
        var (driver, compilation) = GeneratorTestCompilation.Generate("""
            using System.Linq;
            using XBullet.EasyMapping;
            public record Input(int Id);
            public record Output(int Id);
            [Mapper(RequireModelApproval = true)] public static partial class M {
                public static partial IQueryable<Output> Project(IQueryable<Input> source);
            }
            """);

        Assert.Equal("EMAP011", Assert.Single(driver.GetRunResult().Diagnostics).Id);
        var approval = Assert.Single(Assert.Single(driver.GetRunResult().Results).GeneratedSources.Where(source =>
            source.HintName.EndsWith(".ModelApproval.g.cs", StringComparison.Ordinal))).SourceText.ToString();
        Assert.Contains("model global::Input", approval);
        Assert.Contains("model global::Output", approval);
        Assert.DoesNotContain("model global::System.Linq.IQueryable", approval);
        Assert.Empty(compilation.GetDiagnostics().Where(diagnostic => diagnostic.Severity >= DiagnosticSeverity.Warning));
    }

    [Theory]
    [InlineData("public record Input(int? Id); public record Output(int Id);", "", "EMAP012")]
    [InlineData("public record Input(int Id); public record Output(int Id);", "[MapConstant(\"Id\", \"wrong type\")]", "EMAP012")]
    [InlineData("public record Input(int[] Values); public record Output(int[] Values);", "[MapConstant(\"Values\", new[] { 1, 2 })]", "EMAP012")]
    [InlineData("public record Input(System.Type Value); public record Output(System.Type Value);", "[MapConstant(\"Value\", typeof(int))]", "EMAP012")]
    [InlineData("public record Child(int Id); public record Input(Child Value); public record Output(Child Value);", "", "EMAP012")]
    [InlineData("public record Input(IQueryable<int> Values); public record Output(IQueryable<int> Values);", "", "EMAP012")]
    [InlineData("public record Input(int Id); public record Output(int Id);", "[MapProperty(\"Id\", \"Id\", Use = \"Missing\")]", "EMAP012")]
    [InlineData("public record Input(int Id); public record Output(int Id, int Unmapped = 3);", "", "EMAP004")]
    [InlineData("public record Input(int Id); public record Output(int Id);", "[MapIgnoreTarget(\"Missing\")]", "EMAP006")]
    [InlineData("public record Input(int Id); public record Output(int Id);", "[MapIgnoreSource(\"Id\")]", "EMAP006")]
    [InlineData("public class Input { public int Id {get;set;} public int Secret; } public record Output(int Id);", "", "EMAP009")]
    [InlineData("public class Input { public int Id {get;set;} public int this[int i] => i; } public record Output(int Id);", "", "EMAP009")]
    [InlineData("public record Input(int Id, int ID); public record Output(int Id);", "", "EMAP006")]
    [InlineData("public record Input(int Id); public record Output(int Id, int ID);", "", "EMAP006")]
    public void Invalid_projection_members_fail_with_located_diagnostics(string models, string attributes, string diagnosticId)
    {
        var (driver, _) = GeneratorTestCompilation.Generate($$"""
            using System.Linq;
            using XBullet.EasyMapping;
            {{models}}
            [Mapper(Coverage = MappingCoverage.Both, AllowReferenceAssignment = true)] public static partial class M {
                {{attributes}} public static partial IQueryable<Output> Project(IQueryable<Input> source);
            }
            """);

        Assert.Contains(driver.GetRunResult().Diagnostics, diagnostic =>
            diagnostic.Id == diagnosticId && diagnostic.Location.GetLineSpan().Path == "TestInput.cs");
        Assert.Empty(Assert.Single(driver.GetRunResult().Results).GeneratedSources);
    }

    [Fact]
    public void Ambiguous_object_configuration_requires_explicit_query_configuration()
    {
        var (driver, _) = GeneratorTestCompilation.Generate("""
            using System.Linq;
            using XBullet.EasyMapping;
            public record Input(int Id);
            public record Output(int Id);
            [Mapper] public static partial class M {
                public static partial Output First(Input source);
                public static partial Output Second(Input source);
                public static partial IQueryable<Output> Project(IQueryable<Input> source);
            }
            """);

        Assert.Equal("EMAP012", Assert.Single(driver.GetRunResult().Diagnostics).Id);
    }

    [Fact]
    public void Explicit_nested_query_selection_reuses_its_object_configuration()
    {
        GeneratorTestCompilation.VerifyRuntime("""
            using System.Linq;
            using XBullet.EasyMapping;
            public record Child(int Id);
            public record ChildDto(int Value);
            public record Input(Child Child);
            public record Output(ChildDto Child);
            [Mapper] public static partial class M {
                [MapProperty("Child", "Child", Use = nameof(ProjectChild))]
                public static partial IQueryable<Output> Project(IQueryable<Input> source);
                [MapProperty("Id", "Value")] private static partial ChildDto MapChild(Child source);
                private static partial IQueryable<ChildDto> ProjectChild(IQueryable<Child> source);
            }
            public static class Scenario {
                public static bool Verify() => M.Project(new[] { new Input(new Child(7)) }.AsQueryable()).Single().Child.Value == 7;
            }
            """);
    }

    [Fact]
    public void Nullability_selects_the_exact_generated_nested_mapping()
    {
        GeneratorTestCompilation.VerifyRuntime("""
            using System.Linq;
            using XBullet.EasyMapping;
            public record Child(int Id);
            public record ChildDto(int Id);
            public record Input(Child? Child);
            public record Output(ChildDto? Child);
            [Mapper] public static partial class M {
                public static partial IQueryable<Output> Project(IQueryable<Input> source);
                [MapConstant("Id", 3)] private static partial ChildDto Required(Child source);
                [MapConstant("Id", 7)] private static partial ChildDto? Optional(Child? source);
            }
            public static class Scenario {
                public static bool Verify() => M.Project(new[] { new Input(new Child(1)) }.AsQueryable()).Single().Child!.Id == 7;
            }
            """);
    }

    [Fact]
    public void Nullable_struct_paths_null_constants_and_nullable_collections_are_expression_compatible()
    {
        GeneratorTestCompilation.VerifyRuntime("""
            using System.Collections.Generic;
            using System.Linq;
            using XBullet.EasyMapping;
            public readonly record struct Location(int Code);
            public record Child(Location? Location);
            public record Input(Child? Child, List<string>? Tags);
            public record Output(long? Code, List<string>? Tags, string? Note);
            [Mapper] public static partial class M {
                [MapProperty("Child.Location.Code", "Code")]
                [MapConstant("Note", null)]
                public static partial IQueryable<Output> Project(IQueryable<Input> source);
            }
            public static class Scenario {
                public static bool Verify() {
                    var source = new[] { new Input(null, null), new Input(new Child(null), new()), new Input(new Child(new Location(7)), new() { "tag" }) };
                    var result = M.Project(source.AsQueryable()).ToList();
                    return result[0].Code == null && result[0].Tags == null && result[0].Note == null &&
                        result[1].Code == null && result[2].Code == 7 && result[2].Tags!.Single() == "tag";
                }
            }
            """);
    }

    [Fact]
    public void Navigation_null_checks_do_not_invoke_overloaded_equality_operators()
    {
        GeneratorTestCompilation.VerifyRuntime("""
            using System.Linq;
            using XBullet.EasyMapping;
            public class Child {
                public string Name { get; set; } = "Ada";
                public static bool operator ==(Child? left, Child? right) => true;
                public static bool operator !=(Child? left, Child? right) => false;
                public override bool Equals(object? other) => ReferenceEquals(this, other);
                public override int GetHashCode() => 0;
            }
            public record Input(Child? Child);
            public record Output(string? Name);
            [Mapper] public static partial class M {
                [MapProperty("Child.Name", "Name")]
                public static partial IQueryable<Output> Project(IQueryable<Input> source);
            }
            public static class Scenario {
                public static bool Verify() {
                    var results = M.Project(new[] { new Input(null), new Input(new Child()) }.AsQueryable()).ToList();
                    return results[0].Name == null && results[1].Name == "Ada";
                }
            }
            """);
    }

    [Fact]
    public void Nested_model_changes_invalidate_projection_plans()
    {
        const string source = """
            using System.Linq;
            using XBullet.EasyMapping;
            public record Child(int Id);
            public record ChildDto(long Id);
            public record Input(Child Child);
            public record Output(ChildDto Child);
            [Mapper] public static partial class M {
                public static partial IQueryable<Output> Project(IQueryable<Input> source);
                private static partial IQueryable<ChildDto> ProjectChild(IQueryable<Child> source);
            }
            """;
        var (driver, output) = GeneratorTestCompilation.Generate(source);
        Assert.Empty(driver.GetRunResult().Diagnostics);
        var input = output.RemoveSyntaxTrees(driver.GetRunResult().GeneratedTrees);
        var tree = Assert.Single(input.SyntaxTrees);
        var changed = CSharpSyntaxTree.ParseText(source.Replace("Child(int Id)", "Child(string Id)", StringComparison.Ordinal),
            new CSharpParseOptions(LanguageVersion.CSharp12), path: "TestInput.cs");

        driver = driver.RunGenerators(input.ReplaceSyntaxTree(tree, changed));

        Assert.Contains(driver.GetRunResult().Diagnostics, diagnostic => diagnostic.Id == "EMAP012");
        Assert.Empty(Assert.Single(driver.GetRunResult().Results).GeneratedSources);
    }
}
