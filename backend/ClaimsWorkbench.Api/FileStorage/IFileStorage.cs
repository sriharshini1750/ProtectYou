namespace ClaimsWorkbench.Api.FileStorage;

public interface IFileStorage
{
    Task SaveAsync(string relativePath, Stream content, CancellationToken cancellationToken = default);
    Stream? OpenRead(string relativePath);
    void Delete(string relativePath);
}
