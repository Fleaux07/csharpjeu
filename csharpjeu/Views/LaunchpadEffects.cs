namespace csharpjeu.Views;

// Effets visuels du Launchpad, façon vidéo de piano :
// ligne lumineuse au-dessus des touches, barres qui montent, étincelles, faisceaux et étoiles.
public class LaunchpadEffects : IDrawable
{
    private const float Spacing = 8;      // même écart que les touches (ColumnSpacing)
    private const float BarHeight = 46;
    private const float RiseSpeed = 260;  // px par seconde

    private record Bar(int Column, Color Color)
    {
        public float Age;
    }

    private record Spark(float X, float Y, float Vx, float Vy, float Life, Color Color)
    {
        public float X { get; set; } = X;
        public float Y { get; set; } = Y;
        public float Vy { get; set; } = Vy;
        public float Age;
    }

    // ---------- Mode tiles : notes qui tombent vers le clavier ----------
    public const float FallSpeed = 300;   // px par seconde

    public class Tile
    {
        public int Column;
        public double HitTime;   // moment (s) où la tuile touche la ligne
        public double Length;    // durée (s) -> hauteur de la tuile
        public bool Hit;
        public bool Missed;
    }

    public List<Tile> Tiles { get; } = [];
    public double SongTime { get; set; }
    public bool TilesMode { get; set; }

    private readonly List<Bar> _bars = [];
    private readonly List<Spark> _sparks = [];
    private readonly float[] _beam;               // intensité du faisceau de chaque colonne (0 à 1)
    private readonly (float X, float Y, float Phase, float Size)[] _stars;
    private int _columns;

    // Nombre de touches affichées (change avec le pack)
    public int Columns
    {
        get => _columns;
        set
        {
            _columns = Math.Clamp(value, 1, _beam.Length);
            _bars.Clear();
            Array.Clear(_beam);
        }
    }
    private float _time;
    private RectF _bounds;

    public Color GlowColor { get; set; } = Color.FromArgb("#FFB347");

    public LaunchpadEffects(int columns)
    {
        _columns = columns;
        _beam = new float[columns];
        _stars = Enumerable.Range(0, 70)
            .Select(_ => (Random.Shared.NextSingle(), Random.Shared.NextSingle() * 0.85f,
                          Random.Shared.NextSingle() * 6.28f, 0.6f + Random.Shared.NextSingle() * 1.6f))
            .ToArray();
    }

    // Appelé quand une touche est jouée
    public void Hit(int column, Color color)
    {
        _bars.Add(new Bar(column, color));
        _beam[column] = 1f;

        if (_bounds.Width <= 0) return;
        var (x, w) = ColumnX(column);
        float lineY = _bounds.Bottom - 2;
        if (_sparks.Count > 160) _sparks.RemoveRange(0, _sparks.Count - 160);
        if (_bars.Count > 40) _bars.RemoveAt(0);
        for (int i = 0; i < 12; i++)
        {
            float vx = (Random.Shared.NextSingle() - 0.5f) * 260;
            float vy = -(120 + Random.Shared.NextSingle() * 320);
            _sparks.Add(new Spark(x + w / 2 + (Random.Shared.NextSingle() - 0.5f) * w * 0.6f, lineY,
                                  vx, vy, 0.5f + Random.Shared.NextSingle() * 0.7f, color));
        }
    }

    // Avance l'animation de dt secondes
    public void Update(float dt)
    {
        _time += dt;
        if (TilesMode) SongTime += dt;
        foreach (var bar in _bars) bar.Age += dt;
        _bars.RemoveAll(b => b.Age * RiseSpeed > _bounds.Height + BarHeight + 20);

        foreach (var s in _sparks)
        {
            s.Age += dt;
            s.X += s.Vx * dt;
            s.Y += s.Vy * dt;
            s.Vy += 380 * dt; // gravité
        }
        _sparks.RemoveAll(s => s.Age > s.Life);

        for (int i = 0; i < _columns; i++)
            _beam[i] = MathF.Max(0, _beam[i] - dt * 2.2f);
    }

    private (float X, float W) ColumnX(int column)
    {
        float w = (_bounds.Width - Spacing * (_columns - 1)) / _columns;
        return (_bounds.Left + column * (w + Spacing), w);
    }

    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
        _bounds = dirtyRect;
        float lineY = dirtyRect.Bottom - 2;

        // Fond : dégradé nuit
        canvas.SetFillPaint(new LinearGradientPaint(
            [new PaintGradientStop(0, Color.FromArgb("#05060A")), new PaintGradientStop(1, Color.FromArgb("#120E08"))],
            new Point(0, 0), new Point(0, 1)), dirtyRect);
        canvas.FillRectangle(dirtyRect);

        // Étoiles qui scintillent
        foreach (var (sx, sy, phase, size) in _stars)
        {
            float a = 0.25f + 0.35f * (0.5f + 0.5f * MathF.Sin(_time * 1.7f + phase));
            canvas.FillColor = Colors.White.WithAlpha(a);
            canvas.FillCircle(dirtyRect.Left + sx * dirtyRect.Width, dirtyRect.Top + sy * dirtyRect.Height, size);
        }

        // Faisceaux de lumière au-dessus des touches jouées
        for (int i = 0; i < _columns; i++)
        {
            if (_beam[i] <= 0) continue;
            var (x, w) = ColumnX(i);
            var rect = new RectF(x, dirtyRect.Top, w, lineY - dirtyRect.Top);
            canvas.SetFillPaint(new LinearGradientPaint(
                [new PaintGradientStop(0, Colors.Transparent),
                 new PaintGradientStop(1, GlowColor.WithAlpha(0.45f * _beam[i]))],
                new Point(0, 0), new Point(0, 1)), rect);
            canvas.FillRectangle(rect);
        }

        // Tuiles qui tombent (mode tiles) : vert en haut -> orange en bas, comme sur les vidéos
        if (TilesMode)
        {
            foreach (var t in Tiles)
            {
                if (t.Hit) continue;
                var (x, w) = ColumnX(t.Column);
                float bottom = lineY - (float)((t.HitTime - SongTime) * FallSpeed);
                float height = MathF.Max(22, (float)(t.Length * FallSpeed));
                float top = bottom - height;
                if (bottom < dirtyRect.Top || top > dirtyRect.Bottom + 40) continue;

                var r = new RectF(x + w * 0.15f, top, w * 0.7f, height);
                if (t.Missed)
                {
                    canvas.FillColor = Color.FromArgb("#3A3A3A").WithAlpha(0.6f);
                    canvas.FillRoundedRectangle(r, 6);
                    continue;
                }
                canvas.FillColor = Color.FromArgb("#FF9A3D").WithAlpha(0.18f);
                canvas.FillRoundedRectangle(r.Inflate(5, 5), 10);
                canvas.SetFillPaint(new LinearGradientPaint(
                    [new PaintGradientStop(0, Color.FromArgb("#9BE15D")), new PaintGradientStop(1, Color.FromArgb("#FF8A3D"))],
                    new Point(0, 0), new Point(0, 1)), r);
                canvas.FillRoundedRectangle(r, 6);
            }
        }

        // Barres qui montent depuis la ligne, avec halo
        foreach (var bar in _bars)
        {
            var (x, w) = ColumnX(bar.Column);
            float y = lineY - BarHeight - bar.Age * RiseSpeed;
            float fade = Math.Clamp(1 - (lineY - y) / (dirtyRect.Height + 40), 0, 1);
            var r = new RectF(x + w * 0.18f, y, w * 0.64f, BarHeight);

            // halo « faux » : un rectangle plus large et transparent (bien plus rapide qu'une ombre floue)
            canvas.FillColor = bar.Color.WithAlpha(0.15f * fade);
            canvas.FillRoundedRectangle(r.Inflate(6, 6), 12);
            canvas.StrokeColor = bar.Color.WithAlpha(fade);
            canvas.StrokeSize = 3;
            canvas.DrawRoundedRectangle(r, 8);
            canvas.FillColor = bar.Color.WithAlpha(0.18f * fade);
            canvas.FillRoundedRectangle(r, 8);
        }

        // Étincelles (sans ombre floue : c'est ce qui coûtait le plus cher)
        foreach (var s in _sparks)
        {
            float a = 1 - s.Age / s.Life;
            canvas.FillColor = s.Color.WithAlpha(a * 0.5f);
            canvas.FillCircle(s.X, s.Y, 3.2f);
            canvas.FillColor = Colors.White.WithAlpha(a);
            canvas.FillCircle(s.X, s.Y, 1.4f);
        }

        // Ligne lumineuse au-dessus du clavier (elle « vibre » légèrement)
        float pulse = 0.75f + 0.25f * MathF.Sin(_time * 3);
        canvas.SetShadow(new SizeF(0, 0), 16, GlowColor.WithAlpha(pulse));
        canvas.StrokeColor = GlowColor.WithAlpha(0.95f);
        canvas.StrokeSize = 3;
        canvas.DrawLine(dirtyRect.Left, lineY, dirtyRect.Right, lineY);
        canvas.SetShadow(SizeF.Zero, 0, null);
    }
}
