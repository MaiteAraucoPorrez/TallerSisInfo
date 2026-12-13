"use client";

import { useEffect, useState } from "react";
import { MENSAJE_REENVIO, errorCorreo, textoEspera } from "@/lib/reglasRegistro";
import { ErrorRegistro, reenviarVerificacion } from "@/services/registroService";
import styles from "./LoginForm.module.css";

/** El servidor permite un correo por minuto. */
const ESPERA_ENTRE_ENVIOS = 60;

/** HU31: botón «Reenviar correo», con la cuenta regresiva cuando hay que esperar. */
export default function ReenviarCorreo({ correo, esperaInicial = 0 }: { correo: string; esperaInicial?: number }) {
  // Se cuenta contra la hora de fin (no restando de a uno): con la pestaña en segundo plano los temporizadores se frenan.
  const [hasta, setHasta] = useState(() => (esperaInicial > 0 ? Date.now() + esperaInicial * 1000 : 0));
  const [segundos, setSegundos] = useState(esperaInicial);
  const [enviando, setEnviando] = useState(false);
  const [exito, setExito] = useState("");
  const [error, setError] = useState("");

  useEffect(() => {
    if (!hasta) return;
    const reloj = window.setInterval(() => {
      const faltan = Math.max(0, Math.ceil((hasta - Date.now()) / 1000));
      setSegundos(faltan);
      if (faltan === 0) setHasta(0);
    }, 500);
    return () => window.clearInterval(reloj);
  }, [hasta]);

  function esperar(s: number) {
    setSegundos(s);
    setHasta(Date.now() + s * 1000);
  }

  async function reenviar() {
    setExito("");
    setError("");
    const invalido = errorCorreo(correo);
    if (invalido) return setError(invalido);
    setEnviando(true);
    try {
      await reenviarVerificacion(correo.trim());
      setExito(MENSAJE_REENVIO);
      esperar(ESPERA_ENTRE_ENVIOS);
    } catch (e) {
      setError(e instanceof ErrorRegistro ? e.message : "Hubo un error inesperado. Inténtalo de nuevo.");
      if (e instanceof ErrorRegistro && e.esperaSegundos) esperar(e.esperaSegundos);
    } finally {
      setEnviando(false);
    }
  }

  return (
    <div className={styles.reenvio}>
      {exito && (
        <p className={styles.aviso} role="status">
          {exito}
        </p>
      )}
      {error && (
        <p className={styles.aviso} role="alert">
          {error}
        </p>
      )}
      <button type="button" className={styles.secundario} onClick={reenviar} disabled={enviando || segundos > 0}>
        {enviando ? "Enviando…" : segundos > 0 ? `Reenviar correo en ${textoEspera(segundos)}` : "Reenviar correo"}
      </button>
    </div>
  );
}
