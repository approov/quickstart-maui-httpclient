#nullable enable

using Microsoft.Maui.Controls.Shapes;
using MauiPath = Microsoft.Maui.Controls.Shapes.Path;

namespace ShapesApp.Shapes;

/// <summary>
/// The stage graphic: one of the four shapes, or a state graphic. Drawn as Path geometry on the 160 by 160
/// grid of the SVGs in the design's Assets/Shapes, scaled to the size the screen gives it, in theme colours.
/// </summary>
public class StageView : Grid
{
    Graphic graphic = Graphic.Idle;
    double size = 168;

    public StageView()
    {
        WidthRequest = HeightRequest = size;
        HorizontalOptions = LayoutOptions.Center;
        VerticalOptions = LayoutOptions.Center;
        Draw();
    }

    public Graphic Graphic
    {
        get => graphic;
        set
        {
            if (graphic == value) return;
            graphic = value;
            Draw();
        }
    }

    /// <summary>Side of the graphic: 168 when there is room, down to 88 when the card is tall.</summary>
    public double Size
    {
        get => size;
        set
        {
            if (Math.Abs(size - value) < 0.5) return;
            size = value;
            WidthRequest = HeightRequest = value;
            Draw();
        }
    }

    void Draw()
    {
        Children.Clear();
        var k = size / 160;
        switch (graphic)
        {
            case Graphic.Circle:
                Add(Fill(new EllipseGeometry(new Point(80 * k, 80 * k), 72 * k, 72 * k), "ShapeCircle"));
                break;
            case Graphic.Square:
                Add(Fill(RoundRect(12, 12, 136, 136, 24, k), "ShapeSquare"));
                break;
            case Graphic.Rectangle:
                Add(Fill(RoundRect(4, 38, 152, 84, 18, k), "ShapeRectangle"));
                break;
            case Graphic.Triangle:
                var triangle = Fill(Lines(k, true, (80, 18), (148, 136), (12, 136)), "ShapeTriangle");
                Theme(triangle, Shape.StrokeProperty, "ShapeTriangle");
                triangle.StrokeThickness = 16 * k;
                triangle.StrokeLineJoin = PenLineJoin.Round;
                Add(triangle);
                break;
            case Graphic.Hello:
                Add(Stroke(new EllipseGeometry(new Point(80 * k, 80 * k), 66 * k, 66 * k), "MarkOk", 8 * k));
                Add(Stroke(Lines(k, false, (52, 82), (72, 102), (110, 62)), "MarkOk", 10 * k));
                break;
            case Graphic.Rejected:
                Add(Outline(k));
                var cross = new GeometryGroup();
                cross.Children.Add(Lines(k, false, (58, 58), (102, 102)));
                cross.Children.Add(Lines(k, false, (102, 58), (58, 102)));
                Add(Stroke(cross, "MarkError", 10 * k));
                break;
            case Graphic.Offline:
                Add(Outline(k));
                Add(Stroke(Lines(k, false, (80, 50), (80, 92)), "MarkNetwork", 10 * k));
                Add(Fill(new EllipseGeometry(new Point(80 * k, 112 * k), 6 * k, 6 * k), "MarkNetwork"));
                break;
            default:
                Add(Outline(k));
                break;
        }
    }

    /// <summary>The dashed outline: 4 wide, 12 on and 10 off.</summary>
    static MauiPath Outline(double k)
    {
        var outline = Stroke(RoundRect(12, 12, 136, 136, 24, k), "StageOutline", 4 * k);
        outline.StrokeLineCap = PenLineCap.Flat;
        outline.StrokeDashArray = new DoubleCollection { 3, 2.5 }; // in stroke widths: 12 and 10
        return outline;
    }

    static Geometry RoundRect(double x, double y, double w, double h, double r, double k) =>
        new RoundRectangleGeometry(new CornerRadius(r * k), new Rect(x * k, y * k, w * k, h * k));

    static Geometry Lines(double k, bool closed, params (double X, double Y)[] points)
    {
        var figure = new PathFigure { StartPoint = new Point(points[0].X * k, points[0].Y * k), IsClosed = closed, IsFilled = closed };
        foreach (var (x, y) in points.Skip(1)) figure.Segments.Add(new LineSegment(new Point(x * k, y * k)));
        var geometry = new PathGeometry();
        geometry.Figures.Add(figure);
        return geometry;
    }

    static MauiPath Fill(Geometry geometry, string color)
    {
        var path = new MauiPath { Data = geometry, Aspect = Stretch.None };
        Theme(path, Shape.FillProperty, color);
        return path;
    }

    static MauiPath Stroke(Geometry geometry, string color, double width)
    {
        var path = new MauiPath
        {
            Data = geometry, Aspect = Stretch.None, StrokeThickness = width,
            StrokeLineCap = PenLineCap.Round, StrokeLineJoin = PenLineJoin.Round,
        };
        Theme(path, Shape.StrokeProperty, color);
        return path;
    }

    /// <summary>A colour from Resources/Styles/Colors.xaml, for example "CanvasDark".</summary>
    internal static Color Token(string key) =>
        Application.Current!.Resources.TryGetValue(key, out var value) ? (Color)value : Colors.Magenta;

    /// <summary>Binds a brush to a colour token with AppThemeBinding, for example "ShapeCircle".</summary>
    internal static void Theme(BindableObject view, BindableProperty property, string token)
    {
        view.SetAppTheme<Brush>(property, new SolidColorBrush(Token(token + "Light")), new SolidColorBrush(Token(token + "Dark")));
    }
}
