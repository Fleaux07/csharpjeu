# Veridik

> Démêle le vrai du faux.

| | |
|---|---|
| **Auteur** | Erwan |
| **Projet** | `csharpjeu`, promo 2SIO SLAM |
| **Type** | Quiz vrai ou faux, 1 joueur |
| **Plateforme** | Windows (.NET 10 / .NET MAUI) |
| **Statut** | À développer |

## 1. Présentation

Veridik affiche une info surprenante. Le joueur a 5 secondes pour décider si elle est **vraie** ou **fausse**, puis il découvre l'explication.

Le jeu est accessible depuis le menu principal, à côté des autres jeux de la promo (Couleurs, Wordle, Morpion).

**Public :** les étudiants, en particulier en BTS SIO. Aucune connaissance technique n'est nécessaire.

**Objectifs**

- Faire rire et surprendre, avec des parties d'environ 2 minutes.
- Apprendre quelque chose à chaque réponse.
- Mettre en pratique C#, XAML et le modèle MVVM.

## 2. Déroulement d'une partie

1. Le joueur ouvre Veridik depuis le menu et clique sur **Jouer**.
2. Le jeu tire 10 infos au hasard parmi 30, sans doublon.
3. Une info s'affiche avec sa catégorie, un timer et les boutons **VRAI** et **FAUX**.
4. Après la réponse, ou à la fin du timer, le jeu affiche le résultat et l'explication.
5. Le joueur clique sur **Suivant**.
6. Après la 10e info, l'écran de fin affiche le score, les bonnes réponses et le titre obtenu.

## 3. Règles

| Situation | Effet |
|---|---|
| Bonne réponse | +100 points, le combo augmente de 1 |
| À partir de la 3e bonne réponse d'affilée | +50 points de bonus par bonne réponse |
| Mauvaise réponse | 0 point, le combo revient à 0 |
| Temps écoulé | Compte comme une mauvaise réponse |

Le score maximum est de **1 400 points** : 10 × 100, plus 8 bonus de 50.

| Bonnes réponses | Titre |
|---|---|
| 0 à 4 | Croit tout ce qu'il lit |
| 5 à 8 | Esprit critique |
| 9 ou 10 | Impossible à piéger |

## 4. Contenu

| Catégorie | Nombre d'infos |
|---|---|
| Vie étudiante | 10 |
| Monde | 7 |
| Corps humain | 7 |
| Tech et Internet | 6 |
| **Total** | **30** |

**Exemples**

| Info | Réponse | Explication |
|---|---|---|
| Un BTS vaut 120 crédits ECTS. | Vrai | 60 crédits par année d'études. |
| Une nuit blanche aide à mieux retenir ses cours. | Faux | Le sommeil aide à consolider la mémoire. |
| Botaniquement, la banane est une baie, mais pas la fraise. | Vrai | La fraise est un faux-fruit. |
| On n'utilise que 10 % de notre cerveau. | Faux | L'imagerie montre une activité dans l'ensemble du cerveau. |
| La navigation privée te rend invisible sur Internet. | Faux | Elle évite surtout de garder l'historique sur l'appareil. |

**Règles de rédaction**

- Chaque info est vérifiée avec une source fiable avant d'être ajoutée.
- Une info tient en une phrase, son explication aussi.
- Autant de vrai que de faux, à peu près.
- Aucune moquerie visant un élève, un professeur ou un groupe de personnes.

## 5. Fonctionnalités

**Version 1**

- [ ] Accès depuis le menu principal
- [ ] Écran d'accueil avec le bouton **Jouer**
- [ ] Tirage de 10 infos sans doublon
- [ ] Réponse VRAI / FAUX et explication
- [ ] Timer de 5 secondes
- [ ] Score et combo
- [ ] Écran de fin avec titre, **Rejouer** et **Menu**

**Plus tard, si le temps le permet**

- Meilleurs scores enregistrés avec SQLite
- Choix de la catégorie
- Sons et animations

**Hors périmètre :** multijoueur, compte utilisateur et connexion à Internet.

## 6. Conception technique

Le jeu suit les dossiers MVVM déjà présents dans le projet. Les fichiers à créer :

```text
csharpjeu/
├── Models/
│   ├── Info.cs                 # Une info du quiz
│   └── InfosVeridik.cs         # La liste des 30 infos
├── Views/
│   └── VeridikPage.xaml(.cs)   # Accueil, question et fin
└── ViewsModels/
    └── VeridikViewModel.cs     # Tirage, timer, score et combo
```

```csharp
public class Info
{
    public string Texte { get; set; } = "";
    public bool EstVraie { get; set; }
    public string Explication { get; set; } = "";
    public string Categorie { get; set; } = "";
}
```

- **Données :** une `List<Info>` dans le code, sans base de données en version 1.
- **Timer :** `IDispatcherTimer`, arrêté dès que le joueur répond ou quitte la page.
- **Navigation :** une route Shell `VeridikPage`, appelée depuis le menu.
- **Dépendances :** aucun package supplémentaire.
- **Branche :** `feature/veridik`.

## 7. Critères de validation

- [ ] Une partie comporte exactement 10 infos différentes.
- [ ] Une seule réponse est prise en compte par info, même avec un double clic.
- [ ] Le timer repart à 5 secondes à chaque nouvelle info.
- [ ] Un sans-faute donne 1 400 points.
- [ ] **Rejouer** remet le score et le combo à zéro.
- [ ] Quitter la page en pleine partie ne provoque pas d'erreur.
- [ ] Les 30 infos ont été vérifiées.

## 8. Étapes

1. Trouver et vérifier les 30 infos
2. Créer la classe `Info` et la liste
3. Créer la page avec les boutons VRAI / FAUX
4. Vérifier la réponse et afficher l'explication
5. Ajouter le score, le combo et le timer
6. Créer l'écran de fin
7. Ajouter le bouton dans le menu principal, avec Yamine
8. Tester, corriger et rédiger la documentation
