using System.Diagnostics;

namespace Application.Common.Telemetry;

public static class AppActivitySource
{
    public static readonly ActivitySource Instance =
        new(AssemblyReference.Assembly.GetName().Name!);
}