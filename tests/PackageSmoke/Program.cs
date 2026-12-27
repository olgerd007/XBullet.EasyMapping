var source = new PersonInput(42, "Ada", ["original"], "internal only");
var result = SmokeMappings.Map(source);
var wholeSourceResult = SmokeMappings.MapWithWholeSource(source);
source.Tags!.Add("mutation");
if (result.Id != 42 || result.DisplayName != "Ada" || result.Tags?.Count != 1 || NullableSmokeMappings.Map(null) is not null)
{
    throw new InvalidOperationException("The packed mapper did not preserve mapping and collection-copy behavior.");
}

if (wholeSourceResult.Id != 42 || wholeSourceResult.DisplayName != "42:Ada" || wholeSourceResult.Tags?.Count != 1)
{
    throw new InvalidOperationException("The packed mapper did not apply the whole-source helper with strict source coverage.");
}

var missingOptions = OptionSmokeMappings.Map(new OptionSmokeInput(null, null, null));
var child = new OptionSmokeChild(7);
var values = new List<int> { 3 };
var presentOptions = OptionSmokeMappings.Map(new OptionSmokeInput(child, 5, values));
if (missingOptions.Child is not null || missingOptions.Count != 0 || missingOptions.NestedValue != 0 ||
    missingOptions.Values.Count != 0 || !ReferenceEquals(child, presentOptions.Child) ||
    presentOptions.Count != 5 || presentOptions.NestedValue != 7 || presentOptions.Values.Count != 1 ||
    ReferenceEquals(values, presentOptions.Values))
{
    throw new InvalidOperationException("The packed mapper did not apply reference assignment and null-safe member options.");
}

var collectionUpdate = new CollectionUpdateSmokeOutput();
var originalCollection = collectionUpdate.Values;
CollectionUpdateSmokeMappings.Update(new CollectionUpdateSmokeInput([1, 2]), collectionUpdate);
if (!ReferenceEquals(originalCollection, collectionUpdate.Values) || !collectionUpdate.Values!.SequenceEqual(new long[] { 1, 2 }))
{
    throw new InvalidOperationException("The packed mapper did not reuse the target collection.");
}

CollectionUpdateSmokeMappings.Update(new CollectionUpdateSmokeInput(null), collectionUpdate);
if (!ReferenceEquals(originalCollection, collectionUpdate.Values) || collectionUpdate.Values!.Count != 0)
{
    throw new InvalidOperationException("The packed mapper did not clear the target collection for a null source.");
}

NullableCollectionUpdateSmokeMappings.Update(new CollectionUpdateSmokeInput(null), collectionUpdate);
if (collectionUpdate.Values is not null)
{
    throw new InvalidOperationException("The packed mapper did not allow null collection updates.");
}

var projectionSource = new List<PersonInput> { new(7, "Grace", ["query"], "unused") };
var projection = projectionSource.AsQueryable().ProjectToDto();
projectionSource.Add(new PersonInput(8, "Ada", null, "unused"));
var projected = projection.OrderBy(person => person.Id).ToList();
if (projected.Count != 2 || projected[0].DisplayName != "Grace" || projected[0].Tags?.Single() != "query" ||
    ReferenceEquals(projected[0].Tags, projectionSource[0].Tags) || projected[1].Tags is not null)
{
    throw new InvalidOperationException("The packed mapper did not preserve deferred query projection and nullable collections.");
}

if (typeof(SmokeMappings).Assembly.GetReferencedAssemblies().Any(reference =>
    reference.Name!.StartsWith("Microsoft.CodeAnalysis", StringComparison.Ordinal) ||
    reference.Name == "XBullet.EasyMapping.Generator"))
{
    throw new InvalidOperationException("Compiler tooling leaked into consumer runtime references.");
}

Console.WriteLine("Packed mapper consumer passed.");
