import { useState } from 'react'
import { REPO } from '../data/site'

const roles = ['Développeur', 'Documentation']

export function Rejoindre() {
  const [nom, setNom] = useState('')
  const [role, setRole] = useState(roles[0]!)
  const [etat, setEtat] = useState<'pret' | 'copie' | 'erreur'>('pret')
  const ligne = `| ${nom.trim() || 'Ton nom'} | ${role} |`

  async function copier() {
    try {
      await navigator.clipboard.writeText(ligne)
      setEtat('copie')
    } catch {
      setEtat('erreur')
    }
  }

  return (
    <div className="fiche" data-ui data-reveal>
      <label htmlFor="nom">Ton prénom et ton nom</label>
      <input
        id="nom"
        value={nom}
        autoComplete="name"
        placeholder="Prénom Nom"
        onChange={(e) => {
          setNom(e.target.value)
          setEtat('pret')
        }}
      />
      <fieldset>
        <legend>Ton rôle</legend>
        <div className="segments">
          {roles.map((r) => (
            <label key={r}>
              <input
                type="radio"
                name="role"
                checked={role === r}
                onChange={() => {
                  setRole(r)
                  setEtat('pret')
                }}
              />
              <span>{r}</span>
            </label>
          ))}
        </div>
      </fieldset>
      <p className="fiche-titre">La ligne à ajouter au README</p>
      <pre tabIndex={0}>
        <code>{ligne}</code>
      </pre>
      <button className="btn btn-accent" onClick={copier}>
        {etat === 'copie' ? 'Ligne copiée' : 'Copier la ligne'}
      </button>
      <p className="fiche-note" role="status">
        {etat === 'erreur' ? (
          'Copie refusée par le navigateur : sélectionne la ligne à la main.'
        ) : (
          <>
            Colle-la ensuite dans le <a href={`${REPO}/blob/main/README.md`}>README du dépôt</a>.
          </>
        )}
      </p>
    </div>
  )
}
