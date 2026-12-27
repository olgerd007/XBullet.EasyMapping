using XBullet.EasyMapping;

[Mapper(ReuseTargetCollections = true)]
public static partial class CollectionUpdateSmokeMappings
{
    public static partial void Update(CollectionUpdateSmokeInput source, CollectionUpdateSmokeOutput target);
}
