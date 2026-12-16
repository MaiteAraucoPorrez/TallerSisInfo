"use client";

import Link from "next/link";
import { useEffect, useState } from "react";
import { MENSAJE_ENLACE_INVALIDO } from "@/lib/reglasRegistro";
import { ErrorRegistro, verificarCorreo } from "@/services/registroService";
import CampoTexto from "./CampoTexto";
import ReenviarCorreo from "./ReenviarCorreo";
import styles from "./LoginForm.module.css";

type Estado = { tipo: "verificando" } | { tipo: "verificado" } | { tipo: "invalido" } | { tipo: "fallo"; mensaje: string };

export default function VerificarCorreo({ token }: { token: string }) {
  const [estado, setEstado] = useState<Estado>({ tipo: "verificando" });
  const [intento, setIntento] = useState(0);
  const [correo, setCorreo] = useState("");

  useEffect(() => {
    let vivo = true;
    verificarCorreo(token).then(
      () => {
        if (vivo) setEstado({ tipo: "verificado" });
      },
      (e: unknown) => {
        if (!vivo) return;
        const error = e instanceof ErrorRegistro ? e : null;
        setEstado(
          error?.codigo === "ENLACE_INVALIDO"
            ? { tipo: "invalido" }
            : { tipo: "fallo", mensaje: error?.message ?? "Hubo un error inesperado. Inténtalo de nuevo." },
        );
      },
    );
    return () => {
      vivo = false;
    };
  }, [token, intento]);

  const titulo = {
    verificando: "Verificando tu correo…",
    verificado: "Cuenta verificada, ya puedes iniciar sesión",
    invalido: MENSAJE_ENLACE_INVALIDO,
    fallo: "No pudimos verificar tu correo",
  }[estado.tipo];

  return (
    <div className={`${styles.contenedor} ${styles.sobreVideo}`}>
      <div className={styles.encabezado} role="status">
        <h1 className={styles.titulo}>{titulo}</h1>
        {estado.tipo === "invalido" && (
          <p className={styles.explicacion}>
            El enlace sirve una sola vez y vence en 24 horas. Escribe tu correo y te enviamos otro.
          </p>
        )}
        {estado.tipo === "fallo" && <p className={styles.explicacion}>{estado.mensaje}</p>}
      </div>

      {estado.tipo === "invalido" && (
        <div className={styles.formulario}>
          <CampoTexto
            id="correo"
            etiqueta="Correo institucional"
            tipo="email"
            autoComplete="email"
            placeholder="usuario@ucb.edu.bo"
            valor={correo}
            alCambiar={setCorreo}
          />
          <ReenviarCorreo correo={correo} />
        </div>
      )}

      {estado.tipo === "fallo" && (
        <button
          type="button"
          className={styles.boton}
          onClick={() => {
            setEstado({ tipo: "verificando" });
            setIntento((n) => n + 1);
          }}
        >
          Reintentar
        </button>
      )}

      {estado.tipo !== "verificando" && (
        <p className={styles.pie}>
          <Link href="/login">Ir a iniciar sesión</Link>
        </p>
      )}
    </div>
  );
}
