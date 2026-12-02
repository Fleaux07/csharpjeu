using csharpjeu.ViewsModels;

namespace csharpjeu.Views;

public partial class VeridikPage : ContentPage
{
    public VeridikPage()
    {
        InitializeComponent();
        BindingContext = new VeridikViewModel();
    }
}
