using System.Collections.Concurrent;
using CSharpBridge.Sdk;

namespace BridgeTutorial;

// A new mailbox per world keeps late replies from an old save isolated.
internal sealed class AsyncLesson
{
    private ConcurrentQueue<int> mailbox = new();
    private bool busy;
    internal int? Last { get; private set; }

    internal void Register(ModBuilder mod)
    {
        bool forge = mod.Loader == "forge";
        string events = forge ? "net.minecraftforge.event." : "net.neoforged.neoforge.event.";
        mod.OnJavaEvent(events + "server.ServerStartedEvent", (_, _) =>
        {
            mailbox = new();
            Last = null;
            Start(7);
        });
        string tick = forge ? "TickEvent$ServerTickEvent$Post" : "tick.ServerTickEvent$Post";
        mod.OnJavaEvent(events + tick, (_, _) =>
        {
            if (!mailbox.TryDequeue(out var result)) return;
            Last = result;
            busy = false;
        });
        mod.AddCommand("square", game =>
        {
            if (string.IsNullOrWhiteSpace(game.Arguments))
                game.SendMessage(busy ? "Pending" : $"Last square: {Last}");
            else if (busy || !int.TryParse(game.Arguments, out int n) || n is < -10000 or > 10000)
                game.SendMessage("Wait for completion and use an integer from -10000 to 10000.");
            else
            {
                Start(n);
                game.SendMessage("Run /bridge_tutorial square to read the result.");
            }
        }, permissionLevel: 2);
    }

    private void Start(int value)
    {
        busy = true;
        _ = ComputeAsync(value, mailbox);
    }

    private static async Task ComputeAsync(int value, ConcurrentQueue<int> replies)
    {
        // Simulate latency without retaining a Java object or GameContext.
        await Task.Delay(1).ConfigureAwait(false);
        replies.Enqueue(value * value);
    }
}
