using System.Data;
using System.Data.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Qinti.Api.Infrastructure.Tenancy;

// Npgsql's pool hands the same physical connection to the next scope: app.tenant_id is set on every opening and cleared
// on closing, so a business never reaches another message. Npgsql's own reset, when the connection goes back to the
// pool, is the backup (DatabaseConfiguration refuses No Reset On Close).
internal sealed class RlsSessionInterceptor(TenantContext tenantContext) : DbConnectionInterceptor
{
    private const string SetSql = "select set_config('app.tenant_id', @tenant, false)";
    private const string ResetSql = "select set_config('app.tenant_id', '', false)";

    public override void ConnectionOpened(DbConnection connection, ConnectionEndEventData eventData)
    {
        try
        {
            using DbCommand command = CreateSetCommand(connection);
            command.ExecuteNonQuery();
        }
        catch
        {
            ResetIfOpen(connection);
            throw;
        }
    }

    public override async Task ConnectionOpenedAsync(
        DbConnection connection, ConnectionEndEventData eventData, CancellationToken cancellationToken = default)
    {
        try
        {
            await using DbCommand command = CreateSetCommand(connection);
            await command.ExecuteNonQueryAsync(cancellationToken);
        }
        catch
        {
            await ResetIfOpenAsync(connection);
            throw;
        }
    }

    public override InterceptionResult ConnectionClosing(DbConnection connection, ConnectionEventData eventData, InterceptionResult result)
    {
        ResetIfOpen(connection);
        return result;
    }

    public override async ValueTask<InterceptionResult> ConnectionClosingAsync(
        DbConnection connection, ConnectionEventData eventData, InterceptionResult result)
    {
        await ResetIfOpenAsync(connection);
        return result;
    }

    private DbCommand CreateSetCommand(DbConnection connection)
    {
        DbCommand command = connection.CreateCommand();
        command.CommandText = SetSql;
        DbParameter tenant = command.CreateParameter();
        tenant.ParameterName = "tenant";
        tenant.DbType = DbType.String;
        tenant.Value = tenantContext.TenantId?.ToString() ?? string.Empty;
        command.Parameters.Add(tenant);
        return command;
    }

    private static void ResetIfOpen(DbConnection connection)
    {
        if (connection.State != ConnectionState.Open)
        {
            return;
        }

        try
        {
            using DbCommand command = connection.CreateCommand();
            command.CommandText = ResetSql;
            command.ExecuteNonQuery();
        }
        catch (Exception ex) when (ex is DbException or InvalidOperationException)
        {
            // Npgsql's reset clears the session when the connection goes back to the pool.
        }
    }

    private static async Task ResetIfOpenAsync(DbConnection connection)
    {
        if (connection.State != ConnectionState.Open)
        {
            return;
        }

        try
        {
            await using DbCommand command = connection.CreateCommand();
            command.CommandText = ResetSql;
            await command.ExecuteNonQueryAsync();
        }
        catch (Exception ex) when (ex is DbException or InvalidOperationException)
        {
            // Npgsql's reset clears the session when the connection goes back to the pool.
        }
    }
}
