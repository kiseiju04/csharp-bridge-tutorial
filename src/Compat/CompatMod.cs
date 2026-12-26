using System.Reflection.Emit;
using CSharpBridge.Sdk;
using HarmonyLib;

namespace BridgeCompat;

public sealed class CompatMod : IMod
{
    public void Register(ModBuilder mod)
    {
        if (!mod.Intermod.TrySubscribe<int>("bridge_tutorial", "score", 1, value => value + 3))
            throw new InvalidOperationException("The target hook was unavailable during registration.");
        if (!mod.Intermod.TryCall<LocalRequest, LocalReply>("bridge_tutorial", "score", 1, new(3), out var reply) || reply.Score != 6)
            throw new InvalidOperationException("The API did not round-trip independent DTOs or apply the hook.");
        if (mod.Intermod.TryCall<int, int>("interop_absent", "score", 1, 0, out _) ||
            mod.Intermod.TryCall<int, int>("bridge_tutorial", "score", 2, 0, out _))
            throw new InvalidOperationException("An unavailable API reported a result.");
        mod.ExportApi<int, bool>("installed", 1, _ => true);
        mod.AddCommand("api", game =>
        {
            if (mod.Intermod.TryCall<LocalRequest, LocalReply>("bridge_tutorial", "score", 1, new(5), out var result))
                game.SendMessage($"Score: {result.Score}");
        });
    }

    private sealed record LocalRequest(int Value);
    private sealed record LocalReply(int Score);
}

internal static class Patches
{
    private static void DoubleInput(ref int __0) => __0 *= 2;
    private static void AddSeven(ref int __result) => __result += 7;
    private static void DoubleResult(ref int __result) => __result *= 2;

    private static bool Skip(ref int __result)
    {
        __result = 17;
        return false;
    }

    private static IEnumerable<CodeInstruction> ChangeConstant(IEnumerable<CodeInstruction> instructions)
    {
        foreach (var instruction in instructions)
        {
            if (instruction.opcode == OpCodes.Ldc_I4_5)
                instruction.opcode = OpCodes.Ldc_I4_8;
            yield return instruction;
        }
    }
}


