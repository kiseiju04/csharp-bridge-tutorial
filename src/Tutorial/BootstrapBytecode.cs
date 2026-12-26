using CSharpBridge.Sdk;

namespace BridgeTutorial;

public sealed class BootstrapBytecode : IBytecodeTransformer
{
    internal const string Target = "net.minecraft.server.Bootstrap";
    internal const string Probe = "csharpbridge$tutorialBootstrapProbe";
    private const string Tree = "org.objectweb.asm.tree.";

    public void Transform(BytecodeContext context)
    {
        var java = context.Java;
        if (context.Id == "add_bootstrap_probe")
        {
            const int publicStatic = 0x0001 | 0x0008;
            const int bipush = 16;
            const int ireturn = 172;
            var method = java.New(Tree + "MethodNode", "(ILjava/lang/String;Ljava/lang/String;Ljava/lang/String;[Ljava/lang/String;)V",
                publicStatic, Probe, "()I", null, null);
            var instructions = context.Instructions(method);
            const string addInstruction = "(Lorg/objectweb/asm/tree/AbstractInsnNode;)V";
            java.Invoke(instructions, Tree + "InsnList", "add", addInstruction,
                java.New(Tree + "IntInsnNode", "(II)V", bipush, 41));
            java.Invoke(instructions, Tree + "InsnList", "add", addInstruction,
                java.New(Tree + "InsnNode", "(I)V", ireturn));
            java.SetField(method, Tree + "MethodNode", "maxStack", "I", 1);
            var methods = (JavaObject)java.GetField(context.ClassNode, Tree + "ClassNode", "methods", "Ljava/util/List;")!;
            java.Invoke(methods, "java.util.List", "add", "(Ljava/lang/Object;)Z", method);
        }
        else if (context.Id == "update_bootstrap_probe")
        {
            var method = context.FindMethod(Probe, "()I") ?? throw new InvalidOperationException("Missing bootstrap probe method");
            var instruction = (JavaObject)java.Invoke(context.Instructions(method), Tree + "InsnList", "getFirst",
                "()Lorg/objectweb/asm/tree/AbstractInsnNode;")!;
            java.SetField(instruction, Tree + "IntInsnNode", "operand", "I", 42);
        }
    }
}

