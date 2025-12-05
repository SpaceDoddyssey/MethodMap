using System;
using System.Collections.Generic;
using System.IO;
using Mono.Cecil;
using Mono.Cecil.Cil;

class MethodCallGrapher
{
    static bool includeConstructors = false;

    //MARK: Checks
    static bool IsIgnoredAssembly(string assemblyName)
    {
        // Skip Unity engine assemblies and Unity's source-generated glue.
        if (assemblyName.StartsWith("Unity")) return true;
        if (assemblyName.Contains("SourceGenerated")) return true;
        return false;
    }

    static bool IsIgnoredClass(string fullName)
    {
        // Skip all .NET built-ins, UnityEngine types, and common utility patterns.
        if (fullName.StartsWith("System")) return true;
        if (fullName.StartsWith("UnityEngine")) return true;
        if (fullName.StartsWith("UnityEditor")) return true;
        if (fullName.StartsWith("TMPro")) return true;

        // Common noise patterns:
        if (fullName.Contains("Mathf")) return true;
        if (fullName.Contains("RuntimeHelpers")) return true;
        if (fullName.Contains("IDisposable")) return true;

        return false;
    }

    static bool IsIgnoredMethod(string methodName)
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

    static bool IsSyntheticType(string name)
    {
        // Skip Cecil's <Module> and anonymous display classes.
        if (name.StartsWith("<")) return true;
        if (name.Contains("__Anon")) return true;
        if (name.Contains("<>")) return true;   // anonymous compiler-generated types
        return false;
    }
    
    //MARK: Main
    public static void Main(string[] args)
    {
        // Point this at your compiled assembly:
        var assemblyPath = args.Length > 0 ? args[0] : "YourAssembly.dll";

        var asm = AssemblyDefinition.ReadAssembly(assemblyPath);

        var calls = new List<(string Caller, string Callee)>();
        var classes = new Dictionary<string, List<string>>();

        foreach (var type in asm.MainModule.Types)
        {
            if (!type.IsClass) continue;
            if (IsSyntheticType(type.Name)) continue;

            var className = type.FullName;
            if (!classes.ContainsKey(className))
                classes[className] = new List<string>();

            foreach (var method in type.Methods)
            {
                if (!method.HasBody) continue;
                Console.WriteLine($"Looking at {className} . {method.Name}");

                var methodName = $"{className}.{method.Name}";
                if(IsIgnoredMethod(methodName)) continue;
                classes[className].Add(methodName);

                foreach (var instr in method.Body.Instructions)
                {
                    if (instr.OpCode != OpCodes.Call &&
                        instr.OpCode != OpCodes.Callvirt)
                        continue;

                    if (instr.Operand is not MethodReference mr)
                        continue;

                    // Now it is legal to reference mr
                    var asmName = mr.DeclaringType.Module.Assembly.Name.Name;
                    if (IsIgnoredAssembly(asmName))
                        continue;

                    var calleeClass = mr.DeclaringType.FullName;
                    if (IsIgnoredClass(calleeClass))
                        continue;

                    var calleeName = $"{calleeClass}.{mr.Name}";
                    
                    calls.Add((methodName, calleeName));
                }
            }
        }

        using (var writer = new StreamWriter("methods.dot"))
        {
            writer.WriteLine("digraph G {");
            writer.WriteLine("  compound=true;");
            writer.WriteLine("  rankdir=LR;");
            writer.WriteLine("  fontsize=60;");
            writer.WriteLine("  ranksep = 0.8;");
            writer.WriteLine("  nodesep = 0.5;");
            writer.WriteLine("  fillcolor=lightblue;");
            writer.WriteLine("  node [shape=box, style=\"filled, rounded\", fontsize=30, fillcolor=lightgrey, margin=0.2];");

            // Clusters = classes
            foreach (var kvp in classes)
            {
                var className = kvp.Key;
                var clean = className.Replace('.', '_');

                writer.WriteLine($"  subgraph cluster_{clean} {{");
                writer.WriteLine($"    label=\"{className}\";");
                writer.WriteLine( "    style=\"filled, rounded\";");

                foreach (var method in kvp.Value)
                {
                    var nodeName = method.Replace('.', '_');
                    writer.WriteLine($"    \"{nodeName}\" [label=\"{method}\"];");
                }

                writer.WriteLine("  }");
            }

            // Edges
            foreach (var (caller, callee) in calls)
            {
                if(callee.Contains("0...")) continue;
                if(callee.StartsWith("Shapes.Draw")) continue;
                var a = caller.Replace('.', '_');
                var b = callee.Replace('.', '_');
                writer.WriteLine($"  \"{a}\" -> \"{b}\";");
            }

            writer.WriteLine("}");
        }

        Console.WriteLine("methods.dot generated.");
    }
}
