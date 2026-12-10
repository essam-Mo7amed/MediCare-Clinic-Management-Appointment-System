using DepiProject.Data;
using MediCare.Services.Persistence;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Data.Persistence;

public sealed class EfUnitOfWork(DepiDbContext context) : IUnitOfWork
{
    public Task<int> SaveChangesAsync(CancellationToken cancellationToken) =>
        context.SaveChangesAsync(cancellationToken);

    public async Task ExecuteInTransactionAsync(
        Func<CancellationToken, Task> operation,
        CancellationToken cancellationToken,
        System.Data.IsolationLevel isolation = System.Data.IsolationLevel.ReadCommitted
    )
    {
        await using var transaction = await context.Database.BeginTransactionAsync(
            isolation,
            cancellationToken
        );
        try
        {
            await operation(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (Exception ex)
            when (ex.GetBaseException()
                    is Microsoft.Data.SqlClient.SqlException { Number: 51001 or 1205 or 1222 or -2 }
            )
        {
            context.ChangeTracker.Clear();
            throw new MediCare.Services.Booking.BookingError(
                503,
                "Scheduling is busy. Retry the same request."
            );
        }
        catch
        {
            // Disposing the uncommitted transaction rolls it back, even on cancellation.
            context.ChangeTracker.Clear();
            throw;
        }
    }
}
