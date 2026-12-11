namespace ShapesApp;

public partial class App : Application
{
	public App()
	{
		InitializeComponent();
	}

	// One window with the Shapes page; there is no navigation bar or menu
	protected override Window CreateWindow(IActivationState activationState) =>
		new Window(new MainPage()) { Title = "Shapes" };
}
