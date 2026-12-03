using csharpjeu.Views;

namespace csharpjeu;

public partial class AppShell : Shell
{
    public AppShell()
    {
        InitializeComponent();
        
        Routing.RegisterRoute(nameof(MorpionPage), typeof(MorpionPage));
        Routing.RegisterRoute(nameof(LaunchpadPage), typeof(LaunchpadPage));
        Routing.RegisterRoute(nameof(WordlePage), typeof(WordlePage));
        Routing.RegisterRoute(nameof(Puissance4Page), typeof(Puissance4Page));

    }
}