using DepiProject.Data;
using MediCare.Services.Persistence;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Data.Persistence;

public sealed class EfUnitOfWork(DepiDbContext context) : IUnitOfWork
{
    public Task<int> SaveChangesAsync(CancellationToken cancellationToken) =>
        context.SaveChangesAsync(cancellationToken);

    public async Task ExecuteInTransactionAsync(Func<CancellationToken, Task> operation, CancellationToken cancellationToken)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            await operation(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch
        {
            // Disposing the uncommitted transaction rolls it back, even on cancellation.
            context.ChangeTracker.Clear();
            throw;
        }
    }
}
