
namespace ShoppingListApp;

public partial class App : Application
{
	public App()
	{
		InitializeComponent();
		UserAppTheme = AppTheme.Light;
	}

	protected override Window CreateWindow(IActivationState? activationState)
	{
		return new Window(new AppShell())
        {
            Width = 960,
            Height = 800,
            MinimumWidth = 440,
            MinimumHeight = 520
        };
	}
}