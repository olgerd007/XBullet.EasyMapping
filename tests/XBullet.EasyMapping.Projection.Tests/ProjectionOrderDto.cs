namespace XBullet.EasyMapping.Projection.Tests;

internal sealed record ProjectionOrderDto(
    int Id,
    string? CustomerName,
    ProjectionCustomerDto? Customer,
    List<ProjectionItemDto> Items);
