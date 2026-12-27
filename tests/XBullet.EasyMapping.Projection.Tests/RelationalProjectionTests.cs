using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace XBullet.EasyMapping.Projection.Tests;

public sealed class RelationalProjectionTests
{
    [Fact]
    public async Task Navigation_projection_selects_needed_columns_without_materializing_entities_or_extra_queries()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var observer = new ProjectionQueryObserver();
        var options = new DbContextOptionsBuilder<ProjectionDbContext>().UseSqlite(connection)
            .AddInterceptors(observer).Options;
        await using var context = new ProjectionDbContext(options);
        await SeedAsync(context, CancellationToken.None);
        observer.Reset();

        var query = context.Orders.AsNoTracking().OrderBy(order => order.Id).ProjectToDto();
        var sql = query.ToQueryString();
        Assert.DoesNotContain("InternalNote", sql, StringComparison.Ordinal);
        Assert.Contains("JOIN", sql, StringComparison.Ordinal);
        Assert.Equal(0, observer.QueryCount);

        var results = await query.ToListAsync();

        Assert.Equal(new[] { 1, 2, 3 }, results.Select(order => order.Id));
        Assert.Null(results[0].CustomerName);
        Assert.Null(results[0].Customer);
        Assert.Empty(results[0].Items);
        Assert.Equal("Ada", results[1].CustomerName);
        Assert.Equal(new ProjectionCustomerDto(1, "Ada"), results[1].Customer);
        Assert.Equal(new[] { "Keyboard", "Mouse" }, results[1].Items.OrderBy(item => item.Id).Select(item => item.ProductName));
        Assert.Equal(new[] { 2, 1 }, results[1].Items.OrderBy(item => item.Id).Select(item => item.Quantity));
        Assert.Single(results[2].Items);
        Assert.Equal(1, observer.QueryCount);
        Assert.Equal(0, observer.EntityCount);
        Assert.Empty(context.ChangeTracker.Entries());
    }

    [Fact]
    public async Task Filtering_ordering_and_pagination_remain_in_the_database_query()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var observer = new ProjectionQueryObserver();
        var options = new DbContextOptionsBuilder<ProjectionDbContext>().UseSqlite(connection)
            .AddInterceptors(observer).Options;
        await using var context = new ProjectionDbContext(options);
        await SeedAsync(context, CancellationToken.None);
        observer.Reset();

        var query = context.Orders.AsNoTracking().Where(order => order.CustomerId != null)
            .OrderByDescending(order => order.Id).Skip(1).Take(1).ProjectToDto();
        var sql = query.ToQueryString();
        Assert.Contains("WHERE", sql, StringComparison.Ordinal);
        Assert.Contains("LIMIT", sql, StringComparison.Ordinal);
        Assert.Contains("OFFSET", sql, StringComparison.Ordinal);

        var result = Assert.Single(await query.ToListAsync());

        Assert.Equal(2, result.Id);
        Assert.Equal(2, result.Items.Count);
        Assert.Equal(1, observer.QueryCount);
        Assert.Equal(0, observer.EntityCount);
    }

    [Fact]
    public async Task Async_execution_honors_cancellation_and_leaves_the_query_reusable()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<ProjectionDbContext>().UseSqlite(connection).Options;
        await using var context = new ProjectionDbContext(options);
        await SeedAsync(context, CancellationToken.None);
        var query = context.Orders.OrderBy(order => order.Id).ProjectToDto();
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => query.ToListAsync(cancellation.Token));

        Assert.Equal(3, (await query.ToListAsync()).Count);
    }

    [Theory]
    [InlineData(QueryTrackingBehavior.TrackAll)]
    [InlineData(QueryTrackingBehavior.NoTracking)]
    [InlineData(QueryTrackingBehavior.NoTrackingWithIdentityResolution)]
    public async Task Pure_dto_navigation_projection_does_not_materialize_or_track_entities(QueryTrackingBehavior tracking)
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var observer = new ProjectionQueryObserver();
        var options = new DbContextOptionsBuilder<ProjectionDbContext>().UseSqlite(connection)
            .UseQueryTrackingBehavior(tracking).AddInterceptors(observer).Options;
        await using var context = new ProjectionDbContext(options);
        await SeedAsync(context, CancellationToken.None);
        observer.Reset();

        var results = await context.Orders.OrderBy(order => order.Id).ProjectToDto().ToListAsync();

        Assert.Equal(3, results.Count);
        Assert.Equal("Ada", results[1].Customer!.Name);
        Assert.Equal("Ada", results[2].Customer!.Name);
        Assert.Equal(1, observer.QueryCount);
        Assert.Equal(0, observer.EntityCount);
        Assert.Empty(context.ChangeTracker.Entries());
    }

    [Fact]
    public async Task Navigation_projection_reads_database_values_even_when_the_related_entity_is_tracked_and_modified()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var observer = new ProjectionQueryObserver();
        var options = new DbContextOptionsBuilder<ProjectionDbContext>().UseSqlite(connection)
            .AddInterceptors(observer).Options;
        await using var context = new ProjectionDbContext(options);
        await SeedAsync(context, CancellationToken.None);
        var customer = await context.Set<ProjectionCustomer>().SingleAsync();
        customer.Name = "Unsaved name";
        observer.Reset();

        var results = await context.Orders.OrderBy(order => order.Id).ProjectToDto().ToListAsync();

        Assert.Equal("Ada", results[1].CustomerName);
        Assert.Equal("Ada", results[1].Customer!.Name);
        Assert.Equal("Unsaved name", customer.Name);
        Assert.Same(customer, Assert.Single(context.ChangeTracker.Entries()).Entity);
        Assert.Equal(1, observer.QueryCount);
        Assert.Equal(0, observer.EntityCount);
    }

    [Fact]
    public async Task Filtered_include_does_not_filter_a_collection_constructed_by_the_projection()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var observer = new ProjectionQueryObserver();
        var options = new DbContextOptionsBuilder<ProjectionDbContext>().UseSqlite(connection)
            .AddInterceptors(observer).Options;
        await using var context = new ProjectionDbContext(options);
        await SeedAsync(context, CancellationToken.None);
        observer.Reset();

        var results = await context.Orders.AsNoTracking()
            .Include(order => order.Customer)
            .Include(order => order.Items.Where(item => item.Quantity > 1)).ThenInclude(item => item.Product)
            .OrderBy(order => order.Id).ProjectToDto().ToListAsync();

        Assert.Equal(2, results[1].Items.Count);
        Assert.Contains(results[1].Items, item => item.Quantity == 1);
        Assert.Equal("Ada", results[1].CustomerName);
        Assert.Equal(1, observer.QueryCount);
        Assert.Equal(0, observer.EntityCount);
    }

    [Fact]
    public async Task Global_filters_on_optional_navigations_preserve_parents_and_project_null_children()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var observer = new ProjectionQueryObserver();
        var options = new DbContextOptionsBuilder<ProjectionDbContext>().UseSqlite(connection)
            .AddInterceptors(observer).Options;
        await using var context = new ProjectionDbContext(options);
        await SeedAsync(context, CancellationToken.None);
        context.HideCustomers = true;
        observer.Reset();

        var results = await context.Orders.OrderBy(order => order.Id).ProjectToDto().ToListAsync();

        Assert.Equal(3, results.Count);
        Assert.All(results, order =>
        {
            Assert.Null(order.CustomerName);
            Assert.Null(order.Customer);
        });
        Assert.Equal(2, results[1].Items.Count);
        Assert.Equal(1, observer.QueryCount);
        Assert.Equal(0, observer.EntityCount);
    }

    [Theory]
    [InlineData(false, 1, 0)]
    [InlineData(true, 2, 1)]
    public async Task Global_filters_on_required_product_navigations_filter_items_and_honor_ignore_query_filters(
        bool ignoreFilters, int secondOrderItems, int thirdOrderItems)
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var observer = new ProjectionQueryObserver();
        var options = new DbContextOptionsBuilder<ProjectionDbContext>().UseSqlite(connection)
            .AddInterceptors(observer).Options;
        await using var context = new ProjectionDbContext(options);
        await SeedAsync(context, CancellationToken.None);
        context.HideProducts = true;
        observer.Reset();
        IQueryable<ProjectionOrder> query = context.Orders;
        if (ignoreFilters)
        {
            query = query.IgnoreQueryFilters();
        }

        var results = await query.OrderBy(order => order.Id).ProjectToDto().ToListAsync();

        Assert.Equal(3, results.Count);
        Assert.Equal(secondOrderItems, results[1].Items.Count);
        Assert.Equal(thirdOrderItems, results[2].Items.Count);
        Assert.Equal(1, observer.QueryCount);
        Assert.Equal(0, observer.EntityCount);
    }

    [Theory]
    [InlineData(false, 1)]
    [InlineData(true, 3)]
    public async Task Collections_two_levels_deep_preserve_results_with_single_and_split_queries(bool split, int commandCount)
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var observer = new ProjectionQueryObserver();
        var options = new DbContextOptionsBuilder<ProjectionDbContext>().UseSqlite(connection)
            .AddInterceptors(observer).Options;
        await using var context = new ProjectionDbContext(options);
        await SeedAsync(context, CancellationToken.None);
        observer.Reset();
        var query = split ? context.Orders.AsSplitQuery() : context.Orders.AsSingleQuery();

        var results = await query.OrderBy(order => order.Id).ProjectToGraph().ToListAsync();

        Assert.Equal(new[] { 1, 2, 3 }, results.Select(order => order.Id));
        Assert.Empty(results[0].Items);
        var items = results[1].Items.OrderBy(item => item.Id).ToList();
        Assert.Equal(2, items.Count);
        Assert.Equal("Keyboard", items[0].ProductName);
        Assert.Equal(new[] { "Mechanical", "Wired" }, items[0].Labels.OrderBy(label => label.Id).Select(label => label.Name));
        Assert.Equal("Optical", Assert.Single(items[1].Labels).Name);
        Assert.Equal("Optical", Assert.Single(Assert.Single(results[2].Items).Labels).Name);
        Assert.Equal(commandCount, observer.QueryCount);
        Assert.All(observer.Commands, sql => Assert.DoesNotContain("InternalNote", sql, StringComparison.Ordinal));
        Assert.Equal(0, observer.EntityCount);
        Assert.Empty(context.ChangeTracker.Entries());
    }

    [Fact]
    public async Task Synchronous_navigation_projection_executes_one_query_without_materializing_entities()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var observer = new ProjectionQueryObserver();
        var options = new DbContextOptionsBuilder<ProjectionDbContext>().UseSqlite(connection)
            .AddInterceptors(observer).Options;
        await using var context = new ProjectionDbContext(options);
        await SeedAsync(context, CancellationToken.None);
        observer.Reset();

        var results = context.Orders.OrderBy(order => order.Id).ProjectToDto().ToList();

        Assert.Equal(3, results.Count);
        Assert.Equal("Keyboard", results[1].Items.OrderBy(item => item.Id).First().ProductName);
        Assert.Equal(1, observer.QueryCount);
        Assert.Equal(0, observer.EntityCount);
    }

    [Fact]
    public async Task Null_safe_member_mapping_keeps_optional_navigations_and_collections_translatable()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var observer = new ProjectionQueryObserver();
        var options = new DbContextOptionsBuilder<ProjectionDbContext>().UseSqlite(connection)
            .AddInterceptors(observer).Options;
        await using var context = new ProjectionDbContext(options);
        await SeedAsync(context, CancellationToken.None);
        observer.Reset();
        var query = context.Orders.OrderBy(order => order.Id).ProjectNullSafe();
        var sql = query.ToQueryString();

        var results = await query.ToListAsync();

        Assert.Equal(0, observer.EntityCount);
        Assert.DoesNotContain("InternalNote", sql, StringComparison.Ordinal);
        Assert.Null(results[0].Customer);
        Assert.Null(results[0].CustomerName);
        Assert.Empty(results[0].Items);
        Assert.Equal("Ada", results[1].Customer!.Name);
        Assert.Equal(2, results[1].Items.Count);
        Assert.Equal(1, observer.QueryCount);
        Assert.Equal(0, observer.EntityCount);
    }

    [Theory]
    [InlineData(false, 1)]
    [InlineData(true, 3)]
    public async Task Null_safe_collections_below_optional_references_stay_empty_without_materializing_entities(
        bool split, int commandCount)
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var observer = new ProjectionQueryObserver();
        var options = new DbContextOptionsBuilder<ProjectionDbContext>().UseSqlite(connection)
            .AddInterceptors(observer).Options;
        await using var context = new ProjectionDbContext(options);
        await SeedAsync(context, CancellationToken.None);
        observer.Reset();
        var query = split ? context.Orders.AsSplitQuery() : context.Orders.AsSingleQuery();

        var results = await query.OrderBy(order => order.Id).ProjectOptionalGraph().ToListAsync();

        Assert.Equal(3, results.Count);
        Assert.Empty(results[0].Items);
        var items = results[1].Items.OrderBy(item => item.Id).ToList();
        Assert.Equal(2, items.Count);
        Assert.Equal("Keyboard", items[0].ProductName);
        Assert.Equal(2, items[0].Labels.Count);
        Assert.Null(items[1].ProductName);
        Assert.Empty(items[1].Labels);
        Assert.Single(Assert.Single(results[2].Items).Labels);
        Assert.Equal(commandCount, observer.QueryCount);
        Assert.All(observer.Commands, sql => Assert.DoesNotContain("InternalNote", sql, StringComparison.Ordinal));
        Assert.Equal(0, observer.EntityCount);
        Assert.Empty(context.ChangeTracker.Entries());
    }

    private static async Task SeedAsync(ProjectionDbContext context, CancellationToken cancellationToken)
    {
        await context.Database.EnsureCreatedAsync(cancellationToken);
        var customer = new ProjectionCustomer { Id = 1, Name = "Ada" };
        var keyboard = new ProjectionProduct
        {
            Id = 1,
            Name = "Keyboard",
            Labels =
            [
                new ProjectionLabel { Id = 1, Name = "Mechanical" },
                new ProjectionLabel { Id = 2, Name = "Wired" }
            ]
        };
        var mouse = new ProjectionProduct
        {
            Id = 2,
            Name = "Mouse",
            Labels = [new ProjectionLabel { Id = 3, Name = "Optical" }]
        };
        context.Orders.AddRange(
            new ProjectionOrder { Id = 1 },
            new ProjectionOrder
            {
                Id = 2,
                Customer = customer,
                Items =
                [
                    new ProjectionItem { Id = 1, Product = keyboard, OptionalProduct = keyboard, Quantity = 2 },
                    new ProjectionItem { Id = 2, Product = mouse, Quantity = 1 }
                ]
            },
            new ProjectionOrder
            {
                Id = 3,
                Customer = customer,
                Items = [new ProjectionItem { Id = 3, Product = mouse, OptionalProduct = mouse, Quantity = 4 }]
            });
        await context.SaveChangesAsync(cancellationToken);
        context.ChangeTracker.Clear();
    }
}
