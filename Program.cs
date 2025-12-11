#pragma warning disable CS8618 // Non-nullable field must contain a non-null value when exiting constructor. Consider adding the 'required' modifier or declaring as nullable.
using Mono.Cecil;
using Mono.Cecil.Cil;

public class MappedClass
{
    public string Name;
    public readonly List<MappedMethod> Methods = new();
    public ushort rank;
}

public class MappedMethod
{
    public MappedClass DeclaringClass;
    public string Name;  // Simple name
    public string FullName; // Class.Method
    public readonly List<MappedMethod> Calls = new();
    public readonly List<MappedMethod> CalledBy = new();
    public ushort ClassWideRank = 0;
}

class MethodCallGrapher
{
    static Dictionary<string, MappedClass> classMap = new();
    static Dictionary<string, MappedMethod> methodMap = new();
    static List<(MappedMethod Caller, MappedMethod Callee)> edges = new();
    static List<(string Caller, string Callee)> pendingEdges = new();
    static Dictionary<(MappedMethod Caller, MappedMethod Callee), int> edgesCount = new();

    //MARK: Main
    public static void Main(string[] args)
    {
        // Point this at your compiled assembly:
        var assemblyPath = args.Length > 0 ? args[0] : "C:\\Dev\\Unity\\Misc Projects\\MagitechMaker\\Library\\ScriptAssemblies\\Assembly-CSharp.dll";

        var asm = AssemblyDefinition.ReadAssembly(assemblyPath);

        ConstructInternalMap(asm);
        WriteMarkup();

        Console.WriteLine("methods.dot generated.");

        SkiaRenderer.CreateImage([.. classMap.Values]);
    }

    //MARK: Internal Map
    private static void ConstructInternalMap(AssemblyDefinition asm)
    {
        foreach (var type in asm.MainModule.Types)
        {
            if (!type.IsClass) continue;
            if (FilterSettings.IsSyntheticType(type.Name)) continue;

            var className = type.FullName;

            // Skip classes we don't care about (e.g. Unity generated glue)
            if (FilterSettings.IsIgnoredClass(className))
                continue;

            if (!classMap.TryGetValue(className, out var classNode))
            {
                classNode = new MappedClass { Name = className };
                classMap[className] = classNode;
            }

            //MARK: -- Methods
            foreach (var method in type.Methods)
            {
                if (!method.HasBody) continue;

                var methodFullName = $"{className}.{method.Name}";
                if (FilterSettings.IsIgnoredMethod(method.Name)) continue;

                var methodNode = new MappedMethod
                {
                    DeclaringClass = classNode,
                    Name = method.Name,
                    FullName = methodFullName
                };

                classNode.Methods.Add(methodNode);
                methodMap[methodFullName] = methodNode;

                //MARK: -- Calls
                foreach (var instr in method.Body.Instructions)
                {
                    if (instr.OpCode != OpCodes.Call &&
                        instr.OpCode != OpCodes.Callvirt)
                        continue;

                    if (instr.Operand is not MethodReference methodRef) continue;

                    var asmName = methodRef.DeclaringType.Module.Assembly.Name.Name;
                    if (FilterSettings.IsIgnoredAssembly(asmName)) continue;

                    var calleeClass = methodRef.DeclaringType.FullName;
                    if (FilterSettings.IsIgnoredClass(calleeClass)) continue;

                    var calleeFullName = $"{calleeClass}.{methodRef.Name}";

                    // SAVE NAME FOR LATER RESOLUTION
                    pendingEdges.Add((methodFullName, calleeFullName));
                }
            }
        }

        //MARK: -- Callstack
        // Resolve callee nodes now that all methods exist
        foreach (var (callerName, calleeName) in pendingEdges)
        {
            if (!methodMap.TryGetValue(callerName, out var caller)) continue;
            if (!methodMap.TryGetValue(calleeName, out var callee)) continue;

            if (!caller.Calls.Contains(callee))
            {
                caller.Calls.Add(callee);
                callee.CalledBy.Add(caller);
                edges.Add((caller, callee));
            }
        }
        
        // --- ASSIGN CLASS-WIDE METHOD RANKS (longest path within each class) ---
        foreach (var classNode in classMap.Values)
        {
            var methods = classNode.Methods;

            // Build adjacency list: same-class call edges
            var sameClassCalls = new Dictionary<MappedMethod, List<MappedMethod>>();
            foreach (var m in methods)
            {
                sameClassCalls[m] = m.Calls
                    .Where(c => c.DeclaringClass == classNode)
                    .ToList();
            }

            var memo = new Dictionary<MappedMethod, int>();

            int ComputeRank(MappedMethod m, HashSet<MappedMethod> stack)
            {
                // defend against cycles
                if (stack.Contains(m))
                    return 0;

                if (memo.TryGetValue(m, out var cached))
                    return cached;

                stack.Add(m);

                int rank = 0;
                foreach (var child in sameClassCalls[m])
                    rank = Math.Max(rank, 1 + ComputeRank(child, stack));

                stack.Remove(m);
                memo[m] = rank;
                return rank;
            }

            foreach (var m in methods)
                m.ClassWideRank = (ushort)ComputeRank(m, new HashSet<MappedMethod>());
            
            //Sort methods by rank
            classNode.Methods.Sort((a, b) => b.ClassWideRank.CompareTo(a.ClassWideRank));
        }
    }
    
    //MARK: Graphviz
    private static void WriteMarkup()
    {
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
            foreach (var mc in classMap.Values)
            {
                writer.WriteLine($"subgraph cluster_{mc.Name.Replace('.', '_')} {{");
                writer.WriteLine($"  label=\"{mc.Name}\";");
                writer.WriteLine("  style=\"filled, rounded\";");

                foreach (var mm in mc.Methods)
                {
                    writer.WriteLine($"  \"{mm.FullName.Replace('.', '_')}\" [label=\"{mm.Name}\"];");
                }

                writer.WriteLine("}");
            }

            foreach (var (caller, callee) in edges)
            {
                writer.WriteLine(
                    $"\"{caller.FullName.Replace('.', '_')}\" -> \"{callee.FullName.Replace('.', '_')}\";");
            }

            writer.WriteLine("}");
        }
    }
}