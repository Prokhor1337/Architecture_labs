using PrintStudio.Application.Common;
namespace PrintStudio.Infrastructure;

public sealed class SystemClock : IClock
{
    public DateTimeOffset Now => DateTimeOffset.Now;
}
