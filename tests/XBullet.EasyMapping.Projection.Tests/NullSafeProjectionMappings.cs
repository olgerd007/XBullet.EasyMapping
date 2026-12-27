namespace XBullet.EasyMapping.Projection.Tests;

[Mapper(NullSafeMemberMapping = true)]
internal static partial class NullSafeProjectionMappings
{
    [MapProperty("Customer.Name", nameof(ProjectionOrderDto.CustomerName))]
    internal static partial IQueryable<ProjectionOrderDto> ProjectNullSafe(this IQueryable<ProjectionOrder> source);

    private static partial ProjectionCustomerDto? MapCustomer(ProjectionCustomer? source);

    [MapProperty("Product.Name", nameof(ProjectionItemDto.ProductName))]
    private static partial ProjectionItemDto MapItem(ProjectionItem source);
}
