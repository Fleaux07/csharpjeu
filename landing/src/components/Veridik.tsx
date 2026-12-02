import { useEffect, useRef, useState } from 'react'
import { infos } from '../data/site'

const DUREE = 5000

type Reponse = { choix: boolean | null; juste: boolean; points: number }

// Titres du PRD, définis sur 10 infos : la manche de 5 compte double.
function titre(justes: number) {
  const sur10 = justes * 2
  if (sur10 <= 4) return 'Croit tout ce qu’il lit'
  if (sur10 <= 8) return 'Esprit critique'
  return 'Impossible à piéger'
}

export function Veridik() {
  const [phase, setPhase] = useState<'accueil' | 'question' | 'verdict' | 'fin'>('accueil')
  const [index, setIndex] = useState(0)
  const [reponses, setReponses] = useState<Reponse[]>([])
  const [chrono, setChrono] = useState(true)
  const action = useRef<HTMLButtonElement>(null)

  const info = infos[index]!
  const score = reponses.reduce((total, r) => total + r.points, 0)
  const justes = reponses.filter((r) => r.juste).length
  const derniere = reponses[index]

  function repondre(choix: boolean | null) {
    if (phase !== 'question') return
    const juste = choix === info.vraie
    let serie = juste ? 1 : 0
    for (let i = reponses.length - 1; juste && i >= 0 && reponses[i]!.juste; i--) serie++
    const points = juste ? 100 + (serie >= 3 ? 50 : 0) : 0
    setReponses([...reponses, { choix, juste, points }])
    setPhase('verdict')
  }

  function lancer() {
    setReponses([])
    setIndex(0)
    setPhase('question')
  }

  function suivante() {
    if (index + 1 === infos.length) return setPhase('fin')
    setIndex(index + 1)
    setPhase('question')
  }

  useEffect(() => {
    if (phase !== 'question' || !chrono) return
    const t = setTimeout(() => repondre(null), DUREE)
    return () => clearTimeout(t)
    // Une minuterie par question.
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [phase, index, chrono])

  useEffect(() => {
    if (phase !== 'accueil') action.current?.focus({ preventScroll: true })
  }, [phase, index])

  const image = info.image

  return (
    <div className="veridik">
      <div className={`v-image v-${image.fond}`}>
        <img key={image.src} src={image.src} width={image.w} height={image.h} alt={image.alt} />
      </div>

      <div className="v-jeu" data-ui>
        {phase === 'accueil' && (
          <>
            <h2>Vrai ou faux ?</h2>
            <p className="lead">
              Veridik est le premier jeu spécifié du projet. Essaie ses règles ici : cinq infos,
              cinq secondes chacune, et un bonus dès la troisième bonne réponse d’affilée.
            </p>
            <button className="btn btn-accent" onClick={lancer}>
              Lancer la partie
            </button>
            <label className="v-option">
              <input
                type="checkbox"
                checked={!chrono}
                onChange={(e) => setChrono(!e.target.checked)}
              />
              Jouer sans chrono
            </label>
          </>
        )}

        {(phase === 'question' || phase === 'verdict') && (
          <>
            <div className="v-etat">
              <span>
                Info {index + 1} sur {infos.length}
              </span>
              <span>{score} points</span>
            </div>
            <div className="v-chrono" aria-hidden="true">
              {chrono && phase === 'question' && <i key={index} />}
            </div>
            <p className="v-question" key={index}>
              {info.texte}
            </p>
            {phase === 'question' ? (
              <div className="v-choix">
                <button ref={action} className="btn btn-accent" onClick={() => repondre(true)}>
                  Vrai
                </button>
                <button className="btn btn-papier" onClick={() => repondre(false)}>
                  Faux
                </button>
              </div>
            ) : (
              <div className="v-verdict">
                <p role="status">
                  <strong>
                    {derniere?.juste
                      ? `Bien vu, +${derniere.points}.`
                      : derniere?.choix === null
                        ? 'Temps écoulé.'
                        : 'Raté.'}
                  </strong>{' '}
                  C’était {info.vraie ? 'vrai' : 'faux'}. {info.explication}
                </p>
                <button ref={action} className="btn btn-accent" onClick={suivante}>
                  {index + 1 === infos.length ? 'Voir le score' : 'Info suivante'}
                </button>
              </div>
            )}
          </>
        )}

        {phase === 'fin' && (
          <>
            <h2>{score} points</h2>
            <p className="lead" role="status">
              {titre(justes)} : {justes} bonne{justes > 1 ? 's' : ''} réponse
              {justes > 1 ? 's' : ''} sur {infos.length}. La version prévue dans le jeu tire dix
              infos parmi trente, pour 1 400 points au maximum.
            </p>
            <button ref={action} className="btn btn-accent" onClick={lancer}>
              Rejouer
            </button>
          </>
        )}
      </div>

      <noscript>
        <ul className="v-noscript">
          {infos.map((i) => (
            <li key={i.texte}>
              {i.texte} {i.vraie ? 'Vrai.' : 'Faux.'} {i.explication}
            </li>
          ))}
        </ul>
      </noscript>

      <ol className="v-fiches" aria-label="Réponses de la partie">
        {infos.map((i, n) => {
          const r = reponses[n]
          return (
            <li key={i.texte} data-etat={r ? (r.juste ? 'juste' : 'rate') : 'vide'}>
              {r ? (
                <>
                  <strong>{i.vraie ? 'Vrai' : 'Faux'}</strong>
                  <span>{i.explication}</span>
                </>
              ) : (
                <strong aria-label="Pas encore jouée">?</strong>
              )}
            </li>
          )
        })}
      </ol>
    </div>
  )
}
