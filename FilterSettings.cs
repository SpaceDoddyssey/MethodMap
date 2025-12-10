public class FilterSettings
{
    static bool includeConstructors = false;

    public static bool IsIgnoredAssembly(string assemblyName)
    {
        // Skip Unity engine assemblies and Unity's source-generated glue.
        if (assemblyName.StartsWith("Unity")) return true;
        if (assemblyName.Contains("SourceGenerated")) return true;
        return false;
    }

    public static bool IsIgnoredClass(string fullName)
    {
        // Skip all .NET built-ins, UnityEngine types, and common utility patterns.
        if (fullName.StartsWith("System")) return true;
        if (fullName.StartsWith("UnityEngine")) return true;
        if (fullName.StartsWith("UnityEditor")) return true;
        if (fullName.Contains("UnitySourceGenerated")) return true;
        if (fullName.Contains("DeviceUpdateOrder")) return true;
        if (fullName.StartsWith("TMPro")) return true;

        // Common noise patterns:
        if (fullName.Contains("Mathf")) return true;
        if (fullName.Contains("RuntimeHelpers")) return true;
        if (fullName.Contains("IDisposable")) return true;

        return false;
    }

    public static bool IsIgnoredMethod(string methodName)
    {
        if (methodName.StartsWith("<")) return true; // compiler-generated
        if (methodName.Contains("b..")) return true; // lambda/anonymous
        if (!includeConstructors && (methodName.EndsWith(".ctor") || methodName.EndsWith(".cctor"))) return true;
        if (methodName.StartsWith("UnitySourceGenerated")) return true;
        if (methodName.StartsWith("UnityEditor")) return true;
        if (methodName.StartsWith("Shapes.")) return true;
        if (methodName.StartsWith("System.")) return true;
        if (methodName.Contains("_get_") || methodName.Contains("_set_")) return true; // trivial property access
        return false;
    }

    public static bool IsSyntheticType(string name)
    {
        // Skip Cecil's <Module> and anonymous display classes.
        if (name.StartsWith("<")) return true;
        if (name.Contains("__Anon")) return true;
        if (name.Contains("<>")) return true;   // anonymous compiler-generated types
        return false;
    }
}