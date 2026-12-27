using XBullet.EasyMapping;

[Mapper(Coverage = MappingCoverage.Both)]
public static partial class PublishedMappings
{
    [MapProperty(nameof(PersonInput.Name), nameof(PersonOutput.DisplayName))]
    public static partial PersonOutput? Map(PersonInput? source);
}
