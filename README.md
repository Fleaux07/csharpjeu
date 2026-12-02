<div align="center">

# 🎮 csharpjeu

**Le jeu collaboratif de la promo 2SIO SLAM, codé en C# avec .NET MAUI**

🌐 **https://csharpjeu.erwanx.com/**

![.NET](https://img.shields.io/badge/.NET-10.0-512BD4?logo=dotnet&logoColor=white)
![C#](https://img.shields.io/badge/C%23-13-239120?logo=csharp&logoColor=white)
![MAUI](https://img.shields.io/badge/.NET%20MAUI-cross--platform-512BD4)
![BTS SIO](https://img.shields.io/badge/BTS%20SIO-SLAM-orange)
![PRs welcome](https://img.shields.io/badge/PRs-bienvenues-brightgreen)

</div>

---

## 📖 À propos

`csharpjeu` est un projet **collaboratif** réalisé par les étudiants de **2ᵉ année BTS SIO, option SLAM**.
L'objectif : concevoir ensemble un jeu en **C#** avec **.NET MAUI**, tout en pratiquant le travail d'équipe avec Git et GitHub (branches, pull requests, revues de code).

## 🧰 Stack technique

| Élément | Choix |
|---|---|
| Langage | C# |
| Framework | .NET 10 / .NET MAUI |
| Interface | XAML |
| Plateformes | Windows, macOS (Mac Catalyst), Android, iOS |
| Versionnage | Git + GitHub |

## 🚀 Démarrage rapide

### Prérequis

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- Le workload MAUI :
  ```powershell
  dotnet workload install maui
  ```
- Un IDE : **Visual Studio 2022+** (charge de travail « Développement .NET Multi-platform App UI »), **JetBrains Rider** ou **VS Code** avec l'extension C# Dev Kit / .NET MAUI.

### Installation

```powershell
git clone <url-du-repo>
cd csharpjeu
dotnet restore
```

### Lancer le jeu (Windows)

```powershell
dotnet build csharpjeu -t:Run -f net10.0-windows10.0.19041.0
```

> 💡 Dans Visual Studio, ouvre simplement `csharpjeu.sln`, choisis **Windows Machine** et appuie sur **F5**.

## 🗂️ Structure du projet

```
csharpjeu/
├── csharpjeu.sln           # Solution
├── global.json             # Version du SDK .NET
└── csharpjeu/
    ├── App.xaml(.cs)       # Point d'entrée de l'application
    ├── AppShell.xaml(.cs)  # Navigation
    ├── MainPage.xaml(.cs)  # Page principale
    ├── MauiProgram.cs      # Configuration MAUI
    ├── Platforms/          # Code spécifique à chaque plateforme
    └── Resources/          # Images, polices, styles, icônes
```

## 🤝 Contribuer

On travaille à plusieurs : merci de suivre ces règles pour éviter les conflits.

1. **Ne jamais pousser directement sur `main`.**
2. Mettre à jour sa copie locale :
   ```powershell
   git checkout main
   git pull
   ```
3. Créer une branche pour sa fonctionnalité :
   ```powershell
   git checkout -b feature/nom-de-la-fonctionnalite
   ```
4. Committer souvent, avec des messages clairs :
   ```powershell
   git commit -m "feat: ajout du déplacement du joueur"
   ```
5. Pousser la branche et ouvrir une **Pull Request** vers `main`.
6. Faire relire sa PR par au moins **un camarade** avant de merger.

### Conventions

- **Branches** : `feature/...`, `fix/...`, `docs/...`
- **Commits** : `feat:`, `fix:`, `docs:`, `refactor:`, `style:`
- **Code** : noms en `PascalCase` pour classes et méthodes, `camelCase` pour variables locales, `_camelCase` pour champs privés.
- Vérifier que le projet **compile** avant d'ouvrir une PR.

## 🗺️ Feuille de route

- [x] Initialisation du projet MAUI (.NET 10)
- [ ] Définir le concept et les règles du jeu
- [ ] Écran d'accueil / menu
- [ ] Boucle de jeu principale
- [ ] Gestion du score
- [ ] Sons et graphismes
- [ ] Tests et finitions

## 👥 Équipe

Projet réalisé par la promo **2SIO SLAM**.
Ajoute ton nom ici dans ta première PR 👇

| Membre | Rôle |
|---|---|
| Romain | Créateur du projet |
| Erwan | Développeur · Documentation |
| Adane | Développeur |
| Yamine | Développeur |
| Nathan | Développeur |
| Hugo | Développeur |
| Idriss | Développeur |

---

<div align="center">
Fait avec ❤️ et beaucoup de C# par les 2SIO SLAM
</div>
