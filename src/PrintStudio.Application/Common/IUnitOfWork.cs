namespace PrintStudio.Application.Common;

public interface IUnitOfWork
{
    Task Commit(CancellationToken ct);
}
