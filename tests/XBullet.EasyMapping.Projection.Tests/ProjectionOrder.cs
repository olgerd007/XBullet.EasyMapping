namespace XBullet.EasyMapping.Projection.Tests;

internal sealed class ProjectionOrder
{
    public int Id
    {
        get; set;
    }

    public int? CustomerId
    {
        get; set;
    }

    public ProjectionCustomer? Customer
    {
        get; set;
    }

    public List<ProjectionItem> Items { get; set; } = [];

    public string InternalNote { get; set; } = "unused order payload";
}
