namespace csharpjeu.Models;

public static class InfosVeridik
{
    // Exemples du PRD : 5 infos sur 30, à vérifier avec une source fiable.
    public static List<Info> Toutes { get; } =
    [
        new Info
        {
            Texte = "Un BTS vaut 120 crédits ECTS.",
            EstVraie = true,
            Explication = "60 crédits par année d'études.",
            Categorie = "Vie étudiante",
        },
        new Info
        {
            Texte = "Une nuit blanche aide à mieux retenir ses cours.",
            EstVraie = false,
            Explication = "Le sommeil aide à consolider la mémoire.",
            Categorie = "Vie étudiante",
        },
        new Info
        {
            Texte = "Botaniquement, la banane est une baie, mais pas la fraise.",
            EstVraie = true,
            Explication = "La fraise est un faux-fruit.",
            Categorie = "Monde",
        },
        new Info
        {
            Texte = "On n'utilise que 10 % de notre cerveau.",
            EstVraie = false,
            Explication = "L'imagerie montre une activité dans l'ensemble du cerveau.",
            Categorie = "Corps humain",
        },
        new Info
        {
            Texte = "La navigation privée te rend invisible sur Internet.",
            EstVraie = false,
            Explication = "Elle évite surtout de garder l'historique sur l'appareil.",
            Categorie = "Tech et Internet",
        },
    ];
}
