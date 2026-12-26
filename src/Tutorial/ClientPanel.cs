using System.Diagnostics;
using CSharpBridge.Sdk;

namespace BridgeTutorial;

internal sealed class ClientPanel
{
    private const string Minecraft = "net.minecraft.client.Minecraft";
    private const string KeyMapping = "net.minecraft.client.KeyMapping";
    private const string Screen = "net.minecraft.client.gui.screens.Screen";
    private const string Component = "net.minecraft.network.chat.Component";
    private const string GuiGraphics = "net.minecraft.client.gui.GuiGraphics";
    private const string Button = "net.minecraft.client.gui.components.Button";
    private const string ButtonBuilder = Button + "$Builder";
    private const string GuiListener = "Lnet/minecraft/client/gui/components/events/GuiEventListener;";
    private const string WidgetInvoker = "csharpbridge.generated.bridge_tutorial.Access_add_widget";
    private const int F8 = 297; // GLFW_KEY_F8
    private const int PanelWidth = 224;

    private TextChannel channel = null!;
    private JavaCallback init = null!;
    private JavaCallback pause = null!;
    private JavaCallback press = null!;
    private JavaObject? key;
    private JavaObject? panelClass;
    private string? pending;
    private long sent;
    private string status = "Send a ping to measure the round trip.";
    private int statusColor = unchecked((int)0xffbac6d4);

    internal void Register(ModBuilder mod, TextChannel textChannel)
    {
        channel = textChannel;
        init = mod.BindJava(Init);
        pause = mod.BindJava(_ => false);
        press = mod.BindJava(invocation =>
        {
            Send(invocation.Java);
            return null;
        });
        string loader = mod.Loader == "forge" ? "net.minecraftforge" : "net.neoforged.neoforge";
        string events = loader + ".client.event.";
        mod.OnJavaEvent(events + "RegisterKeyMappingsEvent", (java, ev) =>
        {
            var mapping = java.New(KeyMapping, "(Ljava/lang/String;ILjava/lang/String;)V",
                "key.bridge_tutorial.open", F8, "key.categories.misc");
            java.Invoke(ev, events + "RegisterKeyMappingsEvent", "register", "(Lnet/minecraft/client/KeyMapping;)V", mapping);
            key = java.Retain(mapping);
        }, bus: JavaEventBus.Mod);
        string tick = mod.Loader == "forge"
            ? "net.minecraftforge.event.TickEvent$ClientTickEvent$Post"
            : events + "ClientTickEvent$Post";
        mod.OnJavaEvent(tick, (java, _) => Tick(java));
        mod.OnJavaEvent(events + "ScreenEvent$Render$Post",
            (java, ev) => Draw(java, ev, events + "ScreenEvent"));
    }

    internal void Receive(TextPacketContext context, string reply)
    {
        if (reply == pending)
        {
            pending = null;
            status = $"Reply received in {Stopwatch.GetElapsedTime(sent).TotalMilliseconds:F0} ms.";
            statusColor = unchecked((int)0xff80d6aa);
        }
    }

    private void Tick(JavaContext java)
    {
        if (pending != null && Stopwatch.GetElapsedTime(sent) >= TimeSpan.FromSeconds(5))
        {
            pending = null;
            status = "The server did not reply.";
            statusColor = unchecked((int)0xffffbd90);
        }
        if (key == null || java.Invoke(key, KeyMapping, "consumeClick", "()Z") is not true)
            return;
        var client = GetMinecraft(java);
        if (java.GetField(client, Minecraft, "player", "Lnet/minecraft/client/player/LocalPlayer;") == null
            || java.GetField(client, Minecraft, "screen", "Lnet/minecraft/client/gui/screens/Screen;") != null)
            return;

        // One generated class serves every instance. Only its class reference crosses callbacks.
        panelClass ??= java.Retain(java.Subclass(Screen,
            new JavaOverride("init", "()V", init), new JavaOverride("isPauseScreen", "()Z", pause)));
        var panel = java.New(panelClass, "(Lnet/minecraft/network/chat/Component;)V", Label(java, "title"));
        java.Invoke(client, Minecraft, "setScreen", "(Lnet/minecraft/client/gui/screens/Screen;)V", panel);
    }

    private object? Init(JavaInvocation call)
    {
        var java = call.Java;
        var screen = call.Receiver!;
        var (left, top) = Position(java, screen);
        var onPress = java.Proxy(Button + "$OnPress", press);
        var builder = (JavaObject)java.InvokeStatic(Button, "builder",
            "(Lnet/minecraft/network/chat/Component;Lnet/minecraft/client/gui/components/Button$OnPress;)Lnet/minecraft/client/gui/components/Button$Builder;",
            Label(java, "send"), onPress)!;
        java.Invoke(builder, ButtonBuilder, "bounds", "(IIII)Lnet/minecraft/client/gui/components/Button$Builder;",
            left + 12, top + 56, 88, 20);
        var button = java.Invoke(builder, ButtonBuilder, "build", "()Lnet/minecraft/client/gui/components/Button;");
        java.Invoke(screen, WidgetInvoker, "csharpbridge$add_widget", $"({GuiListener}){GuiListener}", button);
        return null;
    }

    private void Send(JavaContext java)
    {
        if (pending != null)
            return;
        pending = Guid.NewGuid().ToString("N");
        sent = Stopwatch.GetTimestamp();
        try
        {
            channel.SendToServer(java, pending);
            status = "Waiting for the server…";
            statusColor = unchecked((int)0xffbac6d4);
        }
        catch (InvalidOperationException)
        {
            pending = null;
            status = "Text packets are unavailable on this server.";
            statusColor = unchecked((int)0xffffbd90);
        }
    }

    private void Draw(JavaContext java, JavaObject ev, string screenEvent)
    {
        if (panelClass == null)
            return;
        var screen = (JavaObject)java.Invoke(ev, screenEvent, "getScreen", "()Lnet/minecraft/client/gui/screens/Screen;")!;
        if (java.Invoke(panelClass, "java.lang.Class", "isInstance", "(Ljava/lang/Object;)Z", screen) is not true)
            return;
        var graphics = (JavaObject)java.Invoke(ev, screenEvent + "$Render", "getGuiGraphics",
            "()Lnet/minecraft/client/gui/GuiGraphics;")!;
        var font = java.GetField(GetMinecraft(java), Minecraft, "font", "Lnet/minecraft/client/gui/Font;");
        var (left, top) = Position(java, screen);
        java.Invoke(graphics, GuiGraphics, "fill", "(IIIII)V", left, top, left + PanelWidth, top + 48, unchecked((int)0xff17202a));
        java.Invoke(graphics, GuiGraphics, "fill", "(IIIII)V", left, top, left + 2, top + 48, statusColor);
        java.Invoke(graphics, GuiGraphics, "drawString", "(Lnet/minecraft/client/gui/Font;Lnet/minecraft/network/chat/Component;IIIZ)I",
            font, Label(java, "title"), left + 12, top + 9, unchecked((int)0xfff5f6f7), false);
        java.Invoke(graphics, GuiGraphics, "drawString", "(Lnet/minecraft/client/gui/Font;Ljava/lang/String;IIIZ)I",
            font, status, left + 12, top + 28, statusColor, false);
    }

    private static (int Left, int Top) Position(JavaContext java, JavaObject screen)
    {
        int width = (int)java.GetField(screen, Screen, "width", "I")!;
        int height = (int)java.GetField(screen, Screen, "height", "I")!;
        return ((width - PanelWidth) / 2, (height - 80) / 2);
    }

    private static JavaObject GetMinecraft(JavaContext java) =>
        (JavaObject)java.InvokeStatic(Minecraft, "getInstance", "()Lnet/minecraft/client/Minecraft;")!;

    private static JavaObject Label(JavaContext java, string key) =>
        (JavaObject)java.InvokeStatic(Component, "translatable", "(Ljava/lang/String;)Lnet/minecraft/network/chat/MutableComponent;",
            "screen.bridge_tutorial." + key)!;
}

