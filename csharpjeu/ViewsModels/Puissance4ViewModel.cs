using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Input;
using csharpjeu.Models;

namespace csharpjeu.ViewModels;

public class Puissance4ViewModel : INotifyPropertyChanged
{
    const int NbLignes = 6;
    const int NbColonnes = 7;

    public ObservableCollection<CasePuissance4> Cases { get; } = new();
    public ICommand JouerColonneCommand { get; }
    public ICommand RejouerCommand { get; }

    private Joueur JoueurActuel = Joueur.Rouge;
    private bool PartieTerminee;
    private int NbCoups;

    private string _message = "";
    public string Message
    {
        get => _message;
        set { _message = value; PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Message))); }
    }

    public Puissance4ViewModel()
    {
        for (int l = 0; l < NbLignes; l++)
            for (int c = 0; c < NbColonnes; c++)
                Cases.Add(new CasePuissance4 { Ligne = l, Colonne = c });

        JouerColonneCommand = new Command<CasePuissance4>(cell => { if (cell != null) JouerColonne(cell.Colonne); });
        RejouerCommand = new Command(Rejouer);
        Rejouer();
    }

    private CasePuissance4 Case(int ligne, int colonne) => Cases[ligne * NbColonnes + colonne];

    private void JouerColonne(int colonne)
    {
        if (PartieTerminee) return;

        int ligne = TrouverLigneLibre(colonne);
        if (ligne == -1) return; // colonne pleine

        Case(ligne, colonne).Joueur = JoueurActuel;
        NbCoups++;

        if (EstGagnant(ligne, colonne))
        {
            Message = $"{JoueurActuel} gagne !";
            PartieTerminee = true;
        }
        else if (NbCoups == NbLignes * NbColonnes)
        {
            Message = "Égalité !";
            PartieTerminee = true;
        }
        else
        {
            JoueurActuel = JoueurActuel == Joueur.Rouge ? Joueur.Jaune : Joueur.Rouge;
            Message = $"Au tour de {JoueurActuel}";
        }
    }

    private int TrouverLigneLibre(int colonne)
    {
        for (int ligne = NbLignes - 1; ligne >= 0; ligne--)
            if (Case(ligne, colonne).Joueur == Joueur.Vide)
                return ligne;
        return -1;
    }

    private bool EstGagnant(int ligne, int colonne)
    {
        int[,] directions = { { 0, 1 }, { 1, 0 }, { 1, 1 }, { 1, -1 } };
        for (int d = 0; d < 4; d++)
        {
            int dl = directions[d, 0], dc = directions[d, 1];
            int total = 1 + Compter(ligne, colonne, dl, dc) + Compter(ligne, colonne, -dl, -dc);
            if (total >= 4) return true;
        }
        return false;
    }

    private int Compter(int ligne, int colonne, int dl, int dc)
    {
        int n = 0;
        int l = ligne + dl, c = colonne + dc;
        while (l >= 0 && l < NbLignes && c >= 0 && c < NbColonnes
               && Case(l, c).Joueur == JoueurActuel)
        {
            n++; l += dl; c += dc;
        }
        return n;
    }

    private void Rejouer()
    {
        foreach (var cell in Cases) cell.Joueur = Joueur.Vide;
        JoueurActuel = Joueur.Rouge;
        PartieTerminee = false;
        NbCoups = 0;
        Message = "Au tour de Rouge";
    }

    public event PropertyChangedEventHandler? PropertyChanged;
}