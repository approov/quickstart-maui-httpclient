#nullable enable

using Microsoft.Maui.Controls.Shapes;

namespace ShapesApp.Shapes;

/// <summary>
/// Shows the one Shapes request: the protection meter for the configured endpoint, the stage, the result
/// card and the two buttons. The request itself lives in <see cref="ShapesRequest.Shared"/>, so it carries
/// on when this view is created again.
/// </summary>
public partial class ShapesView : ContentView, ShapesRequest.IReceiver
{
    const double StageMax = 168, StageMin = 88, StageTop = 24, StageBottom = 16, CaptionGap = 12;

    readonly ActionButton helloButton = new("Say hello", primary: false);
    readonly ActionButton shapeButton = new("Get shape", primary: true);
    readonly bool liveRegion;
    ShapesEndpoints? endpoints;
    Outcome? shown;
    CancellationTokenSource? toastTimer;

    public ShapesView()
    {
        InitializeComponent();
        actions.Add(helloButton, 0);
        actions.Add(shapeButton, 1);
        helloButton.Tapped += (_, _) => Start(hello: true);
        shapeButton.Tapped += (_, _) => Start(hello: false);
        copy.Tapped += (_, _) => CopyRequestId();

        card.HandlerChanged += (_, _) => PlatformInfo.MakeLiveRegion(card);
        liveRegion = DeviceInfo.Platform == DevicePlatform.Android;
        column.SizeChanged += (_, _) => Fit();
        stageArea.SizeChanged += (_, _) => Fit();
        stageCaption.SizeChanged += (_, _) => Fit();
        card.SizeChanged += (_, _) => Fit();

        Loaded += (_, _) => ShapesRequest.Shared.Attach(this);
        Unloaded += (_, _) => ShapesRequest.Shared.Detach(this);
    }

    /// <summary>The client and URLs from the tutorial lines in MainPage.xaml.cs.</summary>
    public ShapesEndpoints? Endpoints
    {
        get => endpoints;
        set
        {
            endpoints = value;
            ShowMeter();
            ShowIdleCaption();
        }
    }

    string ShapesPath => endpoints == null ? "/" : Outcome.PathOf(endpoints.ShapesUrl);

    void Start(bool hello)
    {
        // Taps while a request is in flight are ignored; both buttons stay enabled
        if (endpoints != null) ShapesRequest.Shared.Start(endpoints, hello);
    }

    void ShapesRequest.IReceiver.Loading(bool hello)
    {
        (hello ? helloButton : shapeButton).Busy = true;
        stage.Graphic = Graphic.Idle;
        SemanticProperties.SetDescription(stage, "No shape yet");
        var path = hello && endpoints != null ? Outcome.PathOf(endpoints.HelloUrl) : ShapesPath;
        SetCaption($"Calling {path}…");
    }

    void ShapesRequest.IReceiver.Show(Outcome outcome, bool animate)
    {
        helloButton.Busy = false;
        shapeButton.Busy = false;
        var isNew = !ReferenceEquals(outcome, shown);
        shown = outcome;
        ShowMeter();
        SetCaption(null);

        stage.Graphic = outcome.Graphic;
        SemanticProperties.SetDescription(stage, StageLabel(outcome));
        ShowCard(outcome, animate);

        if (animate && isNew) _ = Animate();
        if (isNew && animate && !liveRegion) SemanticScreenReader.Default.Announce($"{outcome.Pill}. {outcome.Title}");
    }

    /// <summary>The shape enters with scale 0.92 to 1 and a fade over 180 ms; the card fades in over 120 ms.</summary>
    async Task Animate()
    {
        var reduce = PlatformInfo.ReduceMotion;
        stage.AbortAnimation("ScaleTo");
        stage.Opacity = 0;
        stage.Scale = reduce ? 1 : 0.92;
        var cardFade = cardScroll.Opacity < 1 ? cardScroll.FadeTo(1, 120, Easing.CubicOut) : Task.CompletedTask;
        await Task.WhenAll(
            stage.FadeTo(1, 180, Easing.CubicOut),
            reduce ? Task.CompletedTask : stage.ScaleTo(1, 180, Easing.CubicOut),
            cardFade);
        stage.Opacity = 1;
        stage.Scale = 1;
    }

    void ShowCard(Outcome outcome, bool animate)
    {
        if (!cardScroll.IsVisible)
        {
            // The first card fades in; a page created again shows it at once
            cardScroll.Opacity = animate ? 0 : 1;
            cardScroll.IsVisible = true;
        }
        pillText.Text = outcome.Pill;
        var tone = outcome.Tone switch { Tone.Ok => "StatusOk", Tone.Network => "StatusNetwork", _ => "StatusError" };
        StageView.Theme(pill, Border.BackgroundProperty, tone);
        SemanticProperties.SetDescription(pill, outcome.Pill);
        code.Text = outcome.Code;
        code.IsVisible = outcome.Code != null;
        cardTitle.Text = outcome.Title;
        body.Text = outcome.Body;
        body.IsVisible = outcome.Body != null;
        hint.Text = outcome.Hint;
        hintBlock.IsVisible = outcome.Hint != null;
        requestId.Text = outcome.RequestId == null ? null : "Request " + outcome.RequestId[..Math.Min(8, outcome.RequestId.Length)];
        SemanticProperties.SetDescription(requestId, outcome.RequestId == null ? null : "Request " + outcome.RequestId);
        foot.IsVisible = outcome.RequestId != null;
        cardScroll.ScrollToAsync(0, 0, false);
        Fit();
    }

    void ShowMeter()
    {
        var path = ShapesPath;
        var level = Protection.Of(path, ShapesRequest.Shared.InstallSignature);
        meterPath.Text = $"GET {path}";
        SemanticProperties.SetDescription(meter, level.SpokenLabel(path));
        meterTrack.IsVisible = level.IsKnown;
        meterSentence.IsVisible = level.IsKnown;
        meterSentence.Text = level.Sentence;
        meterTrack.Children.Clear();
        meterTrack.Add(Segment("API key", level.ApiKey, new CornerRadius(16, 4, 16, 4)), 0);
        meterTrack.Add(Segment("Approov", level.Approov, new CornerRadius(4)), 1);
        meterTrack.Add(Segment("Signature", level.Signature, new CornerRadius(4, 16, 4, 16)), 2);
    }

    /// <summary>One segment of the meter: filled with a tick when the check is on.</summary>
    static View Segment(string text, bool on, CornerRadius corners)
    {
        var label = new Label { Text = text, FontSize = 13, LineBreakMode = LineBreakMode.NoWrap, VerticalOptions = LayoutOptions.Center };
        var content = new HorizontalStackLayout { Spacing = 5, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center };
        var segment = new Border { StrokeShape = new RoundRectangle { CornerRadius = corners }, Padding = new Thickness(6, 0), Content = content };
        if (on)
        {
            Typography.SetSemibold(label, true);
            label.SetAppThemeColor(Label.TextColorProperty, StageView.Token("OnActionPrimaryLight"), StageView.Token("OnActionPrimaryDark"));
            var tick = new Microsoft.Maui.Controls.Shapes.Path
            {
                Aspect = Stretch.None, StrokeThickness = 2.2, StrokeLineCap = PenLineCap.Round, StrokeLineJoin = PenLineJoin.Round,
                WidthRequest = 12, HeightRequest = 12, VerticalOptions = LayoutOptions.Center,
                Data = (Geometry)new PathGeometryConverter().ConvertFromInvariantString("M2 6.5 L4.8 9.2 L10 3")!,
            };
            StageView.Theme(tick, Shape.StrokeProperty, "OnActionPrimary");
            content.Add(tick);
            StageView.Theme(segment, Border.BackgroundProperty, "ActionPrimary");
            segment.StrokeThickness = 0;
        }
        else
        {
            label.SetAppThemeColor(Label.TextColorProperty, StageView.Token("InkMutedLight"), StageView.Token("InkMutedDark"));
            StageView.Theme(segment, Border.BackgroundProperty, "SurfaceSunken");
            StageView.Theme(segment, Border.StrokeProperty, "Line");
            segment.StrokeThickness = 1;
        }
        content.Add(label);
        return segment;
    }

    void ShowIdleCaption()
    {
        if (ShapesRequest.Shared.Pending == null && shown == null) SetCaption("Tap Get shape to call the API");
    }

    void SetCaption(string? text)
    {
        stageCaption.Text = text;
        stageCaption.IsVisible = text != null;
        Fit();
    }

    /// <summary>
    /// Shares the height between the stage and the card. The card may grow until the stage is down to its
    /// smallest size, then it scrolls; the stage graphic takes the room that is left, between 88 and 168.
    /// </summary>
    void Fit()
    {
        if (stageArea.Height <= 0 || actions.Y <= stageArea.Y) return;
        var captionRoom = stageCaption.IsVisible ? CaptionGap + Math.Max(stageCaption.Height, 18) : 0;
        // The room for the stage and the card together: from the top of the stage row to the action bar. (On
        // iOS the column also spans the safe area, so its height is not the room.)
        var shared = actions.Y - stageArea.Y;
        var cardMax = Math.Max(0, shared - (StageTop + StageMin + StageBottom + captionRoom));
        if (cardScroll.IsVisible && column.Width > 0)
        {
            // The card takes the height it needs, up to cardMax; beyond that it scrolls
            var needed = card.Measure(column.Width - cardScroll.Margin.HorizontalThickness, double.PositiveInfinity).Height;
            var height = Math.Min(Math.Ceiling(needed), cardMax);
            if (Math.Abs(cardScroll.HeightRequest - height) >= 1) cardScroll.HeightRequest = height;
        }

        var room = stageArea.Height - StageTop - StageBottom - captionRoom;
        stage.Size = Math.Clamp(Math.Floor(room), StageMin, StageMax);
    }

    async void CopyRequestId()
    {
        var id = shown?.RequestId;
        if (id == null) return;
        await Clipboard.Default.SetTextAsync(id);
        SemanticScreenReader.Default.Announce("Request ID copied");
        if (PlatformInfo.SystemConfirmsCopy) return;

        toastTimer?.Cancel();
        var timer = toastTimer = new CancellationTokenSource();
        toast.Opacity = 1;
        toast.IsVisible = true;
        try
        {
            await Task.Delay(2000, timer.Token);
            await toast.FadeTo(0, 200);
            toast.IsVisible = false;
        }
        catch (TaskCanceledException)
        {
        }
    }

    static string StageLabel(Outcome outcome) => outcome.Graphic switch
    {
        Graphic.Circle or Graphic.Square or Graphic.Triangle or Graphic.Rectangle => outcome.Title,
        Graphic.Hello => "Connected",
        Graphic.Rejected => "Request rejected",
        Graphic.Offline => "No response",
        _ => outcome.IsShape ? "Unknown shape" : "No shape yet",
    };
}
