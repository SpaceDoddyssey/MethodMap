#pragma warning disable CS8618 // Non-nullable field must contain a non-null value when exiting constructor. Consider adding the 'required' modifier or declaring as nullable.
using SkiaSharp;

public class ClassLayout
{
    public MappedClass Class;
    public float X, Y, Width, Height;
    public SKRect ClassLabelRect;
    public List<MethodLayout> Methods = new();

    public Dictionary<MappedMethod, SKPoint> MethodCenters =>
        Methods.ToDictionary(m => m.Method, m => m.Center);
}

public class MethodLayout
{
    public MappedMethod Method;
    public SKRect Bounds;
    public SKPoint Center;

    public SKPoint leftCenter => Center + new SKPoint(Bounds.Left - (Bounds.Width / 2) - 6, 0);
    public SKPoint rightCenter => Center + new SKPoint(Bounds.Right - (Bounds.Width / 2) + 6, 0);
    public SKPoint topCenter => Center + new SKPoint(0, Bounds.Top);
    public SKPoint bottomCenter => Center + new SKPoint(0, Bounds.Bottom + (Bounds.Height / 2));

    public List<SKPoint> sideCenters => new List<SKPoint>
    {
        leftCenter, rightCenter, topCenter, bottomCenter
    };
}

public static class LayoutCalculator
{
    public static List<ClassLayout> ComputeLayouts(List<MappedClass> classes)
    {
        var methodRanks = ComputeMethodRanks(classes);
        var classRanks = ComputeClassRanks(classes, methodRanks);

        var layouts = MeasureClasses(classes);
        PositionClasses(layouts, classRanks);

        return layouts;
    }

    // -------------------
    // MARK: Method Ranking
    // -------------------
    private static Dictionary<MappedMethod, int> ComputeMethodRanks(List<MappedClass> classes)
    {
        var graph = new Dictionary<MappedMethod, List<MappedMethod>>();
        foreach (var cls in classes)
            foreach (var m in cls.Methods)
                graph[m] = m.Calls.ToList();

        var rank = new Dictionary<MappedMethod, int>();
        var visiting = new HashSet<MappedMethod>();

        int dfs(MappedMethod m)
        {
            if (rank.TryGetValue(m, out var r)) return r;
            if (!graph[m].Any()) return rank[m] = 0;
            if (visiting.Contains(m)) return rank[m] = 0;

            visiting.Add(m);
            int best = 0;
            foreach (var callee in graph[m])
                best = Math.Max(best, dfs(callee) + 1);
            visiting.Remove(m);

            rank[m] = best;
            return best;
        }

        foreach (var cls in classes)
            foreach (var m in cls.Methods)
                dfs(m);

        return rank;
    }

    // -------------------
    // MARK: Class Ranking
    // -------------------
    private static Dictionary<MappedClass, int> ComputeClassRanks(
        List<MappedClass> classes,
        Dictionary<MappedMethod, int> methodRanks)
    {
        var classRanks = new Dictionary<MappedClass, int>();
        foreach (var cls in classes)
            classRanks[cls] = cls.Methods.Select(m => methodRanks[m]).DefaultIfEmpty(0).Max();
        return classRanks;
    }

    // -------------------
    // MARK: Measurement
    // -------------------
    private static List<ClassLayout> MeasureClasses(List<MappedClass> classes)
    {
        var layouts = new List<ClassLayout>();

        float CLASS_METHOD_SPACING = 10f;  // space between class label and first method
        float METHOD_SPACING = 10f;        // space between methods
        float PADDING = 15f;               // outer padding for class box

        foreach (var cls in classes)
        {
            // --- Measure class label ---
            SkiaRenderer.ClassLabelFont.MeasureText(cls.Name, out var classRect);

            // --- Measure method labels ---
            var methodLayouts = new List<MethodLayout>();
            float maxWidth = classRect.Width;

            float methodAreaHeight = 0f;
            foreach (var m in cls.Methods)
            {
                SkiaRenderer.MethodLabelFont.MeasureText(m.Name, out var mRect);
                maxWidth = Math.Max(maxWidth, mRect.Width);

                methodLayouts.Add(new MethodLayout
                {
                    Method = m,
                    Bounds = mRect
                });

                // Account for the drawn box height (+6)
                methodAreaHeight += mRect.Height + 6;
            }

            // Add spacing between methods (not after last)
            if (cls.Methods.Count > 1) methodAreaHeight += METHOD_SPACING * (cls.Methods.Count - 1);

            // --- Compute final layout ---
            float totalHeight =
                PADDING
                + classRect.Height
                + (cls.Methods.Count > 0 ? CLASS_METHOD_SPACING : 0)
                + methodAreaHeight
                + PADDING;

            float totalWidth =
                PADDING * 2
                + maxWidth;

            layouts.Add(new ClassLayout
            {
                Class = cls,
                Width = totalWidth,
                Height = totalHeight,
                ClassLabelRect = classRect,
                Methods = methodLayouts
            });
        }

        return layouts;
    }

    // -------------------
    // MARK: Positioning
    // -------------------
    private static void PositionClasses(
        List<ClassLayout> classLayouts,
        Dictionary<MappedClass, int> classRanks)
    {
        var layers = classLayouts.GroupBy(l => classRanks[l.Class])
                            .OrderByDescending(g => g.Key);

        float yCursor = 20;
        int i = 0;
        int j = 0;
        foreach (var layer in layers)
        {
            Console.WriteLine("-- Writing layer " + i);
            i++;
            float xCursor = 20;
            float maxH = 0;

            foreach (var classLayout in layer)
            {
    Console.WriteLine($"---- Layout {classLayout.Class.Name} at position {xCursor}, {yCursor}");
                classLayout.X = xCursor;
                classLayout.Y = yCursor;
                xCursor += classLayout.Width + 60;
                maxH = Math.Max(maxH, classLayout.Height);
            }

            yCursor += maxH + 80;
        }
    }
}
