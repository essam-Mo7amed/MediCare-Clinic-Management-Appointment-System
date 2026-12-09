namespace MediCare.Services.Persistence;

public interface IReadRepository<in TFilter, TItem>
{
    Task<IReadOnlyList<TItem>> ListAsync(TFilter filter, CancellationToken cancellationToken);
}
