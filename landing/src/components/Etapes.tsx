import { useState } from 'react'
import { etapes } from '../data/site'

export function Etapes() {
  const [ouverte, setOuverte] = useState(0)
  return (
    <div className="etapes">
      {etapes.map((e, i) => (
        <div key={e.nom} className="etape" data-open={i === ouverte} data-reveal style={{ '--i': i } as React.CSSProperties}>
          <h3>
            <button aria-expanded={i === ouverte} aria-controls={`etape-${i}`} onClick={() => setOuverte(i)}>
              {e.nom}
            </button>
          </h3>
          <div className="etape-corps" id={`etape-${i}`} hidden={i !== ouverte}>
            <p>{e.texte}</p>
            <pre tabIndex={0}>
              <code>{e.code}</code>
            </pre>
          </div>
        </div>
      ))}
    </div>
  )
}
