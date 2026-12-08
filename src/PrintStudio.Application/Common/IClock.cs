namespace PrintStudio.Application.Common;

public interface IClock
{
    DateTimeOffset Now { get; }
}
