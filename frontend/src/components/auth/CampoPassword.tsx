"use client";

import { useState } from "react";
import { Ojo, OjoTachado } from "./Iconos";
import styles from "./LoginForm.module.css";

type Props = {
  id: string;
  etiqueta: string;
  autoComplete: string;
  valor: string;
  alCambiar: (valor: string) => void;
  error?: string;
  /** Texto fijo bajo el campo (la regla de la contraseña). */
  ayuda?: string;
};

export default function CampoPassword({ id, etiqueta, autoComplete, valor, alCambiar, error, ayuda }: Props) {
  const [ver, setVer] = useState(false);
  const descripcion = [ayuda ? `ayuda-${id}` : "", error ? `error-${id}` : ""].filter(Boolean).join(" ");
  return (
    <div className={styles.campo}>
      <label htmlFor={id}>{etiqueta}</label>
      <div className={styles.conBoton}>
        <input
          id={id}
          type={ver ? "text" : "password"}
          autoComplete={autoComplete}
          value={valor}
          onChange={(e) => alCambiar(e.target.value)}
          aria-invalid={error ? true : undefined}
          aria-describedby={descripcion || undefined}
        />
        <button
          type="button"
          className={styles.ojo}
          onClick={() => setVer((v) => !v)}
          aria-label={ver ? "Ocultar contraseña" : "Mostrar contraseña"}
          aria-pressed={ver}
        >
          {ver ? <OjoTachado /> : <Ojo />}
        </button>
      </div>
      {ayuda && (
        <span id={`ayuda-${id}`} className={styles.ayuda}>
          {ayuda}
        </span>
      )}
      {error && (
        <span id={`error-${id}`} className={styles.errorCampo}>
          {error}
        </span>
      )}
    </div>
  );
}
