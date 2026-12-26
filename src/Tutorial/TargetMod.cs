using System.Runtime.CompilerServices;
using CSharpBridge.Sdk;

namespace BridgeTutorial;

internal static class TargetMod
{
    internal static void Register(ModBuilder mod)
    {
        var hook = mod.DefineHook<int>("score", 1);
        mod.ExportApi<ScoreRequest, ScoreReply>("score", 1, request => new(hook.Apply(request.Value)));
        var rules = new Rules();
        // Calling during registration also verifies that patches are already active.
        string results = $"{rules.CallScore(3)} / {rules.Skip(4)} / {rules.UntouchedOverload()}";
        mod.ExportApi<int, string>("probe", 1, _ => results);
        mod.AddCommand("probe", game => game.SendMessage(results));
    }

    private sealed record ScoreRequest(int Value);
    private sealed record ScoreReply(int Score);
}

internal sealed class Rules
{
    internal int CallScore(int value) => Score(value);
    internal int UntouchedOverload() => Score("ab");

    [MethodImpl(MethodImplOptions.NoInlining)]
    private int Score(int value) => value + 5;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private int Score(string value) => value.Length + 100;

    [MethodImpl(MethodImplOptions.NoInlining)]
    internal int Skip(int value) => value + 50;
}


