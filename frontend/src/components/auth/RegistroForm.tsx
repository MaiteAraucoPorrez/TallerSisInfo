"use client";

import Link from "next/link";
import { useState } from "react";
import {
  MENSAJE_REVISA_TU_CORREO,
  REGLA_CONTRASENA,
  validarRegistro,
  type DatosRegistro,
  type ErroresRegistro,
} from "@/lib/reglasRegistro";
import { ErrorRegistro, registrar } from "@/services/registroService";
import CampoPassword from "./CampoPassword";
import CampoTexto from "./CampoTexto";
import ReenviarCorreo from "./ReenviarCorreo";
import styles from "./LoginForm.module.css";

const VACIO: DatosRegistro = { nombre: "", correo: "", contrasena: "", confirmacion: "" };

/** A dónde llegó el registro: el correo salió, o la cuenta quedó creada pero el correo no se pudo enviar. */
type Enviado = { correo: string; fallo?: string };

/** HU31: «Crear cuenta» con correo institucional y, al terminar, «Revisa tu correo». */
export default function RegistroForm({ google }: { google: React.ReactNode }) {
  const [datos, setDatos] = useState(VACIO);
  const [errores, setErrores] = useState<ErroresRegistro>({});
  const [errorServidor, setErrorServidor] = useState("");
  const [enviando, setEnviando] = useState(false);
  const [enviado, setEnviado] = useState<Enviado | null>(null);

  const cambiar = (campo: keyof DatosRegistro) => (valor: string) => setDatos((d) => ({ ...d, [campo]: valor }));

  async function alEnviar(evento: React.FormEvent) {
    evento.preventDefault();
    setErrorServidor("");
    const encontrados = validarRegistro(datos);
    setErrores(encontrados);
    if (Object.keys(encontrados).length > 0) return;

    setEnviando(true);
    const correo = datos.correo.trim();
    try {
      await registrar({ ...datos, nombre: datos.nombre.trim(), correo });
      setEnviado({ correo });
    } catch (e) {
      const mensaje = e instanceof ErrorRegistro ? e.message : "Hubo un error inesperado. Inténtalo de nuevo.";
      if (e instanceof ErrorRegistro && e.codigo === "CORREO_NO_ENVIADO") setEnviado({ correo, fallo: mensaje });
      else setErrorServidor(mensaje);
    } finally {
      setEnviando(false);
    }
  }

  if (enviado) {
    return (
      <div className={styles.formulario}>
        <div className={styles.encabezado} role="status">
          <h1 className={styles.titulo}>{enviado.fallo ? "Falta enviar tu correo" : MENSAJE_REVISA_TU_CORREO}</h1>
          <p className={styles.explicacion}>
            {enviado.fallo
              ? `${enviado.fallo} Tu cuenta ya quedó creada: pide el enlace de nuevo en un minuto.`
              : `Te enviamos un enlace a ${enviado.correo}. Ábrelo para verificar tu cuenta; vence en 24 horas.`}
          </p>
        </div>
        <ReenviarCorreo correo={enviado.correo} esperaInicial={60} />
        <p className={styles.pie}>
          <Link href="/login">Ir a iniciar sesión</Link>
        </p>
      </div>
    );
  }

  return (
    <div className={styles.formulario}>
      <div className={styles.encabezado}>
        <h1 className={styles.titulo}>Crea tu cuenta</h1>
        <p className={styles.explicacion}>Con tu correo institucional. Te enviaremos un enlace para comprobar que es tuyo.</p>
      </div>

      <form className={styles.formulario} onSubmit={alEnviar} noValidate>
        {errorServidor && (
          <p className={styles.aviso} role="alert">
            {errorServidor}
          </p>
        )}
        <CampoTexto id="nombre" etiqueta="Nombre" autoComplete="name" valor={datos.nombre} alCambiar={cambiar("nombre")} error={errores.nombre} />
        <CampoTexto
          id="correo"
          etiqueta="Correo institucional"
          tipo="email"
          autoComplete="email"
          placeholder="usuario@ucb.edu.bo"
          valor={datos.correo}
          alCambiar={cambiar("correo")}
          error={errores.correo}
        />
        <CampoPassword
          id="contrasena"
          etiqueta="Contraseña"
          autoComplete="new-password"
          valor={datos.contrasena}
          alCambiar={cambiar("contrasena")}
          error={errores.contrasena}
          ayuda={REGLA_CONTRASENA}
        />
        <CampoPassword
          id="confirmacion"
          etiqueta="Confirma tu contraseña"
          autoComplete="new-password"
          valor={datos.confirmacion}
          alCambiar={cambiar("confirmacion")}
          error={errores.confirmacion}
        />
        <button type="submit" className={styles.boton} disabled={enviando}>
          {enviando && <span className={styles.girando} aria-hidden="true" />}
          {enviando ? "Creando tu cuenta…" : "Crear cuenta"}
        </button>
      </form>

      {google}

      <p className={styles.pie}>
        ¿Ya tienes cuenta? <Link href="/login">Iniciar sesión</Link>
      </p>
    </div>
  );
}
