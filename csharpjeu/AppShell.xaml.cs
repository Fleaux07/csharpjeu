namespace csharpjeu;

public partial class AppShell : Shell
{
    public AppShell()
    {
        InitializeComponent();
        Routing.RegisterRoute("VeridikPage", typeof(Views.VeridikPage));
    }
}