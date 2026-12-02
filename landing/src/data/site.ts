export const REPO = 'https://github.com/Fleaux07/csharpjeu'

export const equipe = [
  { nom: 'Romain Boucourt', role: 'Créateur du projet' },
  { nom: 'Erwan Sagnardon', role: 'Développeur, documentation' },
  { nom: 'Adane Hamichi', role: 'Développeur' },
  { nom: 'Yamine Amara', role: 'Développeur' },
  { nom: 'Nathan Poret', role: 'Développeur' },
  { nom: 'Hugo Canu', role: 'Développeur' },
  { nom: 'Idriss Badad', role: 'Développeur' },
]

// Les cinq exemples du PRD (docs/veridik/PRD.md).
export const infos = [
  {
    texte: 'Une nuit blanche aide à mieux retenir ses cours.',
    vraie: false,
    explication: 'Le sommeil aide à consolider la mémoire.',
    image: { src: '/media/dormeur.webp', w: 1200, h: 1348, alt: 'Peinture d’un étudiant endormi derrière une pile de livres', fond: 'photo' },
  },
  {
    texte: 'On n’utilise que 10 % de notre cerveau.',
    vraie: false,
    explication: 'L’imagerie montre une activité dans l’ensemble du cerveau.',
    image: { src: '/media/cerveau.webp', w: 820, h: 900, alt: 'Gravure anatomique d’un cerveau humain', fond: 'papier' },
  },
  {
    texte: 'Botaniquement, la banane est une baie, mais pas la fraise.',
    vraie: true,
    explication: 'La fraise est un faux-fruit.',
    image: { src: '/media/banane.webp', w: 800, h: 1500, alt: 'Planche botanique d’une banane', fond: 'accent' },
  },
  {
    texte: 'Un BTS vaut 120 crédits ECTS.',
    vraie: true,
    explication: '60 crédits par année d’études.',
    image: { src: '/media/etudiante.webp', w: 1200, h: 1457, alt: 'Portrait peint d’une étudiante appuyée sur son carton à dessin', fond: 'photo' },
  },
  {
    texte: 'La navigation privée te rend invisible sur Internet.',
    vraie: false,
    explication: 'Elle évite surtout de garder l’historique sur l’appareil.',
    image: { src: '/media/masque.webp', w: 1100, h: 1455, alt: 'Masque de théâtre nô japonais', fond: 'photo' },
  },
] as const

export const etapes = [
  {
    nom: 'Branche',
    texte: 'Chaque fonctionnalité part d’une copie à jour de main et vit dans sa propre branche.',
    code: 'git checkout main\ngit pull\ngit checkout -b feature/veridik',
  },
  {
    nom: 'Commit',
    texte: 'On committe souvent, avec un préfixe qui dit ce qui change : feat, fix, docs, refactor ou style.',
    code: 'git commit -m "docs: ajout du PRD de Veridik"',
  },
  {
    nom: 'Pull request',
    texte: 'Le projet doit compiler avant d’ouvrir la pull request vers main.',
    code: 'dotnet build csharpjeu\ngit push -u origin feature/veridik',
  },
  {
    nom: 'Relecture',
    texte: 'Au moins un camarade relit le code. Personne ne pousse directement sur main.',
    code: 'git fetch\ngit checkout feature/veridik',
  },
  {
    nom: 'Jeu',
    texte: 'Une fois mergé, le code est dans le jeu de tout le monde. Il suffit de le lancer.',
    code: 'git pull\ndotnet build csharpjeu -t:Run -f net10.0-windows10.0.19041.0',
  },
]

export const credits = [
  { titre: 'Banane, planche botanique', auteur: 'May Rivers, 1894', licence: 'domaine public', url: 'https://commons.wikimedia.org/wiki/File:Vintage_illustrations_by_Miss_May_Rivers_digitally_enhanced_by_rawpixel_11.jpg' },
  { titre: 'The entire human brain and cerebellum', auteur: 'Vésale, Wellcome Collection', licence: 'CC BY 4.0', lic: 'https://creativecommons.org/licenses/by/4.0/', url: 'https://commons.wikimedia.org/wiki/File:The_entire_human_brain_and_cerebellum,_by_Vesalius._Wellcome_L0003677.jpg' },
  { titre: 'The Sleeping Student', auteur: 'Constantyn Verhout, 1663', licence: 'domaine public', url: 'https://commons.wikimedia.org/wiki/File:The_Sleeping_Student_(Constantin_Verhout)_-_Nationalmuseum_-_17680.tif' },
  { titre: 'The Student', auteur: 'Thomas Sully, 1839, The Met', licence: 'CC0', url: 'https://www.metmuseum.org/art/collection/search/12707' },
  { titre: 'Noh Mask: Kojo', auteur: 'Japon, XIXe siècle, The Met', licence: 'CC0', url: 'https://www.metmuseum.org/art/collection/search/45140' },
  { titre: 'Cercle chromatique d’après Chevreul', auteur: 'Wellcome Collection', licence: 'CC BY 4.0', lic: 'https://creativecommons.org/licenses/by/4.0/', url: 'https://commons.wikimedia.org/wiki/File:Optics;_a_colour-circle,_after_M._E._Chevreul._Coloured_proc_Wellcome_V0025376.jpg' },
  { titre: 'Metal movable type', auteur: 'Willi Heidelbach', licence: 'CC BY 2.5', lic: 'https://creativecommons.org/licenses/by/2.5/', url: 'https://commons.wikimedia.org/wiki/File:Metal_movable_type.jpg' },
  { titre: 'Wooden tic-tac-toe board', auteur: 'Hiral Solanki', licence: 'CC0', url: 'https://wordpress.org/photos/photo/7246aba0e8/' },
  { titre: 'Hunt and peck typing (vidéo)', auteur: 'C40115', licence: 'CC BY 4.0', lic: 'https://creativecommons.org/licenses/by/4.0/', url: 'https://commons.wikimedia.org/wiki/File:Hunt_and_peck_typing_%E2%80%94_Monkeytype_benchmark.webm' },
]
