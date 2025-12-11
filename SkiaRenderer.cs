using SDL3;
using SkiaSharp;

// Reference:
// public class ClassLayout
// {
//     public MappedClass Class;
//     public float X, Y, Width, Height;
//     public SKRect ClassLabelRect;
//     public List<MethodLayout> Methods = new();

//     public Dictionary<MappedMethod, SKPoint> MethodCenters =>
//         Methods.ToDictionary(m => m.Method, m => m.Center);
// }

// public class MethodLayout
// {
//     public MappedMethod Method;
//     public SKRect Bounds;
//     public SKPoint Center;
// }

internal static class SkiaRenderer
{
    private static readonly SKPaint BoxPaint = new()
    {
        Color = SKColors.Blue,
        IsAntialias = true,
        Style = SKPaintStyle.Stroke,
        StrokeWidth = 2
    };

    private static readonly SKPaint TextPaint = new()
    {
        Color = SKColors.Blue,
        IsAntialias = true,
        Style = SKPaintStyle.Fill
    };

    public static SKFont ClassLabelFont { get; } = new() { Size = 24 };
    public static SKFont MethodLabelFont { get; } = new() { Size = 16 };

    // -------------------
    // MARK: CreateImage
    // -------------------
    public static void CreateImage(List<MappedClass> classes)
    {
        var layouts = LayoutCalculator.ComputeLayouts(classes);

        int imgWidth = (int)(layouts.Max(l => l.X + l.Width) + 40);
        int imgHeight = (int)(layouts.Max(l => l.Y + l.Height) + 40);

        var info = new SKImageInfo(imgWidth, imgHeight);
        using var surface = SKSurface.Create(info);
        var canvas = surface.Canvas;
        canvas.Clear(SKColors.White);

        DrawClasses(canvas, layouts);
        DrawEdges(canvas, layouts);

        using var image = surface.Snapshot();
        using var data = image.Encode(SKEncodedImageFormat.Png, 100);
        using var stream = File.OpenWrite("output.png");
        data.SaveTo(stream);
    }

    // -------------------
    // MARK: Drawing
    // -------------------
    private const float PADDING = 15f;
    private const float CLASS_METHOD_SPACING = 10f;
    private const float METHOD_SPACING = 16f;
    private const float CORNER_RADIUS = 8f;

    private static void DrawClasses(SKCanvas canvas, List<ClassLayout> layouts)
    {
        foreach (var layout in layouts)
        {
            // -------------------------------------------------------
            // Draw Class Name
            // -------------------------------------------------------
            float classTextX = layout.X + PADDING;
            float classTextY = layout.Y + PADDING + layout.ClassLabelRect.Height;

            canvas.DrawText(
                layout.Class.Name,
                classTextX,
                classTextY,
                ClassLabelFont,
                TextPaint
            );

            // -------------------------------------------------------
            // Draw Methods
            // -------------------------------------------------------
            float y = layout.Y + PADDING + layout.ClassLabelRect.Height;

            // Add spacing between class label and first method
            if (layout.Methods.Count > 0)
                y += CLASS_METHOD_SPACING;

            foreach (var mLayout in layout.Methods)
            {
                float methodX = layout.X + PADDING;
                float methodY = y;

                var methodRect = new SKRect(
                    methodX,
                    methodY,
                    methodX + mLayout.Bounds.Width + 10,      // padding around method box
                    methodY + mLayout.Bounds.Height + 6
                );

                SKPaint methodBox = new SKPaint
                {
                    Color = SKColors.Blue,
                    IsAntialias = true,
                    Style = SKPaintStyle.Stroke,
                    StrokeWidth = 2 + mLayout.Method.ClassWideRank
                };

                canvas.DrawRoundRect(methodRect, 4, 4, methodBox);

                // Draw method text (aligned with padding inside method box)
                canvas.DrawText(
                    mLayout.Method.Name,
                    methodX + 5,
                    methodY + mLayout.Bounds.Height + 2,
                    MethodLabelFont,
                    TextPaint
                );

                // Center point for lines / connectors
                mLayout.Center = new SKPoint(
                    methodX + (methodRect.Width / 2),
                    methodY + (methodRect.Height / 2)
                );

                // Advance Y for the next method
                y += mLayout.Bounds.Height + METHOD_SPACING;
            }

            var outerRect = new SKRect(
                layout.X,
                layout.Y,
                layout.X + layout.Width,
                layout.Y + layout.Height
            );

            canvas.DrawRoundRect(outerRect, CORNER_RADIUS, CORNER_RADIUS, BoxPaint);
        }
    }

    private static void DrawEdges(SKCanvas canvas, List<ClassLayout> layouts)
    {
        foreach (var layout in layouts)
        {
            foreach (var mLayout in layout.Methods)
            {
                var from = mLayout.Center;

                foreach (var callee in mLayout.Method.Calls)
                {
                    var targetLayout = layouts.FirstOrDefault(l => l.Class == callee.DeclaringClass);
                    if (targetLayout == null) continue;

                    var toLayout = targetLayout.Methods.FirstOrDefault(ml => ml.Method == callee);
                    if (toLayout == null) continue;

                    DrawArrow(canvas, from, toLayout.Center);
                }
            }
        }
    }

    private static void DrawArrow(SKCanvas canvas, SKPoint a, SKPoint b)
    {
        canvas.DrawLine(a, b, BoxPaint);

        var dir = new SKPoint(b.X - a.X, b.Y - a.Y);
        float len = (float)Math.Sqrt(dir.X * dir.X + dir.Y * dir.Y);
        if (len < 1) return;

        dir = new SKPoint(dir.X / len, dir.Y / len);
        var perp = new SKPoint(-dir.Y, dir.X);

        var left  = new SKPoint(b.X - dir.X * 10 + perp.X * 5, b.Y - dir.Y * 10 + perp.Y * 5);
        var right = new SKPoint(b.X - dir.X * 10 - perp.X * 5, b.Y - dir.Y * 10 - perp.Y * 5);

        using var path = new SKPath();
        path.MoveTo(b);
        path.LineTo(left);
        path.LineTo(right);
        path.Close();

        canvas.DrawPath(path, TextPaint);
    }
}
