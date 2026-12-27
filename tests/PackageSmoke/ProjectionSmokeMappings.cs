using XBullet.EasyMapping;

[Mapper(Coverage = MappingCoverage.Both)]
public static partial class ProjectionSmokeMappings
{
    [MapProperty(nameof(PersonInput.Name), nameof(PersonDto.DisplayName))]
    [MapIgnoreSource(nameof(PersonInput.InternalNote))]
    public static partial IQueryable<PersonDto> ProjectToDto(this IQueryable<PersonInput> source);
}
