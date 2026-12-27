using System.Data.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace XBullet.EasyMapping.Projection.Tests;

internal sealed class ProjectionQueryObserver : DbCommandInterceptor, IMaterializationInterceptor
{
    public int QueryCount
    {
        get; private set;
    }

    public int EntityCount
    {
        get; private set;
    }

    public List<string> Commands { get; } = [];

    public void Reset()
    {
        QueryCount = 0;
        EntityCount = 0;
        Commands.Clear();
    }

    public object InitializedInstance(MaterializationInterceptionData materializationData, object entity)
    {
        EntityCount++;
        return entity;
    }

    public override InterceptionResult<DbDataReader> ReaderExecuting(
        DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result)
    {
        QueryCount++;
        Commands.Add(command.CommandText);
        return result;
    }

    public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
        DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result,
        CancellationToken cancellationToken = default)
    {
        QueryCount++;
        Commands.Add(command.CommandText);
        return new ValueTask<InterceptionResult<DbDataReader>>(result);
    }
}
