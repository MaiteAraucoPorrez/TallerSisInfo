"use client";

import { useSyncExternalStore } from "react";
import styles from "./FondoLogin.module.css";

// Toma del comercial de BREAKU (campus con montañas), en bucle de ida y vuelta para que no salte al reiniciar.
const VIDEO = "/video/login.mp4";
const POSTER = "/video/login-poster.webp";
// Solo en pantallas anchas y sin «reducir movimiento»: en el celular no se descarga (ahí el formulario ocupa todo).
const CONSULTA = "(min-width: 900px) and (prefers-reduced-motion: no-preference)";

function suscribir(avisar: () => void) {
  const mq = window.matchMedia(CONSULTA);
  mq.addEventListener("change", avisar);
  return () => mq.removeEventListener("change", avisar);
}

/** Fondo del lado del formulario en el login: video del campus con un velo azul marino. */
export default function FondoLogin() {
  const conVideo = useSyncExternalStore(suscribir, () => window.matchMedia(CONSULTA).matches, () => false);
  return (
    <div className={styles.fondo} aria-hidden="true">
      {conVideo && (
        <video className={styles.video} src={VIDEO} poster={POSTER} autoPlay muted loop playsInline preload="auto" />
      )}
      <span className={styles.velo} />
    </div>
  );
}
