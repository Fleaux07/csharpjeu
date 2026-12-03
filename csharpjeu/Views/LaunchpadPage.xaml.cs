using System.Diagnostics;
using Plugin.Maui.Audio;

namespace csharpjeu.Views;

public partial class LaunchpadPage : ContentPage
{
    // Dossier dans Resources/Raw, nom affiché, couleur, notes des touches.
    // Chaque pack = TOUTES les notes que le morceau utilise vraiment (de la plus grave à la plus aiguë),
    // chaque touche étant un vrai passage du morceau, découpé dans le son original.
    private static readonly (string Folder, string Name, Color Color, string[] Notes)[] Packs =
    [
        ("fallendown",    "Fallen Down",    Color.FromArgb("#C6F432"), ["La2", "Si2", "Do#3", "Ré3", "Mi3", "Fa#3", "Sol3", "La3", "Si3", "Do#4", "Ré4", "Mi4", "Fa#4", "Sol4", "La4", "Si4"]),
        ("sevenweeks",    "7 Weeks 3 Days", Color.FromArgb("#F4D432"), ["La3", "Si3", "Do#4", "Ré4", "Mi4", "Fa#4", "Sol4", "La4", "Si4", "Do#5", "Ré5", "Mi5", "Fa#5", "Sol5", "La5", "Si5"]),
        ("heykids",       "Hey Kids",       Color.FromArgb("#32C6F4"), ["Do#2", "Ré2", "Ré#2", "Fa#2", "Sol2", "La2", "La#2", "Do3", "Ré3", "Ré#3", "Mi3", "Fa#3", "Sol3", "La3", "La#3", "Do4"]),
        ("schoolrooftop", "School Rooftop", Color.FromArgb("#F4328C"), ["Do#2", "Ré2", "Mi2", "Fa#2", "Sol#2", "Do#3", "Ré3", "Ré#3", "Mi3", "Fa3", "Fa#3", "Sol3", "Sol#3", "La3"]),
        ("numbers",       "Numbers",        Color.FromArgb("#A032F4"), ["Do#3", "Ré3", "Fa#3", "La3", "La#3", "Si3", "Do#4", "Ré4", "Fa4", "Fa#4", "Sol#4", "La4", "La#4"]),
    ];

    private const int MaxPads = 16;
    private const int Voices = 4; // 4 lecteurs par touche : on peut spammer sans couper le son
    private int _padCount;        // nombre de touches du pack en cours

    // Touches du clavier : rangée du milieu puis rangée du bas (AZERTY), de gauche à droite
    private static readonly string[] Keys = ["Q", "S", "D", "F", "G", "H", "J", "K", "L", "M", "W", "X", "C", "V", "B", "N"];
    private static readonly Color PadIdle = Color.FromArgb("#17FFFFFF");

    private readonly IAudioManager _audio = AudioManager.Current;
    private readonly LaunchpadEffects _effects = new(MaxPads);
    private IDispatcherTimer? _effectsTimer;
    private readonly Stopwatch _frameClock = new();
    private readonly Border[] _pads = new Border[MaxPads];
    private readonly Label[] _noteLabels = new Label[MaxPads];
    private readonly Button[] _packButtons = new Button[Packs.Length];
    private IAudioPlayer[][] _players = [];
    private readonly int[] _nextVoice = new int[MaxPads];
    private readonly int[] _flashId = new int[MaxPads];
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
    private bool _recSynced;   // l'enregistrement suit la position du morceau (mp3 lancé pendant qu'on joue)

    // Mode démo : le mp3 se joue et les touches de la partition s'allument toutes seules, en rythme
    private bool _demo;
    private List<(int Pad, int Ms)> _demoNotes = [];
    private double _demoLast;
    private bool _tilesSynced; // tiles calées sur le mp3

    // Mode tiles : les notes de la partition tombent, il faut appuyer quand elles touchent la ligne
    private bool _tiles;
    private int _tilesScore, _tilesCombo, _tilesHits;

    // Morceau original (lecteur avec ralenti et boucle A-B)
    private IAudioPlayer? _song;
    private static readonly double[] Speeds = [1.0, 0.75, 0.5];
    private int _speedIndex;
    private double _loopA = -1, _loopB = -1;
    private bool _sliderDragging;

    // Mode guide : on montre la prochaine touche de la partition
    private bool _guide;
    private List<(int Pad, int Ms)> _guideNotes = [];
    private int _guideStep;

    // Fond : ciel étoilé animé
    private readonly StarfieldDrawable _sky = new();
    private bool _videoPlaying;
    private int _frame;

    public LaunchpadPage()
    {
        InitializeComponent();
        BuildPackBar();
        BuildPads();
        BuildKeyboardShortcuts();
        UpdateModeButtons();
        EffectsView.Drawable = _effects;
        StarView.Drawable = _sky;
        SkyView.Drawable = new SkyBackgroundDrawable();
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        _effectsTimer?.Stop();
        _song?.Pause();
        SongPlayButton.Text = "▶";
    }

    // ---------- Morceau original ----------

    private async void LoadSong(string folder)
    {
        _song?.Stop();
        _song?.Dispose();
        _song = null;
        _loopA = _loopB = -1;
        UpdateLoopButtons();
        SongPlayButton.Text = "▶";

        var file = await FileSystem.OpenAppPackageFileAsync($"songs/{folder}.mp3");
        var memory = new MemoryStream();
        await file.CopyToAsync(memory);
        memory.Position = 0;
        _song = _audio.CreatePlayer(memory);
        ApplySpeed();
        SongSlider.Maximum = Math.Max(1, _song.Duration);
    }

    private void OnSongPlayClicked(object sender, EventArgs e)
    {
        if (_song == null) return;
        if (_song.IsPlaying)
        {
            _song.Pause();
            SongPlayButton.Text = "▶";
        }
        else
        {
            if (_loopA >= 0 && _song.CurrentPosition < _loopA) _song.Seek(_loopA);
            _song.Play();
            SongPlayButton.Text = "⏸";
        }
    }

    private void OnSongBackClicked(object sender, EventArgs e)
    {
        if (_song == null) return;
        _song.Seek(Math.Max(0, _song.CurrentPosition - 5));
    }

    private void OnSpeedClicked(object sender, EventArgs e)
    {
        _speedIndex = (_speedIndex + 1) % Speeds.Length;
        ApplySpeed();
    }

    private void ApplySpeed()
    {
        SpeedButton.Text = $"Vitesse {Speeds[_speedIndex]}×";
        if (_song != null && _song.CanSetSpeed)
            _song.Speed = Speeds[_speedIndex];
    }

    private void OnLoopAClicked(object sender, EventArgs e)
    {
        if (_song == null) return;
        _loopA = _song.CurrentPosition;
        if (_loopB >= 0 && _loopB <= _loopA) _loopB = -1;
        UpdateLoopButtons();
    }

    private void OnLoopBClicked(object sender, EventArgs e)
    {
        if (_song == null || _loopA < 0) return;
        if (_song.CurrentPosition > _loopA + 0.3) _loopB = _song.CurrentPosition;
        UpdateLoopButtons();
    }

    private void OnLoopClearClicked(object sender, EventArgs e)
    {
        _loopA = _loopB = -1;
        UpdateLoopButtons();
    }

    private void UpdateLoopButtons()
    {
        LoopAButton.Text = _loopA >= 0 ? $"A {Format(_loopA)}" : "A";
        LoopBButton.Text = _loopB >= 0 ? $"B {Format(_loopB)}" : "B";
        var on = Color.FromArgb("#C6F432");
        var off = Color.FromArgb("#14FFFFFF");
        LoopAButton.BackgroundColor = _loopA >= 0 ? on : off;
        LoopBButton.BackgroundColor = _loopB >= 0 ? on : off;
        LoopAButton.TextColor = _loopA >= 0 ? Color.FromArgb("#0E0F0C") : Color.FromArgb("#F2F1EA");
        LoopBButton.TextColor = _loopB >= 0 ? Color.FromArgb("#0E0F0C") : Color.FromArgb("#F2F1EA");
    }

    private void OnSongSliderDragStarted(object? sender, EventArgs e) => _sliderDragging = true;

    private void OnSongSliderDragCompleted(object? sender, EventArgs e)
    {
        _sliderDragging = false;
        _song?.Seek(SongSlider.Value);
    }

    // Appelé à chaque image : position affichée + boucle A-B
    private void UpdateSong()
    {
        if (_song == null) return;
        double pos = _song.CurrentPosition;
        if (_song.IsPlaying && _loopA >= 0 && _loopB > _loopA && pos >= _loopB)
        {
            _song.Seek(_loopA);
            pos = _loopA;
        }
        if (!_song.IsPlaying && SongPlayButton.Text == "⏸" && pos >= _song.Duration - 0.1)
            SongPlayButton.Text = "▶";
        SongTimeLabel.Text = $"{Format(pos)} / {Format(_song.Duration)}";
        if (!_sliderDragging) SongSlider.Value = pos;
    }

    private static string Format(double seconds) => TimeSpan.FromSeconds(Math.Max(0, seconds)).ToString(@"m\:ss");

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
                if (_tilesSynced && _song != null) _effects.SongTime = _song.CurrentPosition;
                _sky.Update(MathF.Min(dt, 0.05f));
                _frame++;
                if (_tiles) CheckTiles();
                UpdateSong();
                UpdateDemo();
                EffectsView.Invalidate();
                if (_frame % 2 == 0) StarView.Invalidate(); // étoiles à 30 images/s, largement suffisant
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
                Style = (Style)Resources["Chip"],
            };
            button.Clicked += async (_, _) =>
            {
                if (_challenge) StopChallenge("Pack changé, défi arrêté.");
                if (_guide) StopGuide("");
                if (_tiles) StopTiles("");
                if (_recording) StopRecording();
                StopDemo("");
                await LoadPackAsync(index);
            };
            _packButtons[i] = button;
            PackBar.Children.Add(button);
        }
    }

    // Toutes les touches possibles (on n'affiche que celles du pack en cours)
    private void BuildPads()
    {
        for (int i = 0; i < MaxPads; i++)
        {
            int index = i;
            // Lettre du clavier en haut de la touche
            var keyLabel = new Label
            {
                Text = Keys[i],
                FontSize = 14,
                TextColor = Color.FromArgb("#8C8FA8"),
                HorizontalOptions = LayoutOptions.Center,
                VerticalOptions = LayoutOptions.Start,
                Margin = new Thickness(0, 16, 0, 0),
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
                StrokeThickness = 1.5,
                StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = new CornerRadius(14) },
                Content = new Grid { Children = { keyLabel, noteLabel } },
            };

            var tap = new TapGestureRecognizer();
            tap.Tapped += async (_, _) => await OnPadTappedAsync(index);
            pad.GestureRecognizers.Add(tap);

            _pads[i] = pad;
            pad.IsVisible = false;
            PadGrid.Add(pad, i, 0);
        }
    }

    // Charge les sons d'un pack en mémoire et adapte le clavier à son nombre de touches
    private async Task LoadPackAsync(int packIndex)
    {
        var pack = Packs[packIndex];
        int count = pack.Notes.Length;

        // Un lecteur par pad, créé une seule fois par pack (créer/détruire un lecteur à chaque clic bloquait l'app)
        var players = new IAudioPlayer[count][];
        for (int i = 0; i < count; i++)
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
            _packButtons[i].BackgroundColor = active ? Packs[i].Color : Color.FromArgb("#14FFFFFF");
            _packButtons[i].BorderColor = active ? Packs[i].Color : Color.FromArgb("#2EFFFFFF");
            _packButtons[i].TextColor = active ? Color.FromArgb("#0E0F0C") : Color.FromArgb("#F2F1EA");
        }
        // Clavier : autant de colonnes que de touches dans ce pack
        _padCount = count;
        PadGrid.ColumnDefinitions.Clear();
        for (int i = 0; i < count; i++)
            PadGrid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        for (int i = 0; i < MaxPads; i++)
        {
            _pads[i].IsVisible = i < count;
            if (i >= count) continue;
            _pads[i].Stroke = pack.Color.WithAlpha(0.55f);
            _noteLabels[i].Text = pack.Notes[i];
        }
        _effects.Columns = count;
        LoadSong(pack.Folder);
    }

    // Raccourcis clavier : un menu « Clavier » dans la barre de menus,
    // chaque entrée a une touche (Q S D F G H J K) qui joue le pad correspondant
    private void BuildKeyboardShortcuts()
    {
        var menu = new MenuBarItem { Text = "Clavier" };
        for (int i = 0; i < MaxPads; i++)
        {
            int index = i;
            var item = new MenuFlyoutItem { Text = $"Touche {i + 1}" };
            item.KeyboardAccelerators.Add(new KeyboardAccelerator
            {
                Key = Keys[i],
                Modifiers = KeyboardAcceleratorModifiers.None,
            });
            item.Clicked += async (_, _) =>
            {
                TypeLetter(Keys[index]);
                if (index < _padCount) await OnPadTappedAsync(index);
            };
            menu.Add(item);
        }
        // Lettres en plus (rien à voir avec la musique… ou presque)
        var more = new MenuFlyoutSubItem { Text = "Plus" };
        foreach (var letter in new[] { "R", "A", "Y" })
        {
            var item = new MenuFlyoutItem { Text = letter };
            item.KeyboardAccelerators.Add(new KeyboardAccelerator
            {
                Key = letter,
                Modifiers = KeyboardAcceleratorModifiers.None,
            });
            item.Clicked += (_, _) => TypeLetter(letter);
            more.Add(item);
        }
        menu.Add(more);

        MenuBarItems.Add(menu);
    }

    // ---------- Easter egg : R A Y A N ----------

    private const string Secret = "RAYAN";
    private string _typed = "";

    private void TypeLetter(string letter)
    {
        _typed = (_typed + letter);
        if (_typed.Length > Secret.Length) _typed = _typed[^Secret.Length..];
        if (_typed == Secret)
        {
            _typed = "";
            ShowEasterEgg();
        }
    }

    // Lance la vidéo : lecteur natif sur Mac, lecteur vidéo par défaut sur Windows
    private async void ShowEasterEgg()
    {
        _song?.Pause();
        SongPlayButton.Text = "▶";

        // on copie la vidéo de l'app vers un vrai fichier (les lecteurs ont besoin d'un chemin)
        var path = Path.Combine(FileSystem.CacheDirectory, "rayan.mp4");
        if (!File.Exists(path))
        {
            using var source = await FileSystem.OpenAppPackageFileAsync("easter/rayan.mp4");
            using var target = File.Create(path);
            await source.CopyToAsync(target);
        }

#if IOS || MACCATALYST
        // Vidéo plein écran, sans aucun contrôle (pas de barre, pas de pause) et impossible à toucher :
        // elle se ferme toute seule à la fin
        var player = new AVFoundation.AVPlayer(Foundation.NSUrl.FromFilename(path));
        var videoScreen = new AVKit.AVPlayerViewController
        {
            Player = player,
            ShowsPlaybackControls = false,
            VideoGravity = AVFoundation.AVLayerVideoGravity.ResizeAspect,
            ModalPresentationStyle = UIKit.UIModalPresentationStyle.OverFullScreen,
            ModalInPresentation = true,
        };
        videoScreen.View!.BackgroundColor = UIKit.UIColor.Black;
        videoScreen.View.UserInteractionEnabled = false;

        Foundation.NSObject? endObserver = null;
        endObserver = AVFoundation.AVPlayerItem.Notifications.ObserveDidPlayToEndTime(player.CurrentItem, (_, _) =>
        {
            endObserver?.Dispose();
            videoScreen.DismissViewController(true, () =>
            {
                player.Dispose();
                _videoPlaying = false;
            });
        });

        _videoPlaying = true;
        var current = Platform.GetCurrentUIViewController();
        current?.PresentViewController(videoScreen, true, () => player.Play());
#else
        await Launcher.Default.OpenAsync(new OpenFileRequest("Rayan", new ReadOnlyFile(path)));
#endif
    }

    // ---------- Mode libre / mode défi ----------

    private void OnFreeModeClicked(object sender, EventArgs e)
    {
        StopTiles("");
        StopGuide("");
        StopChallenge("");
        StopDemo("");
    }

    private async void OnChallengeClicked(object sender, EventArgs e)
    {
        if (_currentPack == -1) return;
        StopGuide("");
        StopTiles("");
        StopDemo("");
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
        _sequence.Add(Random.Shared.Next(_padCount));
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
        {
            // 1re note : si le morceau tourne, toute la partition sera calée sur le mp3
            if (_recNotes.Count == 0) _recSynced = _song is { IsPlaying: true };
            int ms = _recSynced && _song != null
                ? (int)(_song.CurrentPosition * 1000)
                : (int)_recClock.ElapsedMilliseconds;
            _recNotes.Add((index, ms));
        }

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
        var field = Color.FromArgb("#14FFFFFF");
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
        foreach (var b in new[] { FreeModeButton, ChallengeButton, GuideButton, TilesButton })
            b.BorderColor = b.BackgroundColor == accent ? accent : Color.FromArgb("#2EFFFFFF");
    }

    // ---------- Partition : enregistrer / écouter / mode guide ----------

    private string PartitionKey => $"partition_{Packs[_currentPack].Folder}";

    // « S|… » = partition calée sur le morceau (temps = position dans le mp3)
    private (List<(int Pad, int Ms)> Notes, bool Synced) LoadPartition()
    {
        var text = Preferences.Default.Get(PartitionKey, "");
        bool synced = text.StartsWith("S|");
        if (synced) text = text[2..];
        var notes = new List<(int Pad, int Ms)>();
        foreach (var part in text.Split(';', StringSplitOptions.RemoveEmptyEntries))
        {
            var bits = part.Split(':');
            if (bits.Length == 2 && int.TryParse(bits[0], out int pad) && int.TryParse(bits[1], out int ms) && pad < _padCount)
                notes.Add((pad, ms));
        }
        return (notes, synced);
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
        StopDemo("");
        RecordButton.Text = "■ Stop";
        ChallengeLabel.Text = "Lance le morceau ▶ et joue par-dessus, puis clique sur Stop";
    }

    private void StopRecording()
    {
        _recording = false;
        _recClock.Stop();
        RecordButton.Text = "● Enregistrer";

        if (_recNotes.Count == 0)
        {
            ChallengeLabel.Text = "Rien n'a été joué, partition non enregistrée.";
            return;
        }

        if (_recSynced)
        {
            // Calée sur le mp3 : on garde les temps du morceau et on remplace seulement le passage rejoué
            // (on peut donc enregistrer le morceau morceau par morceau, au ralenti ou en boucle A-B)
            var (old, oldSynced) = LoadPartition();
            int from = _recNotes.Min(n => n.Ms) - 150, to = _recNotes.Max(n => n.Ms) + 150;
            var merged = (oldSynced ? old.Where(n => n.Ms < from || n.Ms > to) : Enumerable.Empty<(int Pad, int Ms)>())
                .Concat(_recNotes)
                .OrderBy(n => n.Ms)
                .ToList();
            // en boucle A-B on rejoue plusieurs fois le même passage : on enlève les doublons très proches
            var clean = new List<(int Pad, int Ms)>();
            foreach (var n in merged)
                if (!clean.Any(c => c.Pad == n.Pad && Math.Abs(c.Ms - n.Ms) < 80))
                    clean.Add(n);
            Preferences.Default.Set(PartitionKey, "S|" + string.Join(";", clean.Select(n => $"{n.Pad}:{n.Ms}")));
            ChallengeLabel.Text = $"Partition calée sur le morceau : {clean.Count} notes. Clique sur Démo pour la voir.";
            return;
        }

        // Sans le morceau : on fait commencer la partition à 0 ms
        int start = _recNotes[0].Ms;
        var text = string.Join(";", _recNotes.Select(n => $"{n.Pad}:{n.Ms - start}"));
        Preferences.Default.Set(PartitionKey, text);
        ChallengeLabel.Text = $"Partition de {Packs[_currentPack].Name} enregistrée ({_recNotes.Count} notes).";
    }

    private async void OnListenClicked(object sender, EventArgs e)
    {
        if (_currentPack == -1 || _listening || _recording) return;
        var (notes, _) = LoadPartition();
        if (notes.Count == 0)
        {
            ChallengeLabel.Text = "Pas encore de partition pour ce pack : enregistre-la d'abord.";
            return;
        }

        StopGuide("");
        StopTiles("");
        StopChallenge("");
        StopDemo("");
        _listening = true;
        ChallengeLabel.Text = "Écoute de la partition…";

        int previous = notes[0].Ms;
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
        var (notes, _) = LoadPartition();
        if (notes.Count == 0)
        {
            ChallengeLabel.Text = "Pas encore de partition pour ce pack : enregistre-la d'abord.";
            return;
        }

        StopChallenge("");
        StopTiles("");
        StopDemo("");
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
        var (notes, synced) = LoadPartition();
        if (notes.Count == 0)
        {
            ChallengeLabel.Text = "Pas encore de partition pour ce pack : enregistre-la d'abord.";
            return;
        }

        StopChallenge("");
        StopGuide("");
        StopDemo("");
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
        _tilesSynced = synced && _song != null;
        if (_tilesSynced)
        {
            // le morceau se lance 2,5 s avant la 1re note : les tuiles tombent en rythme avec le mp3
            _song!.Seek(Math.Max(0, notes[0].Ms / 1000.0 - 2.5));
            _effects.SongTime = _song.CurrentPosition;
            _song.Play();
            SongPlayButton.Text = "⏸";
        }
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
        if (_tilesSynced) { _song?.Pause(); SongPlayButton.Text = "▶"; }
        _tilesSynced = false;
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
        _pads[pad].StrokeThickness = 4;
        ChallengeLabel.Text = $"Joue {Keys[pad]} ({Packs[_currentPack].Notes[pad]}) — {_guideStep + 1}/{_guideNotes.Count}";
    }

    private void ResetPadOutlines()
    {
        if (_currentPack == -1) return;
        foreach (var pad in _pads)
        {
            pad.Stroke = Packs[_currentPack].Color.WithAlpha(0.55f);
            pad.StrokeThickness = 1.5;
        }
    }

    // Joue le son d'un pad + flash, sans rien bloquer (on peut spammer)
    private Task PlayPadAsync(int index)
    {
        if (_videoPlaying || _currentPack == -1 || index >= _players.Length) return Task.CompletedTask;

        // On prend la voix suivante de cette touche : les sons se superposent au lieu de se couper
        var voice = _players[index][_nextVoice[index]];
        _nextVoice[index] = (_nextVoice[index] + 1) % Voices;
        if (voice.IsPlaying) voice.Seek(0); // déjà en cours : on la relance au début
        else voice.Play();

        LightPad(index);
        return Task.CompletedTask;
    }

    // Allume une touche + effets, sans le son (utilisé aussi par la démo)
    private void LightPad(int index)
    {
        if (_currentPack == -1 || index >= _padCount) return;
        _effects.Hit(index, Packs[_currentPack].Color);

        // Flash : la touche s'allume puis s'éteint 120 ms après le DERNIER appui
        var pad = _pads[index];
        pad.BackgroundColor = Packs[_currentPack].Color;
        int id = ++_flashId[index];
        Dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(120), () =>
        {
            if (_flashId[index] == id) pad.BackgroundColor = PadIdle;
        });
    }

    // ---------- Mode démo : le mp3 joue, les touches s'allument toutes seules ----------

    private void OnDemoClicked(object sender, EventArgs e)
    {
        if (_currentPack == -1 || _song == null) return;
        if (_demo)
        {
            StopDemo("");
            _song.Pause();
            SongPlayButton.Text = "▶";
            return;
        }

        var (notes, synced) = LoadPartition();
        if (notes.Count == 0 || !synced)
        {
            ChallengeLabel.Text = "Pour la démo : clique sur Enregistrer, lance le morceau ▶ et joue par-dessus.";
            return;
        }

        StopChallenge("");
        StopGuide("");
        StopTiles("");
        if (_recording) StopRecording();
        _demoNotes = notes;
        _song.Seek(0);
        _demoLast = 0;
        _song.Play();
        SongPlayButton.Text = "⏸";
        _demo = true;
        DemoButton.BackgroundColor = Color.FromArgb("#C6F432");
        DemoButton.BorderColor = Color.FromArgb("#C6F432");
        DemoButton.TextColor = Color.FromArgb("#0E0F0C");
        ChallengeLabel.Text = "Démo";
    }

    // Appelé à chaque image : allume les notes passées depuis l'image précédente
    private void UpdateDemo()
    {
        if (!_demo || _song == null) return;
        double pos = _song.CurrentPosition;

        // retour en arrière, boucle A-B ou saut avec la barre : on repart de là sans tout allumer d'un coup
        if (pos < _demoLast || pos - _demoLast > 0.5)
        {
            _demoLast = pos;
            return;
        }

        foreach (var (pad, ms) in _demoNotes)
        {
            double t = ms / 1000.0;
            if (t > _demoLast && t <= pos) LightPad(pad);
        }
        _demoLast = pos;

        if (!_song.IsPlaying && pos >= _song.Duration - 0.1)
            StopDemo("");
    }

    private void StopDemo(string message)
    {
        if (!_demo) return;
        _demo = false;
        DemoButton.BackgroundColor = Color.FromArgb("#14FFFFFF");
        DemoButton.BorderColor = Color.FromArgb("#2EFFFFFF");
        DemoButton.TextColor = Color.FromArgb("#F2F1EA");
        ChallengeLabel.Text = message;
    }
}
