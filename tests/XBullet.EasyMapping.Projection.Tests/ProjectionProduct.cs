namespace XBullet.EasyMapping.Projection.Tests;

internal sealed class ProjectionProduct
{
    public int Id
    {
        get; set;
    }

    public string Name { get; set; } = "";

    public string InternalNote { get; set; } = "unused product payload";

    public List<ProjectionLabel> Labels { get; set; } = [];
}
