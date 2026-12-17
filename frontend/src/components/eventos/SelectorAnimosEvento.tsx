"use client";

import { ESTADOS_ANIMO, EstadoAnimo } from "@/lib/maqueta";
import estilos from "./SelectorAnimosEvento.module.css";

type Props = {
  elegidos: EstadoAnimo[];
  onCambiar: (animos: EstadoAnimo[]) => void;
};

export default function SelectorAnimosEvento({ elegidos, onCambiar }: Props) {
  function alternar(id: EstadoAnimo) {
    onCambiar(
      elegidos.includes(id)
        ? elegidos.filter((a) => a !== id)
        : ESTADOS_ANIMO.map((e) => e.id).filter((a) => a === id || elegidos.includes(a)),
    );
  }

  return (
    <fieldset className={estilos.grupo}>
      <legend>¿Estado de ánimo necesario? <small>(opcional)</small></legend>
      <p className={estilos.ayuda}>Sirve para recomendar el evento a quien busca algo según cómo se siente. Puedes elegir varios.</p>
      <div className={estilos.botones}>
        {ESTADOS_ANIMO.map((e) => {
          const activo = elegidos.includes(e.id);
          return (
            <button
              key={e.id}
              type="button"
              className={`${estilos.boton} ${activo ? estilos.activo : ""}`}
              aria-pressed={activo}
              onClick={() => alternar(e.id)}
            >
              {e.nombre}
            </button>
          );
        })}
      </div>
    </fieldset>
  );
}
