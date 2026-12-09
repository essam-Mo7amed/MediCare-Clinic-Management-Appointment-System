using MediCare.Services.Persistence;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Data.Persistence;

public abstract class EfReadRepository<TFilter, TItem> : IReadRepository<TFilter, TItem>
{
    protected abstract IQueryable<TItem> Project(TFilter filter);

    public async Task<IReadOnlyList<TItem>> ListAsync(TFilter filter, CancellationToken cancellationToken) =>
        await Project(filter).ToListAsync(cancellationToken);
}
