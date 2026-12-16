"use client";

import Link from "next/link";
import { useRouter } from "next/navigation";
import { motion, useReducedMotion } from "motion/react";
import { useEffect, useState, useSyncExternalStore } from "react";
import { RESORTE_TOQUE } from "@/components/app/Movimiento";
import {
  ErrorAuth,
  ErrorCorreoSinVerificar,
  descartarAvisoLogin,
  iniciarSesion,
  iniciarSesionAdmin,
  iniciarSesionConGoogle,
  obtenerSesion,
  rutaDeEntrada,
  suscribirAvisoLogin,
  suscribirSesion,
  tomarAvisoLogin,
} from "@/services/authService";
import { validarLogin } from "@/lib/reglasLogin";
import AvisoSesion from "./AvisoSesion";
import BotonGoogle, { GOOGLE_CLIENT_ID } from "./BotonGoogle";
import CampoPassword from "./CampoPassword";
import CampoTexto from "./CampoTexto";
import ReenviarCorreo from "./ReenviarCorreo";
import RegistroForm from "./RegistroForm";
import styles from "./LoginForm.module.css";

const FORMATO_CORREO = /^[^\s@]+@[^\s@]+\.[^\s@]+$/;
const DOMINIO_INSTITUCIONAL = "@ucb.edu.bo";

// HU31: se entra con correo y contraseña (con el correo verificado) o con Google institucional.
const RECUPERAR_GOOGLE = "https://accounts.google.com/signin/recovery";

type Modo = "login" | "registro";
type Errores = {
  correo?: string;
  password?: string;
};

function validar(datos: { correo: string; password: string }): Errores {
  const errores: Errores = {};
  const correo = datos.correo.trim();

  if (!correo) errores.correo = "Ingresa tu correo institucional.";
  else if (!FORMATO_CORREO.test(correo)) errores.correo = "Escribe un correo con formato válido.";
  else if (!correo.toLowerCase().endsWith(DOMINIO_INSTITUCIONAL))
    errores.correo = "Solo se permite el acceso con un correo institucional (@ucb.edu.bo)";

  if (!datos.password) errores.password = "Ingresa tu contraseña.";
  return errores;
}

function IconoEscudo() {
  return (
    <svg width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
      <path d="M12 3 5 6v5c0 4.5 3 8.3 7 10 4-1.7 7-5.5 7-10V6l-7-3Z" />
      <path d="m9 12 2 2 4-4" />
    </svg>
  );
}

/**
 * `sobreVideo`: en el login de pantallas anchas el formulario va sobre el video, en vidrio azul marino (como las tarjetas de
 * las portadas); en el celular sigue claro.
 */
export default function LoginForm({ modoInicial = "login", sobreVideo = false }: { modoInicial?: Modo; sobreVideo?: boolean }) {
  const router = useRouter();
  const sesion = useSyncExternalStore(suscribirSesion, obtenerSesion, () => null);
  const [correo, setCorreo] = useState("");
  const [password, setPassword] = useState("");
  const [errores, setErrores] = useState<Errores>({});
  const [errorServidor, setErrorServidor] = useState("");
  const [enviando, setEnviando] = useState(false);
  const [comoAdmin, setComoAdmin] = useState(false);
  // Correo de la cuenta sin verificar que intentó entrar: con él se ofrece «Reenviar correo».
  const [sinVerificar, setSinVerificar] = useState("");

  const esRegistro = modoInicial === "registro";

  useEffect(() => {
    if (sesion) router.replace(rutaDeEntrada(sesion));
  }, [sesion, router]);

  // Aviso de un solo uso: cuenta eliminada (HU29) o sesión cortada por una sanción (HU28).
  const avisoSesion = useSyncExternalStore(suscribirAvisoLogin, tomarAvisoLogin, () => "");
  // En «Crear cuenta» no se muestra: llegar aquí ya lo descarta.
  useEffect(() => {
    if (esRegistro) descartarAvisoLogin();
  }, [esRegistro]);

  async function alEnviar(evento: React.FormEvent) {
    evento.preventDefault();
    setErrorServidor("");
    setSinVerificar("");
    descartarAvisoLogin();
    const falta = validarLogin(correo, password);
    if (falta) {
      setErrores({});
      setErrorServidor(falta);
      return;
    }
    const encontrados = validar({ correo, password });
    setErrores(encontrados);
    if (Object.keys(encontrados).length > 0) return;

    setEnviando(true);
    try {
      const nueva = comoAdmin
        ? await iniciarSesionAdmin(correo.trim(), password)
        : await iniciarSesion(correo.trim(), password);
      router.replace(rutaDeEntrada(nueva));
    } catch (e) {
      if (e instanceof ErrorCorreoSinVerificar) setSinVerificar(correo.trim());
      setErrorServidor(e instanceof ErrorAuth ? e.message : "Hubo un error inesperado. Inténtalo de nuevo.");
      setEnviando(false);
    }
  }

  async function entrarConGoogle(credencial: string) {
    setErrorServidor("");
    descartarAvisoLogin();
    setEnviando(true);
    try {
      router.replace(rutaDeEntrada(await iniciarSesionConGoogle(credencial)));
    } catch (e) {
      setErrorServidor(e instanceof ErrorAuth ? e.message : "Hubo un error inesperado. Inténtalo de nuevo.");
      setEnviando(false);
    }
  }

  const reducir = useReducedMotion();
  const avisoServidor = errorServidor && (
    <motion.p
      key={errorServidor}
      className={styles.aviso}
      role="alert"
      initial={reducir ? false : { x: 0 }}
      animate={{ x: [0, -8, 8, -5, 5, 0] }}
      transition={{ duration: 0.42 }}
    >
      {errorServidor}
    </motion.p>
  );

  const campos = (
    <>
      <CampoTexto
        id="correo"
        etiqueta="Correo institucional"
        tipo="email"
        autoComplete="username"
        placeholder="usuario@ucb.edu.bo"
        valor={correo}
        alCambiar={setCorreo}
        error={errores.correo}
      />
      <CampoPassword
        id="password"
        etiqueta="Contraseña"
        autoComplete="current-password"
        valor={password}
        alCambiar={setPassword}
        error={errores.password}
      />
    </>
  );

  const legal = (
    <p className={styles.legal}>
      Al continuar aceptas los{" "}
      <a href="/terminos" target="_blank" rel="noopener">
        términos y condiciones
      </a>{" "}
      y la{" "}
      <a href="/privacidad" target="_blank" rel="noopener">
        política de privacidad
      </a>
      . BREAKU solo usa tu ubicación con tu permiso y guarda el campus, nunca tus coordenadas.
    </p>
  );

  const aviso = avisoSesion && <AvisoSesion mensaje={avisoSesion} />;

  const olvide = (
    <p className={styles.pie}>
      <Link href="/olvide-contrasena">¿Olvidaste tu contraseña?</Link>
    </p>
  );

  const google = GOOGLE_CLIENT_ID ? <BotonGoogle alEntrar={entrarConGoogle} /> : null;

  return (
    <div className={sobreVideo ? `${styles.contenedor} ${styles.sobreVideo}` : styles.contenedor}>
      {comoAdmin ? (
        <>
          <motion.div
            className={styles.accesoAdmin}
            initial={reducir ? false : { opacity: 0, y: -8 }}
            animate={{ opacity: 1, y: 0 }}
            transition={{ duration: 0.3 }}
          >
            <span className={styles.escudo} aria-hidden="true">
              <IconoEscudo />
            </span>
            <div>
              <strong>Acceso de administración</strong>
              <small>Solo para cuentas con rol de administrador del campus.</small>
            </div>
          </motion.div>

          <form className={styles.formulario} onSubmit={alEnviar} noValidate>
            {aviso}
            {avisoServidor}

            {campos}

            <motion.button
              type="submit"
              className={styles.boton}
              disabled={enviando}
              whileTap={enviando ? undefined : { scale: 0.97 }}
              transition={RESORTE_TOQUE}
            >
              {enviando && <span className={styles.girando} aria-hidden="true" />}
              {enviando ? "Ingresando…" : "Ingresar al panel"}
            </motion.button>
            {olvide}
          </form>
        </>
      ) : esRegistro ? (
        <>
          {avisoServidor}
          <RegistroForm google={google} />
          {legal}
        </>
      ) : (
        <div className={styles.formulario}>
          <div className={styles.encabezado}>
            <h1 className={styles.titulo}>Entra a BREAKU</h1>
            <p className={styles.explicacion}>Con tu correo institucional o con tu Google de la universidad.</p>
          </div>

          <form className={styles.formulario} onSubmit={alEnviar} noValidate>
            {aviso}
            {avisoServidor}
            {sinVerificar && <ReenviarCorreo key={sinVerificar} correo={sinVerificar} />}
            {campos}
            <button type="submit" className={styles.boton} disabled={enviando}>
              {enviando && <span className={styles.girando} aria-hidden="true" />}
              {enviando ? "Ingresando…" : "Iniciar sesión"}
            </button>
            {olvide}
          </form>

          {google}

          <p className={styles.pie}>
            ¿No tienes cuenta? <Link href="/login?modo=registro">Crear cuenta</Link>
          </p>
          {GOOGLE_CLIENT_ID && (
            <p className={styles.pie}>
              ¿No recuerdas tu contraseña de Google?{" "}
              <a href={RECUPERAR_GOOGLE} target="_blank" rel="noopener noreferrer">
                Recupérala en Google
              </a>
            </p>
          )}
          {legal}
        </div>
      )}

      <button
        type="button"
        className={styles.cambiarAcceso}
        onClick={() => {
          setComoAdmin((v) => !v);
          descartarAvisoLogin();
          setErrorServidor("");
          setSinVerificar("");
          setErrores({});
        }}
      >
        {comoAdmin ? "← Volver al acceso de estudiantes" : "¿Administras el campus? Ingresa como administrador"}
      </button>
    </div>
  );
}
