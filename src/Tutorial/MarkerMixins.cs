using CSharpBridge.Sdk;

namespace BridgeTutorial;

internal static class MarkerMixins
{
    private const string ItemStack = "net.minecraft.world.item.ItemStack";
    private const string Item = "net.minecraft.world.item.Item";
    private const string Args = "org.spongepowered.asm.mixin.injection.invoke.arg.Args";
    private const string Access = "csharpbridge.generated.bridge_tutorial.Access_";
    private const string Description = "item.bridge_tutorial.glowing_marker";
    private const string MixedDescription = Description + "_mixin";

    internal static void Register(ModBuilder mod)
    {
        mod.OnMixin("marker_name", call =>
        {
            if (Equals(call.OriginalReturnValue, Description))
                call.SetReturnValue(MixedDescription);
        });
        mod.OnMixin("marker_duration", call =>
        {
            if (call.Arguments[0] is JavaObject stack && IsMarker(call, stack))
                call.SetReturnValue(37);
        });
        mod.OnMixin("marker_growth", call =>
        {
            if (call.Arguments[0] is 2 && IsMarker(call, call.Receiver!))
                call.Cancel();
        });
        mod.OnMixin("marker_limit", call =>
        {
            var stack = (JavaObject)call.Arguments[0]!;
            var count = (int)call.Arguments[1]!;
            SetCount(call, stack, count == 8 && IsMarker(call, stack) ? 7 : count);
        });
        mod.OnMixin("marker_shrink", call =>
        {
            if (call.OriginalReturnValue is -2 && IsMarker(call, call.Receiver!))
                call.SetReturnValue(-1);
        });
        mod.OnMixin("marker_consume", call =>
        {
            var arguments = (JavaObject)call.Arguments[0]!;
            if (IsMarker(call, call.Receiver!) && call.Java.Invoke(arguments, Args, "get", "(I)Ljava/lang/Object;", 0) is 3)
                call.Java.Invoke(arguments, Args, "set", "(ILjava/lang/Object;)V", 0, 1);
        });
        mod.OnMixin("marker_count", call =>
        {
            if (call.OriginalReturnValue is 99 && IsMarker(call, call.Receiver!))
                call.SetReturnValue(9);
        });
        mod.OnMixin("marker_stacking", call =>
        {
            if (IsMarker(call, call.Receiver!))
                call.SetReturnValue(64);
        });
        mod.OnMixin("marker_bar_width", call =>
        {
            var stack = call.Receiver!;
            var item = (JavaObject)call.Java.Invoke(stack, ItemStack, "getItem", "()Lnet/minecraft/world/item/Item;")!;
            var id = call.Java.Invoke(item, Access + "raw_description", "csharpbridge$raw_description", "()Ljava/lang/String;");
            if (Equals(id, Description))
            {
                call.SetReturnValue(7);
                return;
            }
            call.SetReturnValue(call.Java.Invoke(item, Item, "getBarWidth", "(Lnet/minecraft/world/item/ItemStack;)I", stack));
        });
        mod.OnMixin("marker_copy", call =>
        {
            if (call.Arguments[0] is 13 && IsMarker(call, call.Receiver!))
            {
                var copy = (JavaObject)call.Locals[0]!;
                int original = (int)call.Java.Invoke(copy, Access + "raw_count", "csharpbridge$raw_count", "()I")!;
                call.Java.Invoke(copy, Access + "set_raw_count", "csharpbridge$set_raw_count", "(I)V", original + 3);
                call.SetReturnValue(copy);
            }
        });
    }

    private static void SetCount(MixinContext call, JavaObject stack, int count) =>
        call.Java.Invoke(stack, ItemStack, "setCount", "(I)V", count);

    private static bool IsMarker(MixinContext call, JavaObject stack) =>
        Equals(call.Java.Invoke(stack, ItemStack, "getDescriptionId", "()Ljava/lang/String;"), MixedDescription);
}

