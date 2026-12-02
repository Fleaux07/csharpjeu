using System.Diagnostics;
using Plugin.Maui.Audio;

namespace csharpjeu.Views;

public partial class LaunchpadPage : ContentPage
{
    // Dossier dans Resources/Raw, nom affiché, couleur, notes des 10 touches.
    // Chaque touche = un VRAI passage du morceau qui joue cette note (son original),
    // rangées dans la gamme du morceau, de la plus grave à la plus aiguë.
    private static readonly (string Folder, string Name, Color Color, string[] Notes)[] Packs =
    [
        ("fallendown",    "Fallen Down",    Color.FromArgb("#C6F432"), ["Fa#2", "Sol#2", "La2", "Si2", "Do#3", "Ré3", "Mi3", "Fa#3", "Sol#3", "La3"]),
        ("sevenweeks",    "7 Weeks 3 Days", Color.FromArgb("#F4D432"), ["Si2", "Do#3", "Ré3", "Mi3", "Fa#3", "Sol3", "La3", "Si3", "Do#4", "Ré4"]),
        ("heykids",       "Hey Kids",       Color.FromArgb("#32C6F4"), ["Sol2", "La2", "La#2", "Do3", "Ré3", "Ré#3", "Fa3", "Sol3", "La3", "La#3"]),
        ("schoolrooftop", "School Rooftop", Color.FromArgb("#F4328C"), ["Do#2", "Ré#2", "Mi2", "Fa#2", "Sol#2", "La2", "Si2", "Do#3", "Ré#3", "Mi3"]),
        ("numbers",       "Numbers",        Color.FromArgb("#A032F4"), ["Fa#3", "Sol#3", "La3", "Si3", "Do#4", "Ré4", "Mi4", "Fa#4", "Sol#4", "La4"]),
    ];

    private const int PadCount = 10;
    private const int Voices = 3; // 3 lecteurs par touche : on peut spammer sans couper le son

    // Touches du clavier (rangée du milieu d'un clavier AZERTY), de gauche à droite
    private static readonly string[] Keys = ["Q", "S", "D", "F", "G", "H", "J", "K", "L", "M"];
    private static readonly Color PadIdle = Color.FromArgb("#171914");

    private readonly IAudioManager _audio = AudioManager.Current;
    private readonly LaunchpadEffects _effects = new(PadCount);
    private IDispatcherTimer? _effectsTimer;
    private readonly Stopwatch _frameClock = new();
    private readonly Border[] _pads = new Border[PadCount];
    private readonly Label[] _noteLabels = new Label[PadCount];
    private readonly Button[] _packButtons = new Button[Packs.Length];
    private IAudioPlayer[][] _players = [];
    private readonly int[] _nextVoice = new int[PadCount];
    private readonly int[] _flashId = new int[PadCount];
    private int _currentPack = -1;

    // Mode défi : le jeu joue une suite de pads, le joueur doit la refaire
    private readonly List<int> _sequence = [];
    private bool _challenge;
    private bool _playerTurn;
    private int _step;

    // Partition : enregistrée par le joueur, une par pack (pad + moment en ms)
    private bool _recording;
    private readonly Stopwatch _recClock = new();
    private readonly List<(int Pad, int Ms)> _recNotes = [];
    private bool _listening;

    // Mode tiles : les notes de la partition tombent, il faut appuyer quand elles touchent la ligne
    private bool _tiles;
    private int _tilesScore, _tilesCombo, _tilesHits;

    // Mode guide : on montre la prochaine touche de la partition
    private bool _guide;
    private List<(int Pad, int Ms)> _guideNotes = [];
    private int _guideStep;

    public LaunchpadPage()
    {
        InitializeComponent();
        BuildPackBar();
        BuildPads();
        BuildKeyboardShortcuts();
        UpdateModeButtons();
        EffectsView.Drawable = _effects;
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        _effectsTimer?.Stop();
    }

    // Boucle d'animation (~60 images par seconde)
    private void StartEffects()
    {
        if (_effectsTimer == null)
        {
            _effectsTimer = Dispatcher.CreateTimer();
            _effectsTimer.Interval = TimeSpan.FromMilliseconds(16);
            _effectsTimer.Tick += (_, _) =>
            {
                float dt = (float)_frameClock.Elapsed.TotalSeconds;
                _frameClock.Restart();
                _effects.Update(MathF.Min(dt, 0.05f));
                if (_tiles) CheckTiles();
                EffectsView.Invalidate();
            };
        }
        _frameClock.Restart();
        _effectsTimer.Start();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        StartEffects();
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
                if (_guide) StopGuide("");
                if (_tiles) StopTiles("");
                if (_recording) StopRecording();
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
        var players = new IAudioPlayer[PadCount][];
        for (int i = 0; i < PadCount; i++)
        {
            // on lit le fichier une fois, puis on crée plusieurs lecteurs depuis la mémoire
            using var file = await FileSystem.OpenAppPackageFileAsync($"{pack.Folder}/pad{i + 1}.wav");
            using var memory = new MemoryStream();
            await file.CopyToAsync(memory);
            var bytes = memory.ToArray();

            players[i] = new IAudioPlayer[Voices];
            for (int v = 0; v < Voices; v++)
                players[i][v] = _audio.CreatePlayer(new MemoryStream(bytes));
        }

        foreach (var voices in _players)
            foreach (var old in voices)
                old.Dispose();
        _players = players;
        _currentPack = packIndex;
        PackLabel.Text = $"Pack : {pack.Name}";
        _effects.GlowColor = pack.Color;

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

    private void OnFreeModeClicked(object sender, EventArgs e)
    {
        StopTiles("");
        StopGuide("");
        StopChallenge("");
    }

    private async void OnChallengeClicked(object sender, EventArgs e)
    {
        if (_currentPack == -1) return;
        StopGuide("");
        StopTiles("");
        if (_recording) StopRecording();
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
        if (_listening) return;

        if (_recording)
            _recNotes.Add((index, (int)_recClock.ElapsedMilliseconds));

        // Mode tiles : on joue le son et on juge le timing
        if (_tiles)
        {
            _ = PlayPadAsync(index);
            JudgeTile(index);
            return;
        }

        // Mode guide : il faut appuyer sur la touche indiquée
        if (_guide)
        {
            _ = PlayPadAsync(index);
            if (index != _guideNotes[_guideStep].Pad)
            {
                ChallengeLabel.Text = $"Pas celle-là ! Joue {Keys[_guideNotes[_guideStep].Pad]}";
                return;
            }
            _guideStep++;
            if (_guideStep == _guideNotes.Count)
                StopGuide("Bravo, morceau terminé ! 🎉");
            else
                HighlightNext();
            return;
        }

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

        bool free = !_challenge && !_guide && !_tiles;
        TilesButton.BackgroundColor = _tiles ? accent : field;
        TilesButton.TextColor = _tiles ? ground : ink;
        FreeModeButton.BackgroundColor = free ? accent : field;
        FreeModeButton.TextColor = free ? ground : ink;
        ChallengeButton.BackgroundColor = _challenge ? accent : field;
        ChallengeButton.TextColor = _challenge ? ground : ink;
        GuideButton.BackgroundColor = _guide ? accent : field;
        GuideButton.TextColor = _guide ? ground : ink;
    }

    // ---------- Partition : enregistrer / écouter / mode guide ----------

    private string PartitionKey => $"partition_{Packs[_currentPack].Folder}";

    private List<(int Pad, int Ms)> LoadPartition()
    {
        var text = Preferences.Default.Get(PartitionKey, "");
        var notes = new List<(int Pad, int Ms)>();
        foreach (var part in text.Split(';', StringSplitOptions.RemoveEmptyEntries))
        {
            var bits = part.Split(':');
            if (bits.Length == 2 && int.TryParse(bits[0], out int pad) && int.TryParse(bits[1], out int ms))
                notes.Add((pad, ms));
        }
        return notes;
    }

    private void OnRecordClicked(object sender, EventArgs e)
    {
        if (_currentPack == -1) return;
        if (_recording)
        {
            StopRecording();
            return;
        }

        StopGuide("");
        StopTiles("");
        StopChallenge("");
        _recNotes.Clear();
        _recClock.Restart();
        _recording = true;
        RecordButton.Text = "■ Stop";
        ChallengeLabel.Text = "Enregistrement… joue le morceau puis clique sur Stop";
    }

    private void StopRecording()
    {
        _recording = false;
        _recClock.Stop();
        RecordButton.Text = "● Enregistrer la partition";

        if (_recNotes.Count == 0)
        {
            ChallengeLabel.Text = "Rien n'a été joué, partition non enregistrée.";
            return;
        }

        // On fait commencer la partition à 0 ms
        int start = _recNotes[0].Ms;
        var text = string.Join(";", _recNotes.Select(n => $"{n.Pad}:{n.Ms - start}"));
        Preferences.Default.Set(PartitionKey, text);
        ChallengeLabel.Text = $"Partition de {Packs[_currentPack].Name} enregistrée ({_recNotes.Count} notes).";
    }

    private async void OnListenClicked(object sender, EventArgs e)
    {
        if (_currentPack == -1 || _listening || _recording) return;
        var notes = LoadPartition();
        if (notes.Count == 0)
        {
            ChallengeLabel.Text = "Pas encore de partition pour ce pack : enregistre-la d'abord.";
            return;
        }

        StopGuide("");
        StopTiles("");
        StopChallenge("");
        _listening = true;
        ChallengeLabel.Text = "Écoute de la partition…";

        int previous = 0;
        foreach (var (pad, ms) in notes)
        {
            await Task.Delay(Math.Clamp(ms - previous, 0, 2000));
            previous = ms;
            _ = PlayPadAsync(pad);
        }

        await Task.Delay(400);
        _listening = false;
        ChallengeLabel.Text = "";
    }

    private void OnGuideClicked(object sender, EventArgs e)
    {
        if (_currentPack == -1 || _listening) return;
        var notes = LoadPartition();
        if (notes.Count == 0)
        {
            ChallengeLabel.Text = "Pas encore de partition pour ce pack : enregistre-la d'abord.";
            return;
        }

        StopChallenge("");
        StopTiles("");
        if (_recording) StopRecording();
        _guideNotes = notes;
        _guideStep = 0;
        _guide = true;
        UpdateModeButtons();
        HighlightNext();
    }

    // ---------- Mode tiles (façon Piano Tiles / Synthesia) ----------

    private void OnTilesClicked(object sender, EventArgs e)
    {
        if (_currentPack == -1 || _listening) return;
        var notes = LoadPartition();
        if (notes.Count == 0)
        {
            ChallengeLabel.Text = "Pas encore de partition pour ce pack : enregistre-la d'abord.";
            return;
        }

        StopChallenge("");
        StopGuide("");
        if (_recording) StopRecording();

        // Une tuile par note ; sa hauteur dépend du temps avant la note suivante
        _effects.Tiles.Clear();
        for (int i = 0; i < notes.Count; i++)
        {
            double t = notes[i].Ms / 1000.0;
            double next = i + 1 < notes.Count ? notes[i + 1].Ms / 1000.0 : t + 0.5;
            _effects.Tiles.Add(new LaunchpadEffects.Tile
            {
                Column = notes[i].Pad,
                HitTime = t,
                Length = Math.Clamp((next - t) * 0.85, 0.08, 0.8),
            });
        }

        _tilesScore = _tilesCombo = _tilesHits = 0;
        _effects.SongTime = -2.5; // 2,5 s pour voir arriver les premières tuiles
        _effects.TilesMode = true;
        _tiles = true;
        UpdateModeButtons();
        ChallengeLabel.Text = "Prépare-toi… appuie quand la tuile touche la ligne";
    }

    // Appui sur une touche pendant le mode tiles
    private void JudgeTile(int index)
    {
        const double window = 0.2; // tolérance en secondes
        var tile = _effects.Tiles
            .Where(t => t.Column == index && !t.Hit && !t.Missed && Math.Abs(t.HitTime - _effects.SongTime) <= window)
            .OrderBy(t => Math.Abs(t.HitTime - _effects.SongTime))
            .FirstOrDefault();

        if (tile == null)
        {
            _tilesCombo = 0;
            ChallengeLabel.Text = $"Raté ! — score {_tilesScore}";
            return;
        }

        tile.Hit = true;
        _tilesHits++;
        _tilesCombo++;
        bool perfect = Math.Abs(tile.HitTime - _effects.SongTime) <= 0.08;
        _tilesScore += perfect ? 2 : 1;
        ChallengeLabel.Text = $"{(perfect ? "Parfait !" : "Bien")} — combo {_tilesCombo} — score {_tilesScore}";
    }

    // Appelé à chaque image : tuiles ratées + fin du morceau
    private void CheckTiles()
    {
        foreach (var t in _effects.Tiles)
        {
            if (!t.Hit && !t.Missed && _effects.SongTime > t.HitTime + 0.2)
            {
                t.Missed = true;
                _tilesCombo = 0;
            }
        }

        var last = _effects.Tiles.Count > 0 ? _effects.Tiles[^1].HitTime : 0;
        if (_effects.SongTime > last + 1.5)
            StopTiles($"Fini ! {_tilesHits}/{_effects.Tiles.Count} notes — score {_tilesScore}");
    }

    private void StopTiles(string message)
    {
        if (!_tiles) return;
        _tiles = false;
        _effects.TilesMode = false;
        _effects.Tiles.Clear();
        ChallengeLabel.Text = message;
        UpdateModeButtons();
    }

    private void StopGuide(string message)
    {
        if (!_guide) return;
        _guide = false;
        ResetPadOutlines();
        ChallengeLabel.Text = message;
        UpdateModeButtons();
    }

    // Met en valeur la prochaine touche à jouer
    private void HighlightNext()
    {
        ResetPadOutlines();
        int pad = _guideNotes[_guideStep].Pad;
        _pads[pad].Stroke = Color.FromArgb("#F2F1EA");
        _pads[pad].StrokeThickness = 6;
        ChallengeLabel.Text = $"Joue {Keys[pad]} ({Packs[_currentPack].Notes[pad]}) — {_guideStep + 1}/{_guideNotes.Count}";
    }

    private void ResetPadOutlines()
    {
        if (_currentPack == -1) return;
        foreach (var pad in _pads)
        {
            pad.Stroke = Packs[_currentPack].Color;
            pad.StrokeThickness = 2;
        }
    }

    // Joue le son d'un pad + flash, sans rien bloquer (on peut spammer)
    private Task PlayPadAsync(int index)
    {
        if (_currentPack == -1 || _players.Length == 0) return Task.CompletedTask;

        // On prend la voix suivante de cette touche : les sons se superposent au lieu de se couper
        var voice = _players[index][_nextVoice[index]];
        _nextVoice[index] = (_nextVoice[index] + 1) % Voices;
        if (voice.IsPlaying) voice.Seek(0); // déjà en cours : on la relance au début
        else voice.Play();

        _effects.Hit(index, Packs[_currentPack].Color);

        // Flash : la touche s'allume puis s'éteint 120 ms après le DERNIER appui
        var pad = _pads[index];
        pad.BackgroundColor = Packs[_currentPack].Color;
        int id = ++_flashId[index];
        Dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(120), () =>
        {
            if (_flashId[index] == id) pad.BackgroundColor = PadIdle;
        });
        return Task.CompletedTask;
    }
}
