"use client";

import { useEffect } from "react";
import { MENSAJE_CUENTA_ELIMINADA } from "@/lib/reglasEliminarCuenta";
import { descartarAvisoLogin } from "@/services/authService";
import styles from "./LoginForm.module.css";

const SEGUNDOS_VISIBLE = 6;

let descarteAlSalir: number | undefined;

export default function AvisoSesion({ mensaje }: { mensaje: string }) {
  useEffect(() => {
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
