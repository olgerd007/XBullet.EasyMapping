namespace XBullet.EasyMapping.Projection.Tests;

[Mapper]
internal static partial class ProjectionMappings
{
    [MapProperty("Customer.Name", nameof(ProjectionOrderDto.CustomerName))]
    internal static partial ProjectionOrderDto Map(ProjectionOrder source);

    internal static partial IQueryable<ProjectionOrderDto> ProjectToDto(this IQueryable<ProjectionOrder> source);

    private static partial ProjectionCustomerDto? MapCustomer(ProjectionCustomer? source);

    [MapProperty("Product.Name", nameof(ProjectionItemDto.ProductName))]
    private static partial ProjectionItemDto MapItem(ProjectionItem source);
}
