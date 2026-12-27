using XBullet.EasyMapping;

[Mapper(ReuseTargetCollections = true, AllowNullCollections = true)]
public static partial class NullableCollectionUpdateSmokeMappings
{
    public static partial void Update(CollectionUpdateSmokeInput source, CollectionUpdateSmokeOutput target);
}
