namespace XBullet.EasyMapping.Projection.Tests;

[Mapper]
internal static partial class ProjectionGraphMappings
{
    internal static partial IQueryable<ProjectionGraphOrderDto> ProjectToGraph(this IQueryable<ProjectionOrder> source);

    [MapProperty("Product.Name", nameof(ProjectionGraphItemDto.ProductName))]
    [MapProperty("Product.Labels", nameof(ProjectionGraphItemDto.Labels))]
    private static partial ProjectionGraphItemDto MapItem(ProjectionItem source);

    private static partial ProjectionLabelDto MapLabel(ProjectionLabel source);
}
