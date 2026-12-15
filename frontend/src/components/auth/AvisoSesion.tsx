"use client";

import { useEffect } from "react";
import { MENSAJE_CUENTA_ELIMINADA } from "@/lib/reglasEliminarCuenta";
import { descartarAvisoLogin } from "@/services/authService";
import styles from "./LoginForm.module.css";

const SEGUNDOS_VISIBLE = 6;

let descarteAlSalir: number | undefined;

/**
 * Aviso de un solo uso sobre el acceso. Se puede cerrar y se descarta al dejar la pantalla. «Tu cuenta fue eliminada.»
 * además se oculta solo; el motivo de una sanción (HU28) se queda, porque hay que alcanzar a leerlo.
 */
export default function AvisoSesion({ mensaje }: { mensaje: string }) {
  useEffect(() => {
    // En desarrollo React monta, desmonta y vuelve a montar: el segundo montaje cancela el descarte del primero.
    window.clearTimeout(descarteAlSalir);
    const reloj =
      mensaje === MENSAJE_CUENTA_ELIMINADA ? window.setTimeout(descartarAvisoLogin, SEGUNDOS_VISIBLE * 1000) : undefined;
    return () => {
      window.clearTimeout(reloj);
      descarteAlSalir = window.setTimeout(descartarAvisoLogin, 0);
    };
  }, [mensaje]);

  return (
    <div className={`${styles.aviso} ${styles.avisoCerrable}`} role="alert">
      <span>{mensaje}</span>
      <button type="button" className={styles.cerrarAviso} onClick={descartarAvisoLogin} aria-label="Cerrar aviso">
        ×
      </button>
    </div>
  );
}
