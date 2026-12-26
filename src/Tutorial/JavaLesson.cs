using CSharpBridge.Sdk;

namespace BridgeTutorial;

internal static class JavaLesson
{
    // Query the runtime by descriptor, without taking a build dependency on Minecraft.
    internal static string Inspect(JavaContext java)
    {
        const string text = "java.lang.String";
        var type = java.Class(text);
        var name = java.Invoke(type, "java.lang.Class", "getName", "()Ljava/lang/String;");
        var length = java.Describe(text).First(m => m.Name == "length" && m.Descriptor == "()I");
        var reference = java.InvokeReference(null, text, "valueOf", "(I)Ljava/lang/String;", 123)!;
        var retained = java.Retain(reference);
        try
        {
            var n = java.Invoke(retained, text, length.Name, length.Descriptor);
            var order = java.GetFieldReference(null, text, "CASE_INSENSITIVE_ORDER", "Ljava/util/Comparator;")!;
            var same = java.Invoke(order, "java.util.Comparator", "compare",
                "(Ljava/lang/Object;Ljava/lang/Object;)I", "ABC", "abc");
            return $"{name}/{n}/{same}/{retained.IsRetained}";
        }
        finally
        {
            // Each Retain owns one handle. Keep it only as long as needed.
            java.Release(retained);
        }
    }
}
