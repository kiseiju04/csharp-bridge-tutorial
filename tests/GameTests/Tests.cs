using CSharpBridge.Sdk;

namespace Lessons;

public sealed partial class Tests : IMod
{
    const string Id = "bridge_tutorial";
    const string Item = "net.minecraft.world.item.Item";
    const string Stack = Item + "Stack";
    const string Helper = "net.minecraft.gametest.framework.GameTestHelper";
    const string Entity = "net.minecraft.world.entity.Entity";
    const string Living = "net.minecraft.world.entity.LivingEntity";
    const string Level = "net.minecraft.world.level.Level";
    private record Request(int Value);
    private record Reply(int Score);

    public void Register(ModBuilder mod)
    {
        mod.AddGameTest("java_handles", t =>
        {
            t.Assert(mod.Intermod.TryCall<int,string>(Id,"java",1,0,out var info)
                && info == "java.lang.String/3/0/True", $"JVM references: {info}");
        });
        mod.AddGameTest("startup", t =>
        {
            t.Assert(mod.Intermod.TryCall<int,string>(Id,"startup",1,0,out var info)
                && info == "True/42/49", $"Early mixin/ASM/background result: {info}");
        });
        mod.AddGameTest("interop", t =>
        {
            bool patched = mod.Intermod.TryCall<int,bool>(Id+"_compat","installed",1,0,out var yes) && yes;
            t.Assert(mod.Intermod.TryCall<int,string>(Id,"probe",1,0,out var result)
                && result == (patched ? "42 / 17 / 102" : "8 / 54 / 102"), $"Unexpected patches: {result}");
            t.Assert(mod.Intermod.TryCall<Request,Reply>(Id,"score",1,new(5),out var reply)
                && reply.Score == (patched ? 8 : 5), "Hook result");
            t.Assert(!mod.Intermod.TryCall<Request,Reply>(Id,"score",2,new(5),out _), "Unsupported version");
        });
        mod.AddGameTest("marker_block", t =>
        {
            var p = new BlockPosition(1,1,1);
            t.SetBlock(p, Id+":trail_marker");
            t.AssertBlock(p, Id+":trail_marker");
        });
        mod.AddGameTest("injections", Injections);
        mod.AddGameTest("wand", Wand);
        mod.AddGameTest("dressing", Dressing);
        mod.AddGameTest("shield", Shield);
    }

    static JavaObject Location(JavaContext j, string id) =>
        (JavaObject)j.InvokeStatic("net.minecraft.resources.ResourceLocation","parse",
            "(Ljava/lang/String;)Lnet/minecraft/resources/ResourceLocation;",id)!;

    static JavaObject GetItem(JavaContext j, string id)
    {
        var items = (JavaObject)j.GetField(null,"net.minecraft.core.registries.BuiltInRegistries",
            "ITEM","Lnet/minecraft/core/DefaultedRegistry;")!;
        return (JavaObject)j.Invoke(items,"net.minecraft.core.Registry","get",
            "(Lnet/minecraft/resources/ResourceLocation;)Ljava/lang/Object;",Location(j,id))!;
    }

    static JavaObject MakeStack(JavaContext j, JavaObject item) =>
        j.New(Stack,"(Lnet/minecraft/world/level/ItemLike;)V",item);

    static void Injections(GameTestContext t)
    {
        var j = t.Java;
        var item = GetItem(j, Id+":glowing_marker");
        var stack = MakeStack(j,item);
        var stick = MakeStack(j,GetItem(j,"minecraft:stick"));
        int Count(JavaObject s) => (int)j.Invoke(s,Stack,"getCount","()I")!;
        void Change(string name,int n) => j.Invoke(stack,Stack,name,"(I)V",n);
        t.Assert(j.Invoke(item,Item,"isFoil","(Lnet/minecraft/world/item/ItemStack;)Z",stack) is true,"Subclass");
        t.Assert(j.Invoke(item,Item,"getDescriptionId","()Ljava/lang/String;") is "item.bridge_tutorial.glowing_marker_mixin","RETURN");
        t.Assert(j.Invoke(item,Item,"getUseDuration","(Lnet/minecraft/world/item/ItemStack;Lnet/minecraft/world/entity/LivingEntity;)I",stack,null) is 37,"HEAD");
        Change("grow",2);
        j.Invoke(stick,Stack,"grow","(I)V",2);
        t.Assert(Count(stack)==1 && Count(stick)==3,"Cancel or vanilla control");
        Change("setCount",10);
        Change("limitSize",8);
        t.Assert(Count(stack)==7,"Redirect");
        Change("shrink",2);
        t.Assert(Count(stack)==6,"ModifyArg");
        j.Invoke(stack,Stack,"consume","(ILnet/minecraft/world/entity/LivingEntity;)V",3,null);
        t.Assert(Count(stack)==5,"ModifyArgs");
        Change("setCount",99);
        t.Assert(Count(stack)==9,"ModifyVariable");
        t.Assert(j.Invoke(stack,Stack,"isStackable","()Z") is false && j.Invoke(stick,Stack,"isStackable","()Z") is true,"ModifyConstant");
        t.Assert(j.Invoke(stack,Stack,"getBarWidth","()I") is 7,"Overwrite/invoker");
        var copy=(JavaObject)j.Invoke(stack,Stack,"copyWithCount","(I)Lnet/minecraft/world/item/ItemStack;",13)!;
        t.Assert(Count(copy)==12 && Count(stack)==9,"Locals/accessors");
    }

    static void Shield(GameTestContext t)
    {
        var j=t.Java;
        var pig=j.GetField(null,Entity+"Type","PIG","Lnet/minecraft/world/entity/EntityType;");
        var sources=(JavaObject)j.Invoke(t.JavaLevel,Level,"damageSources","()Lnet/minecraft/world/damagesource/DamageSources;")!;
        var damage=j.Invoke(sources,"net.minecraft.world.damagesource.DamageSources","generic","()Lnet/minecraft/world/damagesource/DamageSource;");
        foreach(bool shield in new[]{true,false})
        {
            var mob=(JavaObject)j.Invoke(t.JavaHelper,Helper,"spawn","(Lnet/minecraft/world/entity/EntityType;III)Lnet/minecraft/world/entity/Entity;",pig,1,1,1)!;
            if(shield) j.Invoke(mob,Entity,"addTag","(Ljava/lang/String;)Z","tutorial_shield");
            float Health() => (float)j.Invoke(mob,Living,"getHealth","()F")!;
            float before=Health();
            j.Invoke(mob,Living,"hurt","(Lnet/minecraft/world/damagesource/DamageSource;F)Z",damage,3f);
            t.Assert(shield ? Health()==before : Health()<before,"Damage event");
        }
    }
}


