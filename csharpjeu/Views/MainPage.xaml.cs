namespace csharpjeu.Views;

public partial class MainPage : ContentPage
{
    private static readonly (string Name, string Role)[] Team =
    [
        ("Romain", "Créateur du projet"),
        ("Erwan", "Développeur · Documentation"),
        ("Adane", "Développeur"),
        ("Yamine", "Développeur"),
        ("Nathan", "Développeur"),
        ("Hugo", "Développeur"),
        ("Idriss", "Développeur"),
    ];

    public MainPage()
    {
        InitializeComponent();

        Subtitle.Text = $"{Team.Length} développeurs de la promo 2SIO SLAM, un seul jeu en C# et .NET MAUI.";

        var ink = (Color)Resources["Ink"];
        var muted = (Color)Resources["Muted"];
        var accent = (Color)Resources["Accent"];
        var field = (Color)Resources["Field"];
        var ground = (Color)Resources["Ground"];

        foreach (var (name, role) in Team)
            Credits.Add(BuildRow(name, role, ink, muted, accent, field, ground));
    }

    private async void OnMorpionClicked(object sender, EventArgs e)
        => await Shell.Current.GoToAsync(nameof(MorpionPage));

    private async void OnLaunchpadClicked(object sender, EventArgs e)
        => await Shell.Current.GoToAsync(nameof(LaunchpadPage));

    private async void OnWordleClicked(object sender, EventArgs e)
        => await Shell.Current.GoToAsync(nameof(WordlePage));
    
    private async void onPuissance4Clicked(object sender, EventArgs e)
    => await Shell.Current.GoToAsync(nameof(Puissance4Page));
    
    // private async void goMainPage(object sender, EventArgs e)
    // => await Shell.Current.GoToAsync(nameof(MainPage));

    private static View BuildRow(string name, string role, Color ink, Color muted, Color accent, Color field, Color ground)
    {
        var nameLabel = new Label
        {
            Text = name,
            FontFamily = "OpenSansSemibold",
            FontSize = 72,
            CharacterSpacing = -2,
            TextColor = ink,
            VerticalOptions = LayoutOptions.Center,
        };
        var roleLabel = new Label
        {
            Text = role,
            FontSize = 18,
            TextColor = muted,
            VerticalOptions = LayoutOptions.Center,
            HorizontalTextAlignment = TextAlignment.End,
        };

        var row = new Grid
        {
            Padding = new Thickness(24, 12),
            BackgroundColor = ground,
            ColumnDefinitions = [new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto)],
        };
        row.Add(nameLabel, 0);
        row.Add(roleLabel, 1);

        // Survol : la ligne passe sur un aplat, le nom prend l'accent.
        var hover = new PointerGestureRecognizer();
        hover.PointerEntered += async (_, _) =>
        {
            row.BackgroundColor = field;
            nameLabel.TextColor = accent;
            roleLabel.TextColor = ink;
            await nameLabel.TranslateTo(16, 0, 160, Easing.CubicOut);
        };
        hover.PointerExited += async (_, _) =>
        {
            row.BackgroundColor = ground;
            nameLabel.TextColor = ink;
            roleLabel.TextColor = muted;
            await nameLabel.TranslateTo(0, 0, 160, Easing.CubicOut);
        };
        row.GestureRecognizers.Add(hover);

        return row;
    }
}
