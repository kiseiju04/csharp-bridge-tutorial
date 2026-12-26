using CSharpBridge.Sdk;

namespace BridgeTutorial;

internal static class PingPanelMod
{
    internal static void Register(ModBuilder mod)
    {
        var client = mod.PhysicalSide == "CLIENT" ? new ClientPanel() : null;
        Action<TextPacketContext, string>? onClient = client == null ? null : client.Receive;
        TextChannel channel = null!;
        channel = mod.AddTextChannel("ping", onServer: (context, message) =>
        {
            // The server accepts a single nonce and echoes only to the authenticated sender.
            if (message.Length == 32 && Guid.TryParseExact(message, "N", out _) && context.Sender is { } player)
                channel.SendToPlayer(context.Java, player, message);
        }, onClient: onClient);
        client?.Register(mod, channel);
    }
}


