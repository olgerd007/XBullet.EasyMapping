namespace XBullet.EasyMapping.Projection.Tests;

internal sealed class ProjectionItem
{
    public int Id
    {
        get; set;
    }

    public int OrderId
    {
        get; set;
    }

    public ProjectionOrder Order { get; set; } = null!;

    public int ProductId
    {
        get; set;
    }

    public ProjectionProduct Product { get; set; } = null!;

    public int? OptionalProductId
    {
        get; set;
    }

    public ProjectionProduct? OptionalProduct
    {
        get; set;
    }

    public int Quantity
    {
        get; set;
    }

    public string InternalNote { get; set; } = "unused item payload";
}
