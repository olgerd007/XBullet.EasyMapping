using Xunit;

namespace XBullet.EasyMapping.Generator.Tests;

public sealed class CollectionUpdateTests
{
    [Theory]
    [InlineData("List<long>", "get; set;")]
    [InlineData("IList<long>", "get; set;")]
    [InlineData("ICollection<long>", "get; set;")]
    [InlineData("List<long>", "get;")]
    [InlineData("IList<long>", "get; private set;")]
    [InlineData("ICollection<long>", "get; init;")]
    public void Opted_in_updates_reuse_mutable_collections_and_clear_them_for_null_sources(string type, string accessors)
    {
        GeneratorTestCompilation.VerifyRuntime($$"""
            using System.Collections.Generic;
            using System.Linq;
            using XBullet.EasyMapping;
            public record Input(List<int>? Values);
            public sealed class Output { public {{type}} Values { {{accessors}} } = new List<long> { 99 }; }
            [Mapper(ReuseTargetCollections = true)] public static partial class M {
                public static partial void Update(Input source, Output target);
            }
            public static class Scenario {
                public static bool Verify() {
                    var target = new Output();
                    var original = target.Values;
                    var source = new Input(new List<int> { 1, 2 });
                    M.Update(source, target);
                    if (!ReferenceEquals(original, target.Values) || !target.Values.SequenceEqual(new long[] { 1, 2 })) return false;
                    source.Values!.Clear();
                    if (target.Values.Count != 2) return false;
                    M.Update(new Input(null), target);
                    return ReferenceEquals(original, target.Values) && target.Values.Count == 0;
                }
            }
            """);
    }

    [Theory]
    [InlineData("List<long>", "new List<long> { 7 }")]
    [InlineData("IList<long>", "new long[] { 7 }")]
    [InlineData("ICollection<long>", "new System.Collections.ObjectModel.ReadOnlyCollection<long>(new List<long> { 7 })")]
    [InlineData("IEnumerable<long>", "new List<long> { 7 }")]
    [InlineData("IReadOnlyList<long>", "new List<long> { 7 }")]
    [InlineData("IReadOnlyCollection<long>", "new List<long> { 7 }")]
    [InlineData("long[]", "new long[] { 7 }")]
    public void Null_or_read_only_targets_receive_replacement_collections(string type, string initial)
    {
        GeneratorTestCompilation.VerifyRuntime($$"""
            using System.Collections.Generic;
            using System.Linq;
            using XBullet.EasyMapping;
            public record Input(int[]? Values);
            public sealed class Output { public {{type}}? Values { get; set; } }
            [Mapper(ReuseTargetCollections = true)] public static partial class M {
                public static partial void Update(Input source, Output target);
            }
            public static class Scenario {
                public static bool Verify() {
                    var target = new Output();
                    M.Update(new Input(new[] { 1, 2 }), target);
                    if (!target.Values!.SequenceEqual(new long[] { 1, 2 })) return false;
                    target.Values = {{initial}};
                    M.Update(new Input(null), target);
                    if (target.Values is null || target.Values.Any()) return false;
                    target.Values = null;
                    M.Update(new Input(null), target);
                    return target.Values is not null && !target.Values.Any();
                }
            }
            """);
    }

    [Theory]
    [InlineData("List<int>", false)]
    [InlineData("List<int>", true)]
    [InlineData("ICollection<int>", false)]
    [InlineData("ICollection<int>", true)]
    [InlineData("IEnumerable<int>", false)]
    [InlineData("IEnumerable<int>", true)]
    [InlineData("int[]", false)]
    [InlineData("int[]", true)]
    public void AllowNullCollections_controls_null_assignment_to_writable_properties(string type, bool nullableTarget)
    {
        var annotation = nullableTarget ? "?" : "";
        GeneratorTestCompilation.VerifyRuntime($$"""
            using System.Collections.Generic;
            using System.Linq;
            using XBullet.EasyMapping;
            public record Input(List<int>? Values);
            public sealed class Output { public {{type}}{{annotation}} Values { get; set; } = null!; }
            [Mapper(ReuseTargetCollections = true, AllowNullCollections = true, NullSafeMemberMapping = true)] public static partial class M {
                public static partial void Update(Input source, Output target);
            }
            public static class Scenario {
                public static bool Verify() {
                    var target = new Output();
                    M.Update(new Input(new List<int> { 1 }), target);
                    if (target.Values is null || target.Values.Single() != 1) return false;
                    M.Update(new Input(null), target);
                    return target.Values is null;
                }
            }
            """);
    }

    [Fact]
    public void Null_runtime_collections_are_guarded_even_without_nullable_annotations()
    {
        GeneratorTestCompilation.VerifyRuntime("""
            using System.Collections.Generic;
            using XBullet.EasyMapping;
            public record Input(List<int> Values);
            public sealed class Output { public List<long> Values { get; set; } = new() { 7 }; }
            [Mapper(ReuseTargetCollections = true)] public static partial class M {
                public static partial void Update(Input source, Output target);
            }
            public static class Scenario {
                public static bool Verify() {
                    var target = new Output();
                    var original = target.Values;
                    M.Update(new Input(null!), target);
                    return ReferenceEquals(original, target.Values) && original.Count == 0;
                }
            }
            """);
    }

    [Fact]
    public void Getter_only_collections_cannot_be_assigned_null_and_invalid_instances_fail_clearly()
    {
        GeneratorTestCompilation.VerifyRuntime("""
            using System;
            using System.Collections.Generic;
            using XBullet.EasyMapping;
            public record Input(List<int>? Values);
            public sealed class Output {
                public Output(ICollection<int>? values) { Values = values; }
                public ICollection<int>? Values { get; }
            }
            [Mapper(ReuseTargetCollections = true, AllowNullCollections = true)] public static partial class M {
                public static partial void Update(Input source, Output target);
            }
            public static class Scenario {
                public static bool Verify() {
                    var list = new List<int> { 7 };
                    var target = new Output(list);
                    M.Update(new Input(null), target);
                    if (!ReferenceEquals(list, target.Values) || list.Count != 0) return false;
                    foreach (var invalid in new ICollection<int>?[] { null, new int[] { 7 } }) {
                        try { M.Update(new Input(new List<int> { 1 }), new Output(invalid)); return false; }
                        catch (InvalidOperationException exception) {
                            if (!exception.Message.Contains("Values")) return false;
                        }
                    }
                    return true;
                }
            }
            """);
    }

    [Fact]
    public void Scalar_null_default_and_ignored_members_keep_their_update_behavior()
    {
        GeneratorTestCompilation.VerifyRuntime("""
            using System;
            using System.Collections.Generic;
            using XBullet.EasyMapping;
            public record Input(int Count, bool Enabled, string? Name, List<int>? Values);
            public sealed class Output {
                public int Id { get; set; } = 42;
                public int Count { get; set; } = 7;
                public bool Enabled { get; set; } = true;
                public string? Name { get; set; } = "old";
                public List<int> Values { get; set; } = new() { 7 };
            }
            [Mapper(ReuseTargetCollections = true, Coverage = MappingCoverage.Both)] public static partial class M {
                [MapIgnoreTarget(nameof(Output.Id))]
                public static partial void Update(Input source, Output target);
            }
            public static class Scenario {
                public static bool Verify() {
                    var target = new Output();
                    var input = new Input(0, false, null, null);
                    M.Update(input, target);
                    if (target.Id != 42 || target.Count != 0 || target.Enabled || target.Name != null || target.Values.Count != 0) return false;
                    try { M.Update(null!, target); return false; } catch (ArgumentNullException) { }
                    try { M.Update(input, null!); return false; } catch (ArgumentNullException) { }
                    return true;
                }
            }
            """);
    }

    [Fact]
    public void Creation_and_default_update_semantics_are_unchanged()
    {
        GeneratorTestCompilation.VerifyRuntime("""
            using System.Collections.Generic;
            using XBullet.EasyMapping;
            public record Input(List<int>? Values);
            public sealed class Output { public List<int>? Values { get; set; } = new() { 7 }; }
            [Mapper(ReuseTargetCollections = true)] public static partial class M {
                public static partial Output Map(Input source);
            }
            [Mapper(AllowNullCollections = false)] public static partial class DefaultMapper {
                public static partial void Update(Input source, Output target);
            }
            public static class Scenario {
                public static bool Verify() {
                    var input = new Input(new List<int> { 1 });
                    var target = new Output();
                    var original = target.Values;
                    DefaultMapper.Update(input, target);
                    if (ReferenceEquals(original, target.Values) || ReferenceEquals(input.Values, target.Values)) return false;
                    DefaultMapper.Update(new Input(null), target);
                    return target.Values == null && M.Map(new Input(null)).Values == null &&
                        !ReferenceEquals(input.Values, M.Map(input).Values);
                }
            }
            """);
    }

    [Fact]
    public void Aliased_sources_and_whole_collection_converters_are_buffered_before_clearing()
    {
        GeneratorTestCompilation.VerifyRuntime("""
            using System.Collections.Generic;
            using System.Linq;
            using XBullet.EasyMapping;
            public record Input(List<int> Values);
            public sealed class Output { public List<int> Values { get; set; } = new(); }
            [Mapper(ReuseTargetCollections = true)] public static partial class M {
                [MapProperty(nameof(Input.Values), nameof(Output.Values), Use = nameof(Convert))]
                public static partial void Update(Input source, Output target);
                private static List<int> Convert(List<int> source) => source;
            }
            public static class Scenario {
                public static bool Verify() {
                    var list = new List<int> { 1, 2 };
                    var target = new Output { Values = list };
                    M.Update(new Input(list), target);
                    return ReferenceEquals(list, target.Values) && list.SequenceEqual(new[] { 1, 2 });
                }
            }
            """);
    }

    [Fact]
    public void Instance_element_converters_and_nested_paths_work_with_single_getter_evaluation()
    {
        GeneratorTestCompilation.VerifyRuntime("""
            using System.Collections.Generic;
            using System.Linq;
            using XBullet.EasyMapping;
            public sealed class Input {
                public int Reads { get; private set; }
                public List<string?>? Values { get { Reads++; return new() { "a", null }; } }
            }
            public sealed class Child {
                private List<string> _values = new() { "old" };
                public int Reads { get; private set; }
                public List<string> Values { get { Reads++; return _values; } set { _values = value; } }
            }
            public sealed class Output { public Child Child { get; set; } = new(); }
            [Mapper(ReuseTargetCollections = true, Coverage = MappingCoverage.Both)] public partial class M {
                [MapProperty(nameof(Input.Values), "Child.Values")]
                [MapIgnoreSource(nameof(Input.Reads))]
                [MapIgnoreTarget("Child.Reads")]
                public partial void Update(Input source, Output target);
                private string Convert(string? value) => value ?? "missing";
            }
            public static class Scenario {
                public static bool Verify() {
                    var input = new Input();
                    var target = new Output();
                    new M().Update(input, target);
                    return input.Reads == 1 && target.Child.Reads == 1 &&
                        target.Child.Values.SequenceEqual(new[] { "a", "missing" });
                }
            }
            """);
    }

    [Theory]
    [InlineData("int[]")]
    [InlineData("System.Collections.Generic.IReadOnlyList<int>")]
    [InlineData("System.Collections.Generic.IEnumerable<int>")]
    public void Getter_only_read_only_contracts_still_require_an_explicit_ignore(string type)
    {
        var (driver, _) = GeneratorTestCompilation.Generate($$"""
            using XBullet.EasyMapping;
            public record Input(int[] Values);
            public sealed class Output { public {{type}} Values { get; } = new int[0]; }
            [Mapper(ReuseTargetCollections = true)] public static partial class M {
                public static partial void Update(Input source, Output target);
            }
            """);

        Assert.Contains(driver.GetRunResult().Diagnostics, diagnostic => diagnostic.Id == "EMAP009");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Missing_nested_targets_follow_the_update_null_collection_policy(bool allowNull)
    {
        GeneratorTestCompilation.VerifyRuntime($$"""
            using System.Collections.Generic;
            using XBullet.EasyMapping;
            public record Input(List<int>? Values);
            public sealed class Child { public List<long>? Values { get; set; } }
            public sealed class Output { public Child? Child { get; set; } }
            [Mapper(ReuseTargetCollections = true, AllowNullCollections = {{allowNull.ToString().ToLowerInvariant()}})]
            public static partial class M {
                [MapProperty(nameof(Input.Values), "Child.Values")]
                public static partial void Update(Input source, Output target);
            }
            public static class Scenario {
                public static bool Verify() {
                    var target = new Output();
                    M.Update(new Input(null), target);
                    if (target.Child is null) return false;
                    return {{(allowNull ? "target.Child.Values is null" : "target.Child.Values is not null && target.Child.Values.Count == 0")}};
                }
            }
            """);
    }

    [Fact]
    public void Null_aware_converters_constants_and_null_safe_options_are_respected()
    {
        GeneratorTestCompilation.VerifyRuntime("""
            using System.Collections.Generic;
            using XBullet.EasyMapping;
            public record Input(List<int>? Values);
            public sealed class Output { public List<long> Values { get; set; } = new() { 7 }; }
            [Mapper(ReuseTargetCollections = true, NullSafeMemberMapping = true)] public static partial class M {
                [MapProperty(nameof(Input.Values), nameof(Output.Values), Use = nameof(Convert))]
                public static partial void Update(Input source, Output target);
                [MapConstant(nameof(Output.Values), null)]
                public static partial void Clear(Input source, Output target);
                private static List<long> Convert(List<int>? source) => new() { source?.Count ?? 42 };
            }
            public static class Scenario {
                public static bool Verify() {
                    var target = new Output();
                    var original = target.Values;
                    M.Update(new Input(null), target);
                    if (!ReferenceEquals(original, target.Values) || target.Values.Count != 1 || target.Values[0] != 42) return false;
                    M.Clear(new Input(null), target);
                    return ReferenceEquals(original, target.Values) && target.Values.Count == 0;
                }
            }
            """);
    }

    [Fact]
    public void Mapped_elements_are_created_and_read_only_instances_are_replaced_without_mutating_sources()
    {
        GeneratorTestCompilation.VerifyRuntime("""
            using System.Collections.Generic;
            using XBullet.EasyMapping;
            public record ChildInput(int Id);
            public record ChildOutput(int Id);
            public record Input(List<ChildInput> Values);
            public sealed class Output { public ICollection<ChildOutput> Values { get; set; } = new List<ChildOutput>(); }
            [Mapper(ReuseTargetCollections = true)] public static partial class M {
                public static partial void Update(Input source, Output target);
                private static partial ChildOutput MapChild(ChildInput source);
            }
            public static class Scenario {
                public static bool Verify() {
                    var original = new ChildOutput[] { new(99) };
                    var source = new Input(new List<ChildInput> { new(1), new(2) });
                    var target = new Output { Values = original };
                    M.Update(source, target);
                    if (ReferenceEquals(original, target.Values) || original[0].Id != 99) return false;
                    var list = (List<ChildOutput>)target.Values;
                    M.Update(source, target);
                    return ReferenceEquals(list, target.Values) && list.Count == 2 &&
                        list[0].Id == 1 && list[1].Id == 2 && source.Values.Count == 2;
                }
            }
            """);
    }
}
