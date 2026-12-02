import { createFileRoute } from '@tanstack/react-router'
import { useEffect, useRef } from 'react'
import type { CSSProperties } from 'react'
import { Etapes } from '../components/Etapes'
import { Rejoindre } from '../components/Rejoindre'
import { Veridik } from '../components/Veridik'
import { REPO, credits, equipe } from '../data/site'

export const Route = createFileRoute('/')({ component: Accueil })

const i = (n: number) => ({ '--i': n }) as CSSProperties

function Accueil() {
  const video = useRef<HTMLVideoElement>(null)

  useEffect(() => {
    const io = new IntersectionObserver(
      (entries) => {
        for (const e of entries) {
          if (!e.isIntersecting) continue
          e.target.setAttribute('data-in', '')
          io.unobserve(e.target)
        }
      },
      { rootMargin: '0px 0px -8% 0px' },
    )
    document.querySelectorAll('[data-reveal]').forEach((el) => io.observe(el))
    if (matchMedia('(prefers-reduced-motion: reduce)').matches) video.current?.pause()
    return () => io.disconnect()
  }, [])

  return (
    <>
      <a className="skip" href="#contenu">
        Aller au contenu
      </a>
      <header className="nav">
        <a href="#contenu" className="marque">
          csharpjeu
        </a>
        <nav aria-label="Sections">
          <a href="#jeux">Les jeux</a>
          <a href="#methode">La méthode</a>
          <a href="#equipe">L’équipe</a>
        </nav>
      </header>

      <main id="contenu">
        <section className="hero">
          <h1>
            <span className="line">
              <span data-line style={i(0)}>
                Une classe.
              </span>
            </span>
            <span className="line line-2">
              <span data-line style={i(1)}>
                Un jeu.
              </span>
            </span>
          </h1>
          <img
            className="hero-banane"
            src="/media/banane.webp"
            width={800}
            height={1500}
            alt="Planche botanique d’une banane"
          />
          <div className="hero-bas">
            <p data-rise style={i(4)}>
              csharpjeu est le jeu que la 2SIO SLAM écrit ensemble en C# et .NET MAUI, une pull
              request à la fois.
            </p>
            <a className="btn btn-dark" href="#veridik" data-rise style={i(5)}>
              Jouer à Veridik
            </a>
          </div>
        </section>

        <section id="veridik" aria-label="Veridik">
          <Veridik />
        </section>

        <section id="jeux" className="jeux">
          <div className="jeu jeu-couleurs">
            <div className="jeu-texte" data-reveal>
              <h2>Couleurs</h2>
              <p>
                Prévu dans le même menu que Veridik. Le projet en est à ses débuts : l’application
                affiche l’équipe, les jeux arrivent branche par branche.
              </p>
            </div>
            <img
              className="roue"
              src="/media/couleurs.webp"
              width={1400}
              height={1400}
              loading="lazy"
              alt="Cercle chromatique du XIXe siècle d’après Chevreul"
            />
          </div>
          <div className="jeu jeu-wordle">
            <img src="/media/lettres.webp" width={1400} height={930} loading="lazy" alt="Casse d’imprimeur remplie de caractères en plomb" />
            <h2 data-reveal>Wordle</h2>
          </div>
          <div className="jeu jeu-morpion">
            <h2 data-reveal>Morpion</h2>
            <img src="/media/morpion.webp" width={1400} height={1050} loading="lazy" alt="Plateau de morpion en bois avec des croix et des ronds" />
          </div>
        </section>

        <section id="methode" className="methode">
          <div className="methode-intro">
            <div>
              <h2 data-reveal>Relu, puis joué</h2>
              <p data-reveal style={i(1)}>
                Le code est en C# avec .NET 10, l’interface en XAML avec .NET MAUI, et
                l’application tourne sur Windows. Chaque ajout suit le même chemin sur GitHub avant
                d’entrer dans le jeu.
              </p>
            </div>
            <video
              ref={video}
              autoPlay
              muted
              loop
              playsInline
              preload="metadata"
              poster="/media/clavier.webp"
              width={854}
              height={480}
              aria-hidden="true"
              data-reveal
              style={i(2)}
            >
              <source src="/media/clavier.mp4" type="video/mp4" />
            </video>
          </div>
          <Etapes />
        </section>

        <section id="equipe" className="equipe">
          <h2 data-reveal>L’équipe, 2SIO SLAM</h2>
          <ul>
            {equipe.map((m, n) => (
              <li key={m.nom} data-reveal style={i(n % 3)}>
                <span className="nom">{m.nom}</span>
                <span className="role">{m.role}</span>
              </li>
            ))}
          </ul>
        </section>

        <section className="rejoindre">
          <div data-reveal>
            <h2>Ton nom manque ?</h2>
            <p>Ajoute-le au README dans ta première PR. La ligne est déjà prête.</p>
          </div>
          <Rejoindre />
        </section>
      </main>

      <footer className="pied">
        <div className="pied-haut">
          <div data-reveal>
            <p className="pied-titre">Le code est ouvert.</p>
            <a className="btn btn-accent" href={REPO}>
              Voir le dépôt GitHub
            </a>
          </div>
          <nav aria-label="Dépôt" data-reveal style={i(1)}>
            <a href={`${REPO}#readme`}>Installer le jeu</a>
            <a href={`${REPO}/pulls`}>Pull requests</a>
            <a href={`${REPO}/branches`}>Branches</a>
          </nav>
        </div>
        <details className="credits">
          <summary>Crédits des images</summary>
          <ul>
            {credits.map((c) => (
              <li key={c.url}>
                <a href={c.url}>{c.titre}</a>, {c.auteur},{' '}
                {c.lic ? <a href={c.lic}>{c.licence}</a> : c.licence}
              </li>
            ))}
          </ul>
          <p>Images recadrées, la plupart passées en noir et blanc.</p>
        </details>
        <p className="geant" aria-hidden="true">
          csharpjeu
        </p>
      </footer>
    </>
  )
}
