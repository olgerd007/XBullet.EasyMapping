namespace XBullet.EasyMapping.Projection.Tests;

[Mapper(NullSafeMemberMapping = true)]
internal static partial class OptionalNavigationProjectionMappings
{
    internal static partial IQueryable<ProjectionGraphOrderDto> ProjectOptionalGraph(this IQueryable<ProjectionOrder> source);

    [MapProperty("OptionalProduct.Name", nameof(ProjectionGraphItemDto.ProductName))]
    [MapProperty("OptionalProduct.Labels", nameof(ProjectionGraphItemDto.Labels))]
    private static partial ProjectionGraphItemDto MapItem(ProjectionItem source);

    private static partial ProjectionLabelDto MapLabel(ProjectionLabel source);
}
