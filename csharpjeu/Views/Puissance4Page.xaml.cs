namespace csharpjeu.Views;

public partial class Puissance4Page : ContentPage
{
    public Puissance4Page()
    {
        InitializeComponent();
    }

    private async void goMainPage(object sender, EventArgs e)
        => await Shell.Current.GoToAsync("..");
}
