"use client";

import Link from "next/link";
import { useRouter } from "next/navigation";
import { useState } from "react";
import {
  MENSAJE_CONTRASENA_ACTUALIZADA,
  REGLA_CONTRASENA,
  validarContrasenaNueva,
  type ErroresContrasena,
} from "@/lib/reglasRegistro";
import { cerrarSesion, guardarAvisoLogin } from "@/services/authService";
import { ErrorRegistro, restablecerContrasena } from "@/services/registroService";
import CampoPassword from "./CampoPassword";
import styles from "./LoginForm.module.css";

export default function RestablecerContrasena({ token }: { token: string }) {
  const router = useRouter();
  const [contrasena, setContrasena] = useState("");
  const [confirmacion, setConfirmacion] = useState("");
  const [errores, setErrores] = useState<ErroresContrasena>({});
  const [errorServidor, setErrorServidor] = useState("");
  const [enviando, setEnviando] = useState(false);
  const [invalido, setInvalido] = useState(!token);

  async function alEnviar(evento: React.FormEvent) {
    evento.preventDefault();
    setErrorServidor("");
    const encontrados = validarContrasenaNueva(contrasena, confirmacion);
    setErrores(encontrados);
    if (Object.keys(encontrados).length > 0) return;

    setEnviando(true);
    try {
      await restablecerContrasena(token, contrasena);
      // Si había una sesión abierta en este navegador, el login no debe saltarse el aviso entrando solo.
      cerrarSesion();
      guardarAvisoLogin(MENSAJE_CONTRASENA_ACTUALIZADA);
      router.replace("/login");
    } catch (e) {
      if (e instanceof ErrorRegistro && e.codigo === "TOKEN_INVALIDO") setInvalido(true);
      else setErrorServidor(e instanceof ErrorRegistro ? e.message : "Hubo un error inesperado. Inténtalo de nuevo.");
      setEnviando(false);
    }
  }

  return (
    <div className={`${styles.contenedor} ${styles.sobreVideo}`}>
      <div className={styles.encabezado} role="status">
        <h1 className={styles.titulo}>{invalido ? "Enlace inválido o vencido" : "Elige una contraseña nueva"}</h1>
        {invalido && (
          <p className={styles.explicacion}>El enlace sirve una sola vez y vence en 1 hora. Pide otro para continuar.</p>
        )}
      </div>

      {invalido ? (
        <Link href="/olvide-contrasena" className={styles.secundario}>
          Pedir otro enlace
        </Link>
      ) : (
        <form className={styles.formulario} onSubmit={alEnviar} noValidate>
          {errorServidor && (
            <p className={styles.aviso} role="alert">
              {errorServidor}
            </p>
          )}
          <CampoPassword
            id="contrasena"
            etiqueta="Contraseña nueva"
            autoComplete="new-password"
            valor={contrasena}
            alCambiar={setContrasena}
            error={errores.contrasena}
            ayuda={REGLA_CONTRASENA}
          />
          <CampoPassword
            id="confirmacion"
            etiqueta="Confirma tu contraseña"
            autoComplete="new-password"
            valor={confirmacion}
            alCambiar={setConfirmacion}
            error={errores.confirmacion}
          />
          <button type="submit" className={styles.boton} disabled={enviando}>
            {enviando && <span className={styles.girando} aria-hidden="true" />}
            {enviando ? "Guardando…" : "Guardar contraseña"}
          </button>
        </form>
      )}

      <p className={styles.pie}>
        <Link href="/login">Ir a iniciar sesión</Link>
      </p>
    </div>
  );
}
