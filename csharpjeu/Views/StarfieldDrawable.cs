namespace csharpjeu.Views;

// Fond animé de la page : ciel étoilé qui prend tout l'écran
// (étoiles qui scintillent et dérivent doucement, nébuleuses, étoiles filantes)
public class StarfieldDrawable : IDrawable
{
    private record struct Star(float X, float Y, float Size, float Phase, float Speed, float Depth, Color Tint);

    private class ShootingStar
    {
        public float X, Y;       // départ (0 à 1)
        public float Dx, Dy;     // direction
        public float Age, Life;
    }

    private const float ShootingSpeed = 1100; // px par seconde
    private readonly Star[] _stars;
    private readonly List<ShootingStar> _shooting = [];
    private float _time;
    private float _nextShooting = 1.5f;

    public StarfieldDrawable()
    {
        Color[] tints = [Colors.White, Color.FromArgb("#CFE0FF"), Color.FromArgb("#FFE9CC"), Color.FromArgb("#E2D4FF")];
        var r = Random.Shared;
        _stars = Enumerable.Range(0, 280).Select(_ =>
        {
            float depth = r.NextSingle() * r.NextSingle(); // beaucoup de petites étoiles lointaines, quelques proches
            return new Star(r.NextSingle(), r.NextSingle(), 0.5f + depth * 2f, r.NextSingle() * 6.28f,
                            0.6f + r.NextSingle() * 2.4f, depth, tints[r.Next(tints.Length)]);
        }).ToArray();
    }

    public void Update(float dt)
    {
        _time += dt;

        _nextShooting -= dt;
        if (_nextShooting <= 0)
        {
            _nextShooting = 2.5f + Random.Shared.NextSingle() * 5f;
            float angle = 0.3f + Random.Shared.NextSingle() * 0.4f; // vers le bas à gauche
            _shooting.Add(new ShootingStar
            {
                X = 0.35f + Random.Shared.NextSingle() * 0.65f,
                Y = Random.Shared.NextSingle() * 0.45f,
                Dx = -MathF.Cos(angle),
                Dy = MathF.Sin(angle),
                Life = 0.7f + Random.Shared.NextSingle() * 0.5f,
            });
        }
        foreach (var s in _shooting) s.Age += dt;
        _shooting.RemoveAll(s => s.Age > s.Life);
    }

    private static float Wrap(float v) => ((v % 1) + 1) % 1;

    public void Draw(ICanvas canvas, RectF rect)
    {
        // Ciel de nuit profond
        canvas.SetFillPaint(new LinearGradientPaint(
            [new PaintGradientStop(0, Color.FromArgb("#02030A")),
             new PaintGradientStop(0.55f, Color.FromArgb("#060A1C")),
             new PaintGradientStop(1, Color.FromArgb("#0E0718"))],
            new Point(0, 0), new Point(0, 1)), rect);
        canvas.FillRectangle(rect);

        // Nébuleuses : grosses taches de couleur très douces qui bougent lentement
        Nebula(canvas, rect, 0.22f + 0.03f * MathF.Sin(_time * 0.05f), 0.28f, 0.55f, Color.FromArgb("#5B3FD1"), 0.16f);
        Nebula(canvas, rect, 0.80f, 0.20f + 0.03f * MathF.Cos(_time * 0.04f), 0.45f, Color.FromArgb("#1E6FD9"), 0.13f);
        Nebula(canvas, rect, 0.60f + 0.02f * MathF.Sin(_time * 0.03f + 1), 0.75f, 0.60f, Color.FromArgb("#C2337A"), 0.09f);

        // Étoiles : les proches dérivent plus vite (effet de profondeur)
        foreach (var s in _stars)
        {
            float x = rect.Left + Wrap(s.X - _time * 0.003f * (0.2f + s.Depth)) * rect.Width;
            float y = rect.Top + s.Y * rect.Height;
            float twinkle = 0.5f + 0.5f * MathF.Sin(_time * s.Speed + s.Phase);
            float alpha = (0.25f + 0.75f * twinkle) * (0.45f + 0.55f * s.Depth);

            if (s.Size > 1.6f)
            {
                canvas.FillColor = s.Tint.WithAlpha(alpha * 0.12f);
                canvas.FillCircle(x, y, s.Size * 3.5f);
            }
            canvas.FillColor = s.Tint.WithAlpha(alpha);
            canvas.FillCircle(x, y, s.Size);
        }

        // Étoiles filantes : une traînée qui s'efface
        canvas.StrokeLineCap = LineCap.Round;
        foreach (var s in _shooting)
        {
            float t = s.Age / s.Life;
            float fade = t < 0.15f ? t / 0.15f : 1 - (t - 0.15f) / 0.85f;
            float hx = rect.Left + s.X * rect.Width + s.Dx * ShootingSpeed * s.Age;
            float hy = rect.Top + s.Y * rect.Height + s.Dy * ShootingSpeed * s.Age;
            const int segments = 8;
            const float length = 180;
            for (int i = 0; i < segments; i++)
            {
                float a = i / (float)segments, b = (i + 1) / (float)segments;
                canvas.StrokeColor = Colors.White.WithAlpha(fade * (1 - a) * 0.9f);
                canvas.StrokeSize = 2.2f * (1 - a) + 0.4f;
                canvas.DrawLine(hx - s.Dx * length * a, hy - s.Dy * length * a,
                                hx - s.Dx * length * b, hy - s.Dy * length * b);
            }
            canvas.FillColor = Colors.White.WithAlpha(fade);
            canvas.FillCircle(hx, hy, 2);
        }
    }

    // Nébuleuse : des cercles empilés, très transparents, du plus grand au plus petit
    // (un dégradé radial laissait un bord net sur Mac)
    private static void Nebula(ICanvas canvas, RectF rect, float cx, float cy, float radius, Color color, float alpha)
    {
        float r = radius * MathF.Max(rect.Width, rect.Height);
        float x = rect.Left + cx * rect.Width, y = rect.Top + cy * rect.Height;
        const int layers = 18;
        canvas.FillColor = color.WithAlpha(alpha / layers * 1.6f);
        for (int i = 0; i < layers; i++)
            canvas.FillCircle(x, y, r * (1 - i / (float)layers));
    }
}
