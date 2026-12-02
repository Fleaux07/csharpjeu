using Plugin.Maui.Audio;

namespace csharpjeu.Views;

public partial class LaunchpadPage : ContentPage
{
    // Dossier dans Resources/Raw, nom affiché, couleur, notes des 8 touches (de la plus grave à la plus aiguë)
    private static readonly (string Folder, string Name, Color Color, string[] Notes)[] Packs =
    [
        ("fallendown",    "Fallen Down",    Color.FromArgb("#C6F432"), ["Do#2", "Fa#2", "La2", "Si3", "Ré#4", "Fa#4", "La4", "Fa#5"]),
        ("sevenweeks",    "7 Weeks 3 Days", Color.FromArgb("#F4D432"), ["Sol2", "Si3", "Ré4", "Mi4", "Fa#4", "Si4", "Ré5", "Fa#5"]),
        ("heykids",       "Hey Kids",       Color.FromArgb("#32C6F4"), ["Ré2", "Fa2", "La2", "Do3", "Mi3", "La#3", "Do4", "Ré4"]),
        ("schoolrooftop", "School Rooftop", Color.FromArgb("#F4328C"), ["La2", "Do3", "Ré3", "Fa3", "La3", "Do4", "La4", "Do5"]),
        ("numbers",       "Numbers",        Color.FromArgb("#A032F4"), ["La3", "La#3", "Si3", "Ré4", "Fa4", "Fa#4", "La4", "La#4"]),
    ];

    private const int PadCount = 8;

    // Touches du clavier (rangée du milieu d'un clavier AZERTY), de gauche à droite
    private static readonly string[] Keys = ["Q", "S", "D", "F", "G", "H", "J", "K"];
    private static readonly Color PadIdle = Color.FromArgb("#171914");

    private readonly IAudioManager _audio = AudioManager.Current;
    private readonly Border[] _pads = new Border[PadCount];
    private readonly Label[] _noteLabels = new Label[PadCount];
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
        BuildKeyboardShortcuts();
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
            // Lettre du clavier en haut de la touche
            var keyLabel = new Label
            {
                Text = Keys[i],
                FontSize = 14,
                TextColor = Color.FromArgb("#8C8D84"),
                HorizontalOptions = LayoutOptions.Center,
                VerticalOptions = LayoutOptions.Start,
                Margin = new Thickness(0, 20, 0, 0),
            };

            // Une touche de clavier : la note en bas
            var noteLabel = new Label
            {
                FontSize = 18,
                FontFamily = "OpenSansSemibold",
                TextColor = Color.FromArgb("#F2F1EA"),
                HorizontalOptions = LayoutOptions.Center,
                VerticalOptions = LayoutOptions.End,
                Margin = new Thickness(0, 0, 0, 24),
            };
            _noteLabels[i] = noteLabel;

            var pad = new Border
            {
                BackgroundColor = PadIdle,
                StrokeThickness = 2,
                StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = new CornerRadius(0, 0, 12, 12) },
                Content = new Grid { Children = { keyLabel, noteLabel } },
            };

            var tap = new TapGestureRecognizer();
            tap.Tapped += async (_, _) => await OnPadTappedAsync(index);
            pad.GestureRecognizers.Add(tap);

            _pads[i] = pad;
            PadGrid.Add(pad, i, 0);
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
        for (int i = 0; i < PadCount; i++)
        {
            _pads[i].Stroke = pack.Color;
            _noteLabels[i].Text = pack.Notes[i];
        }
    }

    // Raccourcis clavier : un menu « Clavier » dans la barre de menus,
    // chaque entrée a une touche (Q S D F G H J K) qui joue le pad correspondant
    private void BuildKeyboardShortcuts()
    {
        var menu = new MenuBarItem { Text = "Clavier" };
        for (int i = 0; i < PadCount; i++)
        {
            int index = i;
            var item = new MenuFlyoutItem { Text = $"Touche {i + 1}" };
            item.KeyboardAccelerators.Add(new KeyboardAccelerator
            {
                Key = Keys[i],
                Modifiers = KeyboardAcceleratorModifiers.None,
            });
            item.Clicked += async (_, _) => await OnPadTappedAsync(index);
            menu.Add(item);
        }
        MenuBarItems.Add(menu);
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
