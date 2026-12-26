using CSharpBridge.Sdk;

namespace BridgeTutorial;

public sealed class BootstrapMixins : IEarlyMod
{
    private static int ran;

    internal static bool Ran => Volatile.Read(ref ran) != 0;

    public void OnMixin(string id, MixinContext context)
    {
        if (id == "bootstrap")
            Interlocked.Exchange(ref ran, 1);
    }
}

