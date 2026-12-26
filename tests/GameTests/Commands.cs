using CSharpBridge.Sdk;

namespace Lessons;

public sealed partial class Tests
{
    // Use the real dispatcher, capturing feedback from a temporary Java proxy.
    static int Placed(GameTestContext t)
    {
        const string Server = "net.minecraft.server.MinecraftServer";
        const string Source = "net.minecraft.commands.CommandSourceStack";
        var j=t.Java;
        var messages=new List<string>();
        using var listener=j.Bind(call =>
        {
            if (call.Method == "sendSystemMessage")
            {
                var component=(JavaObject)call.Arguments[0]!;
                messages.Add((string)call.Java.Invoke(component,"net.minecraft.network.chat.Component",
                    "getString","()Ljava/lang/String;")!);
                return null;
            }
            return call.Method is "acceptsSuccess" or "acceptsFailure";
        });
        var proxy=j.Proxy("net.minecraft.commands.CommandSource",listener);
        var server=(JavaObject)j.Invoke(t.JavaLevel,Level,"getServer","()Lnet/minecraft/server/MinecraftServer;")!;
        var source=(JavaObject)j.Invoke(server,Server,"createCommandSourceStack","()Lnet/minecraft/commands/CommandSourceStack;")!;
        source=(JavaObject)j.Invoke(source,Source,"withLevel","(Lnet/minecraft/server/level/ServerLevel;)Lnet/minecraft/commands/CommandSourceStack;",t.JavaLevel)!;
        source=(JavaObject)j.Invoke(source,Source,"withSource","(Lnet/minecraft/commands/CommandSource;)Lnet/minecraft/commands/CommandSourceStack;",proxy)!;
        var commands=(JavaObject)j.Invoke(server,Server,"getCommands","()Lnet/minecraft/commands/Commands;")!;
        var dispatcher=(JavaObject)j.Invoke(commands,"net.minecraft.commands.Commands","getDispatcher","()Lcom/mojang/brigadier/CommandDispatcher;")!;
        var result=j.Invoke(dispatcher,"com.mojang.brigadier.CommandDispatcher","execute",
            "(Ljava/lang/String;Ljava/lang/Object;)I",Id+" uses",source);
        const string prefix="Markers placed: ";
        t.Assert(result is 1 && messages.Count==1 && messages[0].StartsWith(prefix), "Command feedback");
        return int.Parse(messages[0][prefix.Length..]);
    }
}
