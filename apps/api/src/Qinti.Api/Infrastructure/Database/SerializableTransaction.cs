using System.Data;
using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Qinti.Api.Domain;

namespace Qinti.Api.Infrastructure.Database;

// Like the academy's: a write that can cross another runs serializable and is retried; it commits only a successful Result.
internal static class SerializableTransaction
{
    private const int AttemptsForTenSimultaneousRequests = 12;
    private const string SerializationFailure = "40001";
    private const string Deadlock = "40P01";
    private const string UniqueViolation = "23505";

    public static async Task<Result<T>> RunRetryingConflictsAsync<T>(AppDbContext db, Func<Task<Result<T>>> work, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(work);
        for (int attempt = 1; ; attempt++)
        {
            try
            {
                await using IDbContextTransaction transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
                Result<T> result = await work();
                if (result.IsSuccess)
                {
                    await transaction.CommitAsync(ct);
                }

                return result;
            }
            catch (Exception ex) when (attempt < AttemptsForTenSimultaneousRequests && IsConflictWithAnotherWrite(ex))
            {
                db.ChangeTracker.Clear();
                await WaitRandomlyToNotConflictAgainAsync(attempt, ct);
            }
        }
    }

    private static bool IsConflictWithAnotherWrite(Exception ex) =>
        ex.GetBaseException() is DbException { SqlState: SerializationFailure or Deadlock or UniqueViolation };

    private static Task WaitRandomlyToNotConflictAgainAsync(int attempt, CancellationToken ct) =>
        Task.Delay(Random.Shared.Next(5, 20 * attempt), ct);
}
