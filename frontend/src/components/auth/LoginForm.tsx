"use client";

import { useRouter } from "next/navigation";
import { motion, useReducedMotion } from "motion/react";
import { useEffect, useState, useSyncExternalStore } from "react";
import { RESORTE_TOQUE } from "@/components/app/Movimiento";
import {
  ErrorAuth,
  iniciarSesion,
  iniciarSesionAdmin,
  iniciarSesionConGoogle,
  obtenerSesion,
  rutaDeEntrada,
  suscribirSesion,
  tomarAvisoLogin,
} from "@/services/authService";
import { validarLogin } from "@/lib/reglasLogin";
import BotonGoogle, { GOOGLE_CLIENT_ID } from "./BotonGoogle";
import { Ojo, OjoTachado } from "./Iconos";
import styles from "./LoginForm.module.css";

const sinSuscripcion = () => () => {};

const FORMATO_CORREO = /^[^\s@]+@[^\s@]+\.[^\s@]+$/;
const DOMINIO_INSTITUCIONAL = "@ucb.edu.bo";

// Los estudiantes entran solo con Google: BREAKU no guarda ni recupera sus contraseñas (eso lo hace Google).
// En desarrollo, el acceso con contraseña también acepta a los estudiantes de prueba (el backend hace lo mismo).
const EN_DESARROLLO = process.env.NODE_ENV === "development";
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

type PropsCampoPassword = {
  id: string;
  etiqueta: string;
  autoComplete: string;
  valor: string;
  alCambiar: (valor: string) => void;
  error?: string;
};

function CampoPassword({ id, etiqueta, autoComplete, valor, alCambiar, error }: PropsCampoPassword) {
  const [ver, setVer] = useState(false);
  return (
    <div className={styles.campo}>
      <label htmlFor={id}>{etiqueta}</label>
      <div className={styles.conBoton}>
        <input
          id={id}
          type={ver ? "text" : "password"}
          autoComplete={autoComplete}
          value={valor}
          onChange={(e) => alCambiar(e.target.value)}
          aria-invalid={error ? true : undefined}
          aria-describedby={error ? `error-${id}` : undefined}
        />
        <button
          type="button"
          className={styles.ojo}
          onClick={() => setVer((v) => !v)}
          aria-label={ver ? "Ocultar contraseña" : "Mostrar contraseña"}
          aria-pressed={ver}
        >
          {ver ? <OjoTachado /> : <Ojo />}
        </button>
      </div>
      {error && (
        <span id={`error-${id}`} className={styles.errorCampo}>
          {error}
        </span>
      )}
    </div>
  );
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

  const esRegistro = modoInicial === "registro";

  useEffect(() => {
    if (sesion) router.replace(rutaDeEntrada(sesion));
  }, [sesion, router]);

  // HU28: si el servidor cortó la sesión por una sanción, se explica aquí hasta que la persona vuelva a intentar.
  const avisoSesion = useSyncExternalStore(sinSuscripcion, tomarAvisoLogin, () => "");
  const [avisoSesionVisto, setAvisoSesionVisto] = useState(false);
  const mensajeServidor = errorServidor || (avisoSesionVisto ? "" : avisoSesion);

  async function alEnviar(evento: React.FormEvent) {
    evento.preventDefault();
    setErrorServidor("");
    setAvisoSesionVisto(true);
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
      const nueva = EN_DESARROLLO
        ? await iniciarSesion(correo.trim(), password)
        : await iniciarSesionAdmin(correo.trim(), password);
      router.replace(rutaDeEntrada(nueva));
    } catch (e) {
      setErrorServidor(e instanceof ErrorAuth ? e.message : "Hubo un error inesperado. Inténtalo de nuevo.");
      setEnviando(false);
    }
  }

  async function entrarConGoogle(credencial: string) {
    setErrorServidor("");
    setAvisoSesionVisto(true);
    setEnviando(true);
    try {
      router.replace(rutaDeEntrada(await iniciarSesionConGoogle(credencial)));
    } catch (e) {
      setErrorServidor(e instanceof ErrorAuth ? e.message : "Hubo un error inesperado. Inténtalo de nuevo.");
      setEnviando(false);
    }
  }

  const reducir = useReducedMotion();
  const avisoServidor = mensajeServidor && (
    <motion.p
      key={mensajeServidor}
      className={styles.aviso}
      role="alert"
      initial={reducir ? false : { x: 0 }}
      animate={{ x: [0, -8, 8, -5, 5, 0] }}
      transition={{ duration: 0.42 }}
    >
      {mensajeServidor}
    </motion.p>
  );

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
              <small>
                {EN_DESARROLLO
                  ? "En desarrollo también entran aquí los estudiantes de prueba."
                  : "Solo para cuentas con rol de administrador del campus."}
              </small>
            </div>
          </motion.div>

          <form className={styles.formulario} onSubmit={alEnviar} noValidate>
            {avisoServidor}

            <div className={styles.campo}>
              <label htmlFor="correo">Correo institucional</label>
              <input
                id="correo"
                type="email"
                autoComplete="username"
                placeholder="usuario@ucb.edu.bo"
                value={correo}
                onChange={(e) => setCorreo(e.target.value)}
                aria-invalid={errores.correo ? true : undefined}
                aria-describedby={errores.correo ? "error-correo" : undefined}
              />
              {errores.correo && (
                <span id="error-correo" className={styles.errorCampo}>
                  {errores.correo}
                </span>
              )}
            </div>

            <CampoPassword
              id="password"
              etiqueta="Contraseña"
              autoComplete="current-password"
              valor={password}
              alCambiar={setPassword}
              error={errores.password}
            />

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
          </form>
        </>
      ) : (
        <div className={styles.formulario}>
          <div className={styles.encabezado}>
            <h1 className={styles.titulo}>{esRegistro ? "Crea tu cuenta" : "Entra a BREAKU"}</h1>
            <p className={styles.explicacion}>
              {esRegistro
                ? "Usa tu Google institucional: así comprobamos que el correo @ucb.edu.bo es tuyo. No necesitas otra contraseña."
                : "Con tu Google institucional. Si es tu primera vez, tu cuenta se crea al instante."}
            </p>
          </div>

          {avisoServidor}

          {GOOGLE_CLIENT_ID ? (
            <BotonGoogle alEntrar={entrarConGoogle} solo />
          ) : (
            <p className={styles.aviso} role="status">
              El acceso con Google no está disponible en este momento. Inténtalo más tarde.
            </p>
          )}

          <p className={styles.pie}>
            ¿No recuerdas tu contraseña de Google?{" "}
            <a href={RECUPERAR_GOOGLE} target="_blank" rel="noopener noreferrer">
              Recupérala en Google
            </a>
          </p>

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
        </div>
      )}

      <button
        type="button"
        className={styles.cambiarAcceso}
        onClick={() => {
          setComoAdmin((v) => !v);
          setErrorServidor("");
          setErrores({});
        }}
      >
        {comoAdmin ? "← Volver al acceso de estudiantes" : "¿Administras el campus? Ingresa como administrador"}
      </button>
    </div>
  );
}
