"use client";

import { AnimatePresence, motion, useReducedMotion } from "motion/react";
import { useRef, useState, useSyncExternalStore } from "react";
import { SALIDA } from "@/components/app/Movimiento";
import { Logo } from "./Iconos";
import styles from "./EscenaLogin.module.css";

// Montaje de 16 s con tomas del comercial de BREAKU: cuenta qué hace la app, de un puente libre a un plan con gente.
const VIDEO = "/video/login.mp4";
const POSTER = "/video/login-poster.webp";
const CONSULTA = "(min-width: 900px)";

/** Lo que diría BREAKU en cada escena. `hasta` = segundo del video en que termina (mitad del fundido). */
const ESCENAS = [
  { hasta: 3.6, chip: "Puente activo", titulo: "45 min libres", detalle: "Después: Física II · B-204" },
  { hasta: 6.8, chip: "Comunidad creada", titulo: "Café en la cafetería", detalle: "Hoy a las 10:30 · 4 van" },
  { hasta: 9.0, chip: "Libres contigo", titulo: "Vóley a las 12:30", detalle: "82 % en común con Ana" },
  { hasta: 12.2, chip: "Hoy en el campus", titulo: "Noche acústica", detalle: "19:00 · Patio central" },
  { hasta: Infinity, chip: "Tu semana", titulo: "6 h libres aprovechadas", detalle: "Sin perder ninguna clase" },
] as const;

function suscribir(avisar: () => void) {
  const mq = window.matchMedia(CONSULTA);
  mq.addEventListener("change", avisar);
  return () => mq.removeEventListener("change", avisar);
}

/**
 * Lado izquierdo del login en pantallas anchas: video del campus a pantalla completa, la marca, el lema y una tarjeta
 * como las de la app que cambia con cada escena. En el celular no se muestra (ahí va `PanelMarca`) y el video no se baja.
 */
export default function EscenaLogin() {
  const ancho = useSyncExternalStore(suscribir, () => window.matchMedia(CONSULTA).matches, () => false);
  const reducir = useReducedMotion();
  const [escena, setEscena] = useState(0);
  const ultima = useRef(0);

  const alAvanzar = (e: React.SyntheticEvent<HTMLVideoElement>) => {
    const t = e.currentTarget.currentTime;
    const i = ESCENAS.findIndex((s) => t < s.hasta);
    if (i !== ultima.current) {
      ultima.current = i;
      setEscena(i);
    }
  };

  if (!ancho) return null;
  const actual = ESCENAS[escena];

  return (
    <div className={styles.escena}>
      {reducir ? (
        <span className={styles.poster} aria-hidden="true" />
      ) : (
        <video
          className={styles.video}
          src={VIDEO}
          poster={POSTER}
          autoPlay
          muted
          loop
          playsInline
          preload="auto"
          aria-hidden="true"
          onTimeUpdate={alAvanzar}
        />
      )}
      <span className={styles.velo} aria-hidden="true" />

      {/* Arriba a la izquierda: marca y lema. Abajo a la izquierda: la tarjeta de la escena. El centro, para el video. */}
      <div className={styles.contenido}>
        <div className={styles.arriba}>
          <div className={styles.marca}>
            <span className={styles.logo}>
              <Logo tamano={22} />
            </span>
            <span className={styles.nombre}>
              Break<span className={styles.u}>U</span>
            </span>
          </div>

          <p className={styles.lema}>
            Tu tiempo libre, <span className={styles.resaltado}>bien aprovechado.</span>
          </p>
          <p className={styles.bajada}>
            BREAKU encuentra tus huecos entre clases y te dice qué hacer en ellos, y con quién.
          </p>
        </div>

        <div className={styles.tarjetaZona} aria-live="polite">
          <AnimatePresence mode="wait" initial={false}>
            <motion.div
              key={escena}
              className={styles.tarjeta}
              initial={{ opacity: 0, y: 14, filter: "blur(6px)" }}
              animate={{ opacity: 1, y: 0, filter: "blur(0px)" }}
              exit={{ opacity: 0, y: -10, filter: "blur(6px)" }}
              transition={{ duration: 0.45, ease: SALIDA }}
            >
              <span className={styles.chip}>
                <span className={styles.punto} aria-hidden="true" /> {actual.chip}
              </span>
              <strong className={styles.titulo}>{actual.titulo}</strong>
              <span className={styles.detalle}>{actual.detalle}</span>
            </motion.div>
          </AnimatePresence>
          <div className={styles.puntos} aria-hidden="true">
            {ESCENAS.map((s, i) => (
              <span key={s.chip} className={i === escena ? styles.puntoActivo : styles.puntoEscena} />
            ))}
          </div>
        </div>
      </div>
    </div>
  );
}
