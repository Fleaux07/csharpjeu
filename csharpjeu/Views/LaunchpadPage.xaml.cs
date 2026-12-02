using Plugin.Maui.Audio;

namespace csharpjeu.Views;

public partial class LaunchpadPage : ContentPage
{
    // Dossier dans Resources/Raw, nom affiché, couleur des pads
    private static readonly (string Folder, string Name, Color Color)[] Packs =
    [
        ("fallendown",    "Fallen Down",      Color.FromArgb("#C6F432")),
        ("sevenweeks",    "7 Weeks 3 Days",   Color.FromArgb("#F4D432")),
        ("heykids",       "Hey Kids",         Color.FromArgb("#32C6F4")),
        ("schoolrooftop", "School Rooftop",   Color.FromArgb("#F4328C")),
        ("numbers",       "Numbers",          Color.FromArgb("#A032F4")),
    ];

    private const int PadCount = 8;
    private static readonly Color PadIdle = Color.FromArgb("#171914");

    private readonly IAudioManager _audio = AudioManager.Current;
    private readonly Border[] _pads = new Border[PadCount];
    private readonly Button[] _packButtons = new Button[Packs.Length];
    private IAudioPlayer[] _players = [];
    private int _currentPack = -1;

    // Mode défi : le jeu joue une suite de pads, le joueur doit la refaire
    private readonly List<int> _sequence = [];
    private bool _challenge;
    private bool _playerTurn;
    private int _step;

    public LaunchpadPage()
    {
        InitializeComponent();
        BuildPackBar();
        BuildPads();
        UpdateModeButtons();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (_currentPack == -1)
            await LoadPackAsync(0);
    }

    // Un bouton par pack
    private void BuildPackBar()
    {
        for (int i = 0; i < Packs.Length; i++)
        {
            int index = i;
            var button = new Button
            {
                Text = Packs[i].Name,
                FontSize = 15,
                Padding = new Thickness(18, 10),
                CornerRadius = 20,
            };
            button.Clicked += async (_, _) =>
            {
                if (_challenge) StopChallenge("Pack changé, défi arrêté.");
                await LoadPackAsync(index);
            };
            _packButtons[i] = button;
            PackBar.Children.Add(button);
        }
    }

    // Les 8 pads de la grille
    private void BuildPads()
    {
        for (int i = 0; i < PadCount; i++)
        {
            int index = i;
            var pad = new Border
            {
                BackgroundColor = PadIdle,
                StrokeThickness = 2,
                StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 16 },
                Content = new Label
                {
                    Text = (i + 1).ToString(),
                    FontSize = 20,
                    TextColor = Color.FromArgb("#8C8D84"),
                    HorizontalOptions = LayoutOptions.Center,
                    VerticalOptions = LayoutOptions.Center,
                },
            };

            var tap = new TapGestureRecognizer();
            tap.Tapped += async (_, _) => await OnPadTappedAsync(index);
            pad.GestureRecognizers.Add(tap);

            _pads[i] = pad;
            PadGrid.Add(pad, i % 4, i / 4);
        }
    }

    // Charge les 8 sons d'un pack en mémoire
    private async Task LoadPackAsync(int packIndex)
    {
        var pack = Packs[packIndex];

        // Un lecteur par pad, créé une seule fois par pack (créer/détruire un lecteur à chaque clic bloquait l'app)
        var players = new IAudioPlayer[PadCount];
        for (int i = 0; i < PadCount; i++)
        {
            var stream = await FileSystem.OpenAppPackageFileAsync($"{pack.Folder}/pad{i + 1}.wav");
            players[i] = _audio.CreatePlayer(stream);
        }

        foreach (var old in _players)
            old.Dispose();
        _players = players;
        _currentPack = packIndex;
        PackLabel.Text = $"Pack : {pack.Name}";

        // Couleurs : bouton du pack actif + contour des pads
        for (int i = 0; i < Packs.Length; i++)
        {
            bool active = i == packIndex;
            _packButtons[i].BackgroundColor = active ? Packs[i].Color : Color.FromArgb("#171914");
            _packButtons[i].TextColor = active ? Color.FromArgb("#0E0F0C") : Color.FromArgb("#F2F1EA");
        }
        foreach (var pad in _pads)
            pad.Stroke = pack.Color;
    }

    // ---------- Mode libre / mode défi ----------

    private void OnFreeModeClicked(object sender, EventArgs e) => StopChallenge("");

    private async void OnChallengeClicked(object sender, EventArgs e)
    {
        if (_currentPack == -1) return;
        _challenge = true;
        _sequence.Clear();
        UpdateModeButtons();
        await NextRoundAsync();
    }

    private void StopChallenge(string message)
    {
        _challenge = false;
        _playerTurn = false;
        _sequence.Clear();
        ChallengeLabel.Text = message;
        UpdateModeButtons();
    }

    // Ajoute un pad au hasard et rejoue toute la suite
    private async Task NextRoundAsync()
    {
        _playerTurn = false;
        _sequence.Add(Random.Shared.Next(PadCount));
        ChallengeLabel.Text = $"Écoute… (tour {_sequence.Count})";

        await Task.Delay(700);
        foreach (int pad in _sequence)
        {
            if (!_challenge) return;
            await PlayPadAsync(pad);
            await Task.Delay(350);
        }

        _step = 0;
        _playerTurn = true;
        ChallengeLabel.Text = $"À toi ! (tour {_sequence.Count})";
    }

    private async Task OnPadTappedAsync(int index)
    {
        // Mode libre : on joue juste le son
        if (!_challenge)
        {
            await PlayPadAsync(index);
            return;
        }

        // Mode défi : on attend que le jeu ait fini de jouer la suite
        if (!_playerTurn) return;

        _ = PlayPadAsync(index);

        if (index != _sequence[_step])
        {
            int score = _sequence.Count - 1;
            StopChallenge($"Raté ! Score : {score}");
            return;
        }

        _step++;
        if (_step == _sequence.Count)
        {
            _playerTurn = false;
            ChallengeLabel.Text = "Bien joué !";
            await NextRoundAsync();
        }
    }

    private void UpdateModeButtons()
    {
        var accent = Color.FromArgb("#C6F432");
        var field = Color.FromArgb("#171914");
        var ink = Color.FromArgb("#F2F1EA");
        var ground = Color.FromArgb("#0E0F0C");

        FreeModeButton.BackgroundColor = _challenge ? field : accent;
        FreeModeButton.TextColor = _challenge ? ink : ground;
        ChallengeButton.BackgroundColor = _challenge ? accent : field;
        ChallengeButton.TextColor = _challenge ? ground : ink;
    }

    // Joue le son d'un pad + petit flash
    private async Task PlayPadAsync(int index)
    {
        if (_currentPack == -1) return;

        // On relance le son depuis le début (même s'il était déjà en train de jouer)
        var player = _players[index];
        if (player.IsPlaying)
            player.Stop();
        player.Seek(0);
        player.Play();

        var pad = _pads[index];
        pad.BackgroundColor = Packs[_currentPack].Color;
        await pad.ScaleTo(0.94, 60, Easing.CubicOut);
        await pad.ScaleTo(1, 120, Easing.CubicOut);
        pad.BackgroundColor = PadIdle;
    }
}
