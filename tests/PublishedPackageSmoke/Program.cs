var source = new PersonInput(42, "Ada", ["original"]);
var result = PublishedMappings.Map(source);
source.Tags!.Add("mutation");
if (result is null || result.Id != 42 || result.DisplayName != "Ada" ||
    result.Tags is null || !result.Tags.SequenceEqual(new[] { "original" }) ||
    ReferenceEquals(source.Tags, result.Tags))
{
    throw new InvalidOperationException("The published mapper did not preserve mapping and collection-copy behavior.");
}

if (PublishedMappings.Map(null) is not null)
{
    throw new InvalidOperationException("The published mapper did not preserve a null source.");
}

if (typeof(PublishedMappings).Assembly.GetReferencedAssemblies().Any(reference =>
    reference.Name!.StartsWith("Microsoft.CodeAnalysis", StringComparison.Ordinal) ||
    reference.Name == "XBullet.EasyMapping.Generator"))
{
    throw new InvalidOperationException("Compiler tooling leaked into consumer runtime references.");
}

Console.WriteLine("Published NuGet mapper consumer passed.");
