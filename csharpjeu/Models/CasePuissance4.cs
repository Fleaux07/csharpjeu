using System.ComponentModel;

namespace csharpjeu.Models;

public enum Joueur { Vide, Rouge, Jaune }

public class CasePuissance4 : INotifyPropertyChanged
{
    public int Ligne { get; set; }
    public int Colonne { get; set; }

    private Joueur _joueur = Joueur.Vide;
    public Joueur Joueur
    {
        get => _joueur;
        set
        {
            _joueur = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Joueur)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Couleur)));
        }
    }

    public Color Couleur => Joueur switch
    {
        Joueur.Rouge => Colors.Red,
        Joueur.Jaune => Colors.Gold,
        _ => Colors.White
    };

    public event PropertyChangedEventHandler? PropertyChanged;
}