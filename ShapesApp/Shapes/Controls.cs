#nullable enable

using Microsoft.Maui.Controls.Shapes;
using MauiPath = Microsoft.Maui.Controls.Shapes.Path;

namespace ShapesApp.Shapes;

/// <summary>
/// The 16 by 16 loading spinner: a 2 wide ring with a gap, one turn every 0.8 s. Under reduce motion it is
/// a still, closed ring at 0.6 opacity.
/// </summary>
public class Spinner : ContentView
{
    readonly MauiPath ring = new() { Aspect = Stretch.None, StrokeThickness = 2, StrokeLineCap = PenLineCap.Round };

    public Spinner()
    {
        WidthRequest = HeightRequest = 16;
        Content = ring;
        IsVisible = false;
        AutomationProperties.SetIsInAccessibleTree(this, false);
    }

    public void SetColor(Color light, Color dark) =>
        ring.SetAppTheme<Brush>(Shape.StrokeProperty, new SolidColorBrush(light), new SolidColorBrush(dark));

    public void Start()
    {
        var still = PlatformInfo.ReduceMotion;
        ring.Data = still ? new EllipseGeometry(new Point(8, 8), 7, 7) : Arc();
        Opacity = still ? 0.6 : 1;
        Rotation = 0;
        IsVisible = true;
        this.AbortAnimation("spin");
        if (!still)
        {
            new Animation(v => Rotation = v, 0, 360).Commit(this, "spin", length: 800, easing: Easing.Linear, repeat: () => IsVisible);
        }
    }

    public void Stop()
    {
        this.AbortAnimation("spin");
        IsVisible = false;
    }

    // Three quarters of the ring, like the reference spinner whose right border is transparent
    static Geometry Arc()
    {
        var figure = new PathFigure { StartPoint = new Point(8, 1), IsClosed = false, IsFilled = false };
        figure.Segments.Add(new ArcSegment(new Point(1, 8), new Size(7, 7), 0, SweepDirection.Clockwise, true));
        var geometry = new PathGeometry();
        geometry.Figures.Add(figure);
        return geometry;
    }
}

/// <summary>
/// One of the two action buttons: 52 high and fully rounded, with a spinner before the label while its
/// request is in flight. A transparent Button on top gives the platform's tap, focus and screen reader
/// behaviour; the face is drawn underneath, with a 2 wide focus ring 2 outside it.
/// </summary>
public class ActionButton : ContentView
{
    readonly Border ring = new() { StrokeThickness = 2, StrokeShape = new RoundRectangle { CornerRadius = 30 }, IsVisible = false, BackgroundColor = Colors.Transparent };
    readonly Border face = new() { Margin = 4, StrokeThickness = 1.5, StrokeShape = new RoundRectangle { CornerRadius = 26 } };
    readonly BoxView pressedShade = new() { Margin = 4, CornerRadius = 26, Color = Color.FromRgba(0, 0, 0, 0.1), IsVisible = false, InputTransparent = true };
    readonly Spinner spinner = new();
    readonly Label label = new();
    readonly Button button = new() { Text = "", Margin = 4, CornerRadius = 26, BorderWidth = 0, BackgroundColor = Colors.Transparent, Padding = 0 };

    public event EventHandler? Tapped;

    public ActionButton(string text, bool primary)
    {
        HeightRequest = 60;
        label.Text = text;
        label.Style = (Style)Application.Current!.Resources["ButtonText"];
        label.VerticalOptions = LayoutOptions.Center;
        AutomationProperties.SetIsInAccessibleTree(label, false);

        if (primary)
        {
            StageView.Theme(face, Border.BackgroundProperty, "ActionPrimary");
            StageView.Theme(face, Border.StrokeProperty, "ActionPrimary");
            label.SetAppThemeColor(Label.TextColorProperty, StageView.Token("OnActionPrimaryLight"), StageView.Token("OnActionPrimaryDark"));
            spinner.SetColor(StageView.Token("OnActionPrimaryLight"), StageView.Token("OnActionPrimaryDark"));
        }
        else
        {
            face.BackgroundColor = Colors.Transparent;
            StageView.Theme(face, Border.StrokeProperty, "LineStrong");
            label.SetAppThemeColor(Label.TextColorProperty, StageView.Token("InkLight"), StageView.Token("InkDark"));
            spinner.SetColor(StageView.Token("InkLight"), StageView.Token("InkDark"));
        }
        StageView.Theme(ring, Border.StrokeProperty, "Focus");

        face.Content = new HorizontalStackLayout
        {
            Spacing = 8,
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.Center,
            Children = { spinner, label },
        };
        spinner.VerticalOptions = LayoutOptions.Center;

        SemanticProperties.SetDescription(button, text);
        button.Clicked += (_, _) => Tapped?.Invoke(this, EventArgs.Empty);
        button.Pressed += (_, _) => Press(true);
        button.Released += (_, _) => Press(false);
        button.Focused += (_, _) => ring.IsVisible = true;
        button.Unfocused += (_, _) => ring.IsVisible = false;

        Content = new Grid { Children = { ring, face, pressedShade, button } };
    }

    /// <summary>Shows or hides the spinner before the label.</summary>
    public bool Busy
    {
        set
        {
            if (value) spinner.Start();
            else spinner.Stop();
        }
    }

    void Press(bool down)
    {
        pressedShade.IsVisible = down;
        face.Scale = down && !PlatformInfo.ReduceMotion ? 0.98 : 1;
        pressedShade.Scale = face.Scale;
    }
}

/// <summary>The 36 by 36 copy button at the foot of the card, with a 48 by 48 touch target.</summary>
public class CopyButton : ContentView
{
    public event EventHandler? Tapped;

    public CopyButton()
    {
        WidthRequest = HeightRequest = 48;
        var icon = new MauiPath { Aspect = Stretch.None, StrokeThickness = 1.8, StrokeLineJoin = PenLineJoin.Round, StrokeLineCap = PenLineCap.Round };
        var pages = new GeometryGroup();
        pages.Children.Add(new RoundRectangleGeometry(new CornerRadius(2), new Rect(5.5, 5.5, 9, 9)));
        var back = new PathFigure { StartPoint = new Point(3, 10.5), IsClosed = false, IsFilled = false };
        back.Segments.Add(new LineSegment(new Point(3, 3.5)));
        back.Segments.Add(new LineSegment(new Point(3.5, 3)));
        back.Segments.Add(new LineSegment(new Point(10.5, 3)));
        var backGeometry = new PathGeometry();
        backGeometry.Figures.Add(back);
        pages.Children.Add(backGeometry);
        icon.Data = pages;
        StageView.Theme(icon, Shape.StrokeProperty, "Ink");

        var face = new Border
        {
            WidthRequest = 36, HeightRequest = 36, StrokeThickness = 0,
            StrokeShape = new RoundRectangle { CornerRadius = 12 },
            HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center,
            Content = new Grid { WidthRequest = 16, HeightRequest = 16, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center, Children = { icon } },
        };
        StageView.Theme(face, Border.BackgroundProperty, "SurfaceSunken");

        var button = new Button { Text = "", BackgroundColor = Colors.Transparent, BorderWidth = 0, CornerRadius = 12, Padding = 0 };
        SemanticProperties.SetDescription(button, "Copy request ID");
        button.Clicked += (_, _) => Tapped?.Invoke(this, EventArgs.Empty);
        Content = new Grid { Children = { face, button } };
    }
}
