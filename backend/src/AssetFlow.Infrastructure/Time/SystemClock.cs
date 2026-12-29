using AssetFlow.Application.Common.Ports;

namespace AssetFlow.Infrastructure.Time;

internal sealed class SystemClock : IClock
{
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
}
