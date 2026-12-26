using System.Globalization;
using CSharpBridge.Sdk;

namespace BridgeTutorial;

public sealed class BridgeTutorialMod : IMod
{
    public void Register(ModBuilder mod)
    {
        bool bootstrapped = BootstrapMixins.Ran;
        mod.AddCommand("bootstrap", game => game.SendMessage(bootstrapped ? "early mixin ran" : "early mixin pending"));
        var transformed = (int)mod.Java.InvokeStatic(BootstrapBytecode.Target, BootstrapBytecode.Probe, "()I")!;
        mod.AddCommand("bytecode", game => game.SendMessage($"Bootstrap bytecode: {transformed}"));
        mod.AddBlock("trail_marker", new BlockOptions(Hardness: 0.8f, LightLevel: 10),
            onUse: game => game.SendMessage($"Marker at {game.Position.X}, {game.Position.Y}, {game.Position.Z}"));
        mod.AddItem("survey_wand", new ItemOptions(StackSize: 1), onUseOnBlock: game =>
        {
            var marker = game.Position.Above();
            if (game.GetBlock(marker) != "minecraft:air")
            {
                game.SendMessage("The space above this block is occupied.");
                return;
            }
            if (game.SetBlock(marker, "bridge_tutorial:trail_marker"))
            {
                int placed = int.TryParse(game.GetState("placed"), out var previous) ? previous + 1 : 1;
                game.SetState("placed", placed.ToString(CultureInfo.InvariantCulture));
                game.SetCooldown(40);
            }
        });
        mod.AddCommand("uses", game => game.SendMessage($"Markers placed: {game.GetState("placed") ?? "0"}"));
        mod.OnPlayerJoin(game => game.SendMessage("BridgeTutorial is available. Use /bridge_tutorial uses for the marker count."));
        mod.AddItem("field_dressing", new ItemOptions(StackSize: 16), onUse: game =>
        {
            if (game.Player is not { } player || player.Health >= player.MaxHealth) return;
            game.Heal(4);
            game.SetCooldown(40);
            game.ConsumeItem();
        });
        mod.AddCommand("kit", game =>
        {
            if (game.Player == null) return;
            game.GiveItem("bridge_tutorial:survey_wand");
            game.GiveItem("bridge_tutorial:field_dressing", 3);
            game.GiveItem("bridge_tutorial:glowing_marker");
            game.SendMessage($"Kit delivered in {game.Dimension}");
        }, permissionLevel: 2);
        mod.AddCommand("reset", game => game.SetState("placed", null), permissionLevel: 2);

        var jobs = new AsyncLesson();
        jobs.Register(mod);
        mod.ExportApi<int, string>("startup", 1, _ => $"{bootstrapped}/{transformed}/{jobs.Last}");
        mod.AddCommand("java", game => game.SendMessage(JavaLesson.Inspect(game.Java)));
        var javaInfo = JavaLesson.Inspect(mod.Java);
        mod.ExportApi<int, string>("java", 1, _ => javaInfo);
        TargetMod.Register(mod);
        PingPanelMod.Register(mod);
        NativeFeatures.Register(mod);
        MarkerMixins.Register(mod);
    }
}



