"use client";

import Link from "next/link";
import { useState } from "react";
import { MENSAJE_ENLACE_ENVIADO, errorCorreoRecuperacion } from "@/lib/reglasRegistro";
import { ErrorRegistro, pedirRestablecimiento } from "@/services/registroService";
import CampoTexto from "./CampoTexto";
import styles from "./LoginForm.module.css";

export default function OlvideContrasena() {
  const [correo, setCorreo] = useState("");
  const [errorCampo, setErrorCampo] = useState("");
  const [errorServidor, setErrorServidor] = useState("");
  const [enviando, setEnviando] = useState(false);
  const [enviado, setEnviado] = useState(false);

  async function alEnviar(evento: React.FormEvent) {
    evento.preventDefault();
    setErrorServidor("");
    const invalido = errorCorreoRecuperacion(correo);
    setErrorCampo(invalido ?? "");
    if (invalido) return;

    setEnviando(true);
    try {
      await pedirRestablecimiento(correo.trim());
      setEnviado(true);
    } catch (e) {
      setErrorServidor(e instanceof ErrorRegistro ? e.message : "Hubo un error inesperado. Inténtalo de nuevo.");
    } finally {
      setEnviando(false);
    }
  }

  return (
    <div className={`${styles.contenedor} ${styles.sobreVideo}`}>
      <div className={styles.encabezado} role="status">
        <h1 className={styles.titulo}>{enviado ? "Revisa tu correo" : "¿Olvidaste tu contraseña?"}</h1>
        <p className={styles.explicacion}>
          {enviado ? `${MENSAJE_ENLACE_ENVIADO}.` : "Escribe tu correo y te enviamos un enlace para elegir una nueva."}
        </p>
      </div>

      {!enviado && (
        <form className={styles.formulario} onSubmit={alEnviar} noValidate>
          {errorServidor && (
            <p className={styles.aviso} role="alert">
              {errorServidor}
            </p>
          )}
          <CampoTexto
            id="correo"
            etiqueta="Correo"
            tipo="email"
            autoComplete="email"
            placeholder="usuario@ucb.edu.bo"
            valor={correo}
            alCambiar={setCorreo}
            error={errorCampo || undefined}
          />
          <button type="submit" className={styles.boton} disabled={enviando}>
            {enviando && <span className={styles.girando} aria-hidden="true" />}
            {enviando ? "Enviando…" : "Enviarme el enlace"}
          </button>
        </form>
      )}

      <p className={styles.pie}>
        <Link href="/login">Ir a iniciar sesión</Link>
      </p>
    </div>
  );
}
