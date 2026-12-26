using CSharpBridge.Sdk;

namespace Lessons;

public sealed partial class Tests
{
    const string Player = "net.minecraft.world.entity.player.Player";
    const string Pos = "net.minecraft.core.BlockPos";

    static (JavaObject player, JavaObject hand, JavaObject stack) Equip(GameTestContext t, JavaObject item)
    {
        var j=t.Java;
        var mode=j.GetField(null,"net.minecraft.world.level.GameType","SURVIVAL","Lnet/minecraft/world/level/GameType;");
        var player=(JavaObject)j.Invoke(t.JavaHelper,Helper,"makeMockPlayer",
            "(Lnet/minecraft/world/level/GameType;)Lnet/minecraft/world/entity/player/Player;",mode)!;
        var hand=(JavaObject)j.GetField(null,"net.minecraft.world.InteractionHand","MAIN_HAND","Lnet/minecraft/world/InteractionHand;")!;
        var stack=MakeStack(j,item);
        j.Invoke(player,Living,"setItemInHand","(Lnet/minecraft/world/InteractionHand;Lnet/minecraft/world/item/ItemStack;)V",hand,stack);
        return (player,hand,stack);
    }

    static void Dressing(GameTestContext t)
    {
        var j=t.Java;
        var item=GetItem(j,Id+":field_dressing");
        var (player,hand,stack)=Equip(t,item);
        j.Invoke(stack,Stack,"setCount","(I)V",3);
        j.Invoke(player,Living,"setHealth","(F)V",8f);
        for (int i=0;i<2;i++)
        {
            j.Invoke(item,Item,"use","(Lnet/minecraft/world/level/Level;Lnet/minecraft/world/entity/player/Player;Lnet/minecraft/world/InteractionHand;)Lnet/minecraft/world/InteractionResultHolder;",t.JavaLevel,player,hand);
            t.Assert(j.Invoke(player,Living,"getHealth","()F") is 12f,"Heal and cooldown");
            t.Assert(j.Invoke(stack,Stack,"getCount","()I") is 2,"Consume once");
        }
    }

    static void Wand(GameTestContext t)
    {
        var j=t.Java;
        var manager=(JavaObject)j.Invoke(t.JavaLevel,Level,"getRecipeManager","()Lnet/minecraft/world/item/crafting/RecipeManager;")!;
        var recipe=(JavaObject)j.Invoke(manager,"net.minecraft.world.item.crafting.RecipeManager","byKey",
            "(Lnet/minecraft/resources/ResourceLocation;)Ljava/util/Optional;",Location(j,Id+":survey_wand"))!;
        t.Assert(j.Invoke(recipe,"java.util.Optional","isPresent","()Z") is true,"Recipe");
        int before=Placed(t);
        var wand=GetItem(j,Id+":survey_wand");
        var (player,hand,_)=Equip(t,wand);
        var p=new BlockPosition(1,1,1);
        t.SetBlock(p,"minecraft:stone");
        t.SetBlock(p.Above(),"minecraft:air");
        var pos=j.Invoke(t.JavaHelper,Helper,"absolutePos","(Lnet/minecraft/core/BlockPos;)Lnet/minecraft/core/BlockPos;",j.New(Pos,"(III)V",1,1,1));
        var center=j.InvokeStatic("net.minecraft.world.phys.Vec3","atCenterOf","(Lnet/minecraft/core/Vec3i;)Lnet/minecraft/world/phys/Vec3;",pos);
        var up=j.GetField(null,"net.minecraft.core.Direction","UP","Lnet/minecraft/core/Direction;");
        var hit=j.New("net.minecraft.world.phys.BlockHitResult","(Lnet/minecraft/world/phys/Vec3;Lnet/minecraft/core/Direction;Lnet/minecraft/core/BlockPos;Z)V",center,up,pos,false);
        var use=j.New("net.minecraft.world.item.context.UseOnContext","(Lnet/minecraft/world/entity/player/Player;Lnet/minecraft/world/InteractionHand;Lnet/minecraft/world/phys/BlockHitResult;)V",player,hand,hit);
        j.Invoke(wand,Item,"useOn","(Lnet/minecraft/world/item/context/UseOnContext;)Lnet/minecraft/world/InteractionResult;",use);
        t.AssertBlock(p.Above(),Id+":trail_marker");
        t.Assert(Placed(t)==before+1,"World counter");
        var cooldowns=(JavaObject)j.Invoke(player,Player,"getCooldowns","()Lnet/minecraft/world/item/ItemCooldowns;")!;
        t.Assert(j.Invoke(cooldowns,"net.minecraft.world.item.ItemCooldowns","isOnCooldown","(Lnet/minecraft/world/item/Item;)Z",wand) is true,"Wand cooldown");
    }
}

