using MediCare.Services.Clinical;

namespace MediCare.Data.Clinical;

public sealed class LocalClinicalFileStore(string storagePath) : IClinicalFileStore
{
    private readonly string _root = Path.GetFullPath(storagePath);

    public async Task<string> SaveAsync(byte[] content, CancellationToken ct)
    {
        System.IO.Directory.CreateDirectory(_root);
        var key = Guid.NewGuid().ToString("N");
        var temporary = Path.Combine(_root, key + ".tmp");
        var destination = Path.Combine(_root, key);
        try
        {
            await File.WriteAllBytesAsync(temporary, content, ct);
            File.Move(temporary, destination);
        }
        finally
        {
            File.Delete(temporary);
        }
        return key;
    }

    public Task<Stream> OpenReadAsync(string key, CancellationToken ct)
    {
        if (!Guid.TryParseExact(key, "N", out _)) throw new FileNotFoundException();
        Stream stream = new FileStream(Path.Combine(_root, key), FileMode.Open, FileAccess.Read, FileShare.Read,
            81920, FileOptions.Asynchronous | FileOptions.SequentialScan);
        return Task.FromResult(stream);
    }

    public Task DeleteAsync(string key, CancellationToken ct)
    {
        if (Guid.TryParseExact(key, "N", out _)) File.Delete(Path.Combine(_root, key));
        return Task.CompletedTask;
    }
}
