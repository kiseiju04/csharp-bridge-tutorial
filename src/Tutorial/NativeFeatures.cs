using CSharpBridge.Sdk;

namespace BridgeTutorial;

internal static class NativeFeatures
{
    private const string Item = "net.minecraft.world.item.Item";
    private const string ItemProperties = Item + "$Properties";
    private const string ResourceKey = "Lnet/minecraft/resources/ResourceKey;";
    private const string ResourceLocation = "Lnet/minecraft/resources/ResourceLocation;";

    internal static void Register(ModBuilder mod)
    {
        RegisterShield(mod);
        RegisterGlowingItem(mod);
        mod.AddCommand("time", game =>
        {
            var ticks = (long)game.Java.Invoke(game.JavaLevel, "net.minecraft.world.level.Level", "getGameTime", "()J")!;
            game.SendMessage($"World time: {ticks}");
        });
    }

    private static void RegisterShield(ModBuilder mod)
    {
        var eventType = mod.Loader == "forge"
            ? "net.minecraftforge.event.entity.living.LivingHurtEvent"
            : "net.neoforged.neoforge.event.entity.living.LivingIncomingDamageEvent";
        mod.OnJavaEvent(eventType, (java, damage) =>
        {
            var entity = (JavaObject)java.Invoke(damage, eventType, "getEntity",
                "()Lnet/minecraft/world/entity/LivingEntity;")!;
            var tags = (JavaObject)java.Invoke(entity, "net.minecraft.world.entity.Entity", "getTags", "()Ljava/util/Set;")!;
            if ((bool)java.Invoke(tags, "java.util.Set", "contains", "(Ljava/lang/Object;)Z", "tutorial_shield")!)
                java.Invoke(damage, eventType, "setCanceled", "(Z)V", true);
        }, priority: JavaEventPriority.High);
    }

    private static void RegisterGlowingItem(ModBuilder mod)
    {
        var foil = mod.BindJava(invocation => !(bool)invocation.CallSuper(invocation.Arguments.ToArray())!);
        var type = mod.Java.Retain(mod.Java.Subclass(Item,
            new JavaOverride("isFoil", "(Lnet/minecraft/world/item/ItemStack;)Z", foil)));
        var eventType = mod.Loader == "forge"
            ? "net.minecraftforge.registries.RegisterEvent"
            : "net.neoforged.neoforge.registries.RegisterEvent";
        mod.OnJavaEvent(eventType, (java, registration) =>
        {
            var itemKey = (JavaObject)java.GetField(null, "net.minecraft.core.registries.Registries", "ITEM", ResourceKey)!;
            var key = (JavaObject)java.Invoke(registration, eventType, "getRegistryKey", "()" + ResourceKey)!;
            if (!(bool)java.Invoke(key, "java.lang.Object", "equals", "(Ljava/lang/Object;)Z", itemKey)!)
                return;

            var id = java.InvokeStatic("net.minecraft.resources.ResourceLocation", "fromNamespaceAndPath",
                "(Ljava/lang/String;Ljava/lang/String;)" + ResourceLocation, mod.Id, "glowing_marker");
            using var supplier = java.Bind(invocation =>
            {
                var properties = invocation.Java.New(ItemProperties, "()V");
                return invocation.Java.New(type, "(Lnet/minecraft/world/item/Item$Properties;)V", properties);
            });
            var factory = java.Proxy("java.util.function.Supplier", supplier);
            java.Invoke(registration, eventType, "register",
                "(" + ResourceKey + ResourceLocation + "Ljava/util/function/Supplier;)V", itemKey, id, factory);
        }, bus: JavaEventBus.Mod);
    }
}

