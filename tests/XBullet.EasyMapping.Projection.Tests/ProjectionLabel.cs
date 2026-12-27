namespace XBullet.EasyMapping.Projection.Tests;

internal sealed class ProjectionLabel
{
    public int Id
    {
        get; set;
    }

    public int ProductId
    {
        get; set;
    }

    public ProjectionProduct Product { get; set; } = null!;

    public string Name { get; set; } = "";

    public string InternalNote { get; set; } = "unused label payload";
}
