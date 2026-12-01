"use client";

import Link from "next/link";
import { useRouter, useSearchParams } from "next/navigation";
import { Suspense, useEffect, useState, useSyncExternalStore } from "react";
import { AnimatePresence, motion, useReducedMotion } from "motion/react";
import { AvisoFlotante, useAviso } from "@/components/app/Aviso";
import EliminarCuenta from "@/components/app/EliminarCuenta";
import FondoVivo from "@/components/app/FondoVivo";
import MisReportes from "@/components/app/MisReportes";
import {
  IconoAjustes,
  IconoBandera,
  IconoCalendario,
  IconoCandado,
  IconoCheck,
  IconoPersona,
  IconoReloj,
  IconoSalir,
} from "@/components/app/Iconos";
import { Entrada, Pieza, RESORTE_TOQUE, SALIDA, seguirPuntero } from "@/components/app/Movimiento";
import { Selector } from "@/components/app/Selectores";
import { guardarConfiguracionMatching, obtenerConfiguracionMatching } from "@/lib/matching";
import { guardarConfiguracion, obtenerConfiguracion } from "@/lib/notificaciones";
import {
  LARGO_MAXIMO_REPORTE,
  LARGO_MINIMO_REPORTE,
  LugarReportable,
  MAXIMO_PENDIENTES,
  MotivoReporte,
  enviarReporte,
  listarLugaresReportables,
} from "@/lib/reportes";
import {
  CARRERAS,
  LARGO_MAXIMO_NOMBRE,
  Perfil as DatosPerfil,
  SEMESTRES,
  actualizarPerfil,
  cambiarContrasena,
  errorContrasenaNueva,
  obtenerPerfil,
} from "@/lib/perfil";
import { actualizarNombreSesion, cerrarSesion, descartarAvisoCuenta, tomarAvisoCuenta } from "@/services/authService";
import { iniciales } from "@/lib/iniciales";
import { useSesion } from "@/lib/useSesion";
import estilos from "./perfil.module.css";

type Pestana = "informacion" | "ajustes" | "seguridad" | "reportar" | "mis-reportes";

const TIPOS_REPORTE = [
  { valor: "ERROR_APP", etiqueta: "Algo no funciona" },
  { valor: "LUGAR_INCORRECTO", etiqueta: "Información incorrecta de un lugar" },
  { valor: "SUGERENCIA", etiqueta: "Sugerencia" },
];

const PESTANAS: { id: Pestana; nombre: string; corto: string; Icono: typeof IconoPersona }[] = [
  { id: "informacion", nombre: "Información personal", corto: "Datos", Icono: IconoPersona },
  { id: "ajustes", nombre: "Ajustes", corto: "Ajustes", Icono: IconoAjustes },
  { id: "seguridad", nombre: "Seguridad", corto: "Seguridad", Icono: IconoCandado },
  { id: "reportar", nombre: "Reportar", corto: "Reportar", Icono: IconoBandera },
  // HU27: el seguimiento de lo que reportó, con la respuesta del admin. La campanita lleva aquí (?pestana=mis-reportes).
  { id: "mis-reportes", nombre: "Mis reportes", corto: "Mis reportes", Icono: IconoReloj },
];

const esPestana = (valor: string | null): valor is Pestana => PESTANAS.some((p) => p.id === valor);
const sinSuscripcion = () => () => {};

/** useSearchParams necesita un Suspense alrededor para que la página se pueda prerenderizar. */
export default function PaginaPerfil() {
  return (
    <Suspense fallback={null}>
      <Perfil />
    </Suspense>
  );
}

function Perfil() {
  const router = useRouter();
  const parametros = useSearchParams();
  const pestanaPedida = parametros.get("pestana");
  const reporteDestacado = Number(parametros.get("reporte")) || null;
  const { sesion } = useSesion();
  const aviso = useAviso();
  const reducir = useReducedMotion();
  const [pestana, setPestana] = useState<Pestana>(esPestana(pestanaPedida) ? pestanaPedida : "informacion");
  const [pestanaDeUrl, setPestanaDeUrl] = useState(pestanaPedida);
  // Si la campanita abre «Mis reportes» con el perfil ya abierto, cambia de pestaña igual.
  if (pestanaPedida !== pestanaDeUrl) {
    setPestanaDeUrl(pestanaPedida);
    if (esPestana(pestanaPedida)) setPestana(pestanaPedida);
  }
  const [perfil, setPerfil] = useState<DatosPerfil | null>(null);
  const [errorPerfil, setErrorPerfil] = useState("");
  const [contrasenaActual, setContrasenaActual] = useState("");
  const [contrasenaNueva, setContrasenaNueva] = useState("");
  const [contrasenaConfirmacion, setContrasenaConfirmacion] = useState("");
  const [errorContrasena, setErrorContrasena] = useState("");
  const [guardandoContrasena, setGuardandoContrasena] = useState(false);
  // Al entrar con Google se descartó la contraseña no verificada: se explica una vez, arriba de Seguridad.
  const avisoCuenta = useSyncExternalStore(sinSuscripcion, tomarAvisoCuenta, () => "");
  const [avisoCuentaVisto, setAvisoCuentaVisto] = useState(false);
  const cerrarAvisoCuenta = () => {
    descartarAvisoCuenta();
    setAvisoCuentaVisto(true);
  };
  const avisoCuentaVisible = avisoCuenta && !avisoCuentaVisto && (
    <div className={estilos.avisoCuenta} role="status">
      <p>{avisoCuenta}</p>
      <button type="button" className={estilos.enlaceTexto} onClick={cerrarAvisoCuenta}>
        Entendido
      </button>
    </div>
  );
  const [nombre, setNombre] = useState("");
  const [carrera, setCarrera] = useState("");
  const [semestre, setSemestre] = useState("");
  const [errorNombre, setErrorNombre] = useState("");
  const [errorGuardar, setErrorGuardar] = useState("");
  const [guardandoPerfil, setGuardandoPerfil] = useState(false);
  const [avisosActivos, setAvisosActivos] = useState<boolean | null>(null);
  const [errorAvisos, setErrorAvisos] = useState("");
  const [guardandoAvisos, setGuardandoAvisos] = useState(false);
  const [tipoReporte, setTipoReporte] = useState<MotivoReporte>("ERROR_APP");
  const [textoReporte, setTextoReporte] = useState("");
  const [errorReporte, setErrorReporte] = useState("");
  // El lugar solo se pide con «Información incorrecta de un lugar»; la lista se trae la primera vez que hace falta.
  const [lugaresReportables, setLugaresReportables] = useState<LugarReportable[] | null>(null);
  const [lugarReporte, setLugarReporte] = useState("");
  const [enviandoReporte, setEnviandoReporte] = useState(false);
  const [visibleMatching, setVisibleMatching] = useState<boolean | null>(null);
  const [errorMatching, setErrorMatching] = useState("");
  const [guardandoMatching, setGuardandoMatching] = useState(false);

  useEffect(() => {
    if (!sesion) return;
    let activo = true;
    obtenerPerfil()
      .then((datos) => {
        if (!activo) return;
        setPerfil(datos);
        setNombre(datos.nombre);
        setCarrera(datos.carrera ?? "");
        setSemestre(datos.semestre ? String(datos.semestre) : "");
      })
      .catch((e: Error) => {
        if (activo) setErrorPerfil(e.message);
      });
    return () => {
      activo = false;
    };
  }, [sesion]);

  const hayCambios =
    perfil !== null &&
    (nombre.trim() !== perfil.nombre || (carrera || null) !== perfil.carrera || (semestre ? Number(semestre) : null) !== perfil.semestre);

  async function guardarPerfil(e: React.FormEvent) {
    e.preventDefault();
    setErrorGuardar("");
    const limpio = nombre.trim();
    if (!limpio) return setErrorNombre("Tu nombre es obligatorio.");
    if (limpio.length > LARGO_MAXIMO_NOMBRE) return setErrorNombre(`Tu nombre puede tener hasta ${LARGO_MAXIMO_NOMBRE} caracteres.`);
    setErrorNombre("");
    setGuardandoPerfil(true);
    try {
      const nuevo = await actualizarPerfil({ nombre: limpio, carrera: carrera || null, semestre: semestre ? Number(semestre) : null });
      setPerfil(nuevo);
      setNombre(nuevo.nombre);
      actualizarNombreSesion(nuevo.nombre);
      aviso.mostrar("Tu perfil se actualizó.");
    } catch (err) {
      setErrorGuardar((err as Error).message);
    } finally {
      setGuardandoPerfil(false);
    }
  }

  useEffect(() => {
    if (!sesion) return;
    let activo = true;
    obtenerConfiguracion()
      .then((c) => {
        if (activo) setAvisosActivos(c.notificacionesActivas);
      })
      .catch((e: Error) => {
        if (activo) setErrorAvisos(e.message);
      });
    return () => {
      activo = false;
    };
  }, [sesion]);

  async function cambiarAvisos(valor: boolean) {
    setGuardandoAvisos(true);
    setErrorAvisos("");
    try {
      const c = await guardarConfiguracion({ notificacionesActivas: valor });
      setAvisosActivos(c.notificacionesActivas);
    } catch (e) {
      setErrorAvisos((e as Error).message);
    } finally {
      setGuardandoAvisos(false);
    }
  }

  useEffect(() => {
    if (!sesion) return;
    let activo = true;
    obtenerConfiguracionMatching()
      .then((c) => {
        if (activo) setVisibleMatching(c.visible);
      })
      .catch((e: Error) => {
        if (activo) setErrorMatching(e.message);
      });
    return () => {
      activo = false;
    };
  }, [sesion]);

  async function cambiarMatching(valor: boolean) {
    setGuardandoMatching(true);
    setErrorMatching("");
    try {
      const c = await guardarConfiguracionMatching(valor);
      setVisibleMatching(c.visible);
    } catch (e) {
      setErrorMatching((e as Error).message);
    } finally {
      setGuardandoMatching(false);
    }
  }

  function salir() {
    cerrarSesion();
    router.replace("/login");
  }

  const usuario = sesion?.usuario;
  const actual = PESTANAS.find((p) => p.id === pestana)!;

  return (
    <Entrada as="main" className={estilos.pagina}>
      <Pieza as="header" className={estilos.cabecera} onPointerMove={seguirPuntero}>
        <FondoVivo />
        <motion.div
          className={estilos.avatar}
          aria-hidden="true"
          initial={reducir ? false : { scale: 0.8, rotate: -12 }}
          animate={{ scale: 1, rotate: 0 }}
          transition={{ type: "spring", stiffness: 260, damping: 16, delay: 0.15 }}
        >
          {iniciales(usuario?.nombre ?? "")}
        </motion.div>
        <div className={estilos.datos}>
          <h1 className={estilos.nombre}>{usuario?.nombre}</h1>
          <p className={estilos.correo}>{usuario?.correo}</p>
          <div className={estilos.insignias}>
            {/* Solo Google comprueba que el correo es de la persona: sin Google, la cuenta no está verificada. */}
            {perfil?.conGoogle && (
              <span className={estilos.verificado} title="Google comprobó que este correo institucional es tuyo">
                <IconoCheck tamano={14} /> Verificado con Google
              </span>
            )}
            {perfil?.carrera && <span className={estilos.insignia}>{perfil.carrera}</span>}
            {perfil?.semestre && <span className={estilos.insignia}>Semestre {perfil.semestre}</span>}
          </div>
        </div>
      </Pieza>

      <Pieza>
        <div className={estilos.pestanas} role="tablist" aria-label="Secciones del perfil">
          {PESTANAS.map(({ id, nombre: etiqueta, corto, Icono }) => (
            <motion.button
              key={id}
              type="button"
              role="tab"
              aria-selected={pestana === id}
              title={etiqueta}
              className={pestana === id ? estilos.pestanaActiva : estilos.pestana}
              onClick={() => setPestana(id)}
              whileTap={{ scale: 0.95 }}
              transition={RESORTE_TOQUE}
            >
              {pestana === id && (
                <motion.span
                  layoutId="pestana-perfil"
                  className={estilos.pastilla}
                  transition={reducir ? { duration: 0 } : { type: "spring", stiffness: 420, damping: 34 }}
                />
              )}
              <span className={estilos.textoPestana}>
                <Icono tamano={18} />
                <span>{corto}</span>
              </span>
            </motion.button>
          ))}
        </div>
      </Pieza>

      <Pieza>
        <AnimatePresence mode="wait" initial={false}>
          <motion.section
            key={pestana}
            className={estilos.panel}
            role="tabpanel"
            aria-label={actual.nombre}
            initial={reducir ? false : { opacity: 0, y: 12, filter: "blur(4px)" }}
            animate={{ opacity: 1, y: 0, filter: "blur(0px)" }}
            exit={reducir ? undefined : { opacity: 0, y: -8, filter: "blur(4px)" }}
            transition={{ duration: 0.28, ease: SALIDA }}
          >
            {pestana === "informacion" && (
              <form className={estilos.formulario} onSubmit={(e) => void guardarPerfil(e)} noValidate>
                <h2 className={estilos.seccion}>Información personal</h2>
                {errorPerfil && (
                  <p className={estilos.error} role="alert">
                    {errorPerfil}
                  </p>
                )}
                {errorGuardar && (
                  <motion.p
                    key={errorGuardar}
                    className={estilos.error}
                    role="alert"
                    initial={reducir ? false : { x: 0 }}
                    animate={{ x: [0, -8, 8, -5, 5, 0] }}
                    transition={{ duration: 0.42 }}
                  >
                    {errorGuardar}
                  </motion.p>
                )}
                <label className={estilos.campo}>
                  Nombre completo
                  <input
                    value={nombre}
                    onChange={(e) => {
                      setNombre(e.target.value);
                      if (errorNombre) setErrorNombre("");
                    }}
                    autoComplete="name"
                    maxLength={LARGO_MAXIMO_NOMBRE}
                    disabled={!perfil}
                    aria-invalid={!!errorNombre}
                    aria-describedby={errorNombre ? "error-nombre" : undefined}
                  />
                  {errorNombre && (
                    <motion.small
                      key={errorNombre}
                      id="error-nombre"
                      className={estilos.errorCampo}
                      initial={reducir ? false : { x: 0 }}
                      animate={{ x: [0, -6, 6, -3, 3, 0] }}
                      transition={{ duration: 0.4 }}
                    >
                      {errorNombre}
                    </motion.small>
                  )}
                </label>
                <label className={estilos.campo}>
                  Correo institucional
                  <input value={perfil?.correo ?? usuario?.correo ?? ""} disabled readOnly />
                  <small>Tu correo institucional y tu rol no se pueden cambiar.</small>
                </label>
                <div className={estilos.fila}>
                  <div className={estilos.campo}>
                    Carrera
                    <Selector
                      valor={carrera}
                      etiqueta="Carrera"
                      deshabilitado={!perfil}
                      onCambio={setCarrera}
                      opciones={[
                        { valor: "", etiqueta: "Sin especificar" },
                        ...(carrera && !CARRERAS.includes(carrera) ? [{ valor: carrera, etiqueta: carrera }] : []),
                        ...CARRERAS.map((c) => ({ valor: c, etiqueta: c })),
                      ]}
                    />
                  </div>
                  <div className={estilos.campo}>
                    Semestre
                    <Selector
                      valor={semestre}
                      etiqueta="Semestre"
                      deshabilitado={!perfil}
                      onCambio={setSemestre}
                      opciones={[{ valor: "", etiqueta: "Sin especificar" }, ...SEMESTRES.map((s) => ({ valor: String(s), etiqueta: `${s}.° semestre` }))]}
                    />
                  </div>
                </div>
                <div className={estilos.acciones}>
                  <button type="submit" className={estilos.primario} disabled={!hayCambios || guardandoPerfil}>
                    {guardandoPerfil ? "Guardando…" : "Guardar cambios"}
                  </button>
                  <Link href="/horario" className={estilos.secundario}>
                    <IconoCalendario tamano={18} /> Editar mi horario
                  </Link>
                </div>
              </form>
            )}

            {pestana === "ajustes" && (
              <div className={estilos.formulario}>
                <h2 className={estilos.seccion}>Ajustes</h2>
                <label className={estilos.interruptor}>
                  <span className={estilos.interruptorTexto}>
                    <strong>Avisos de puente disponible</strong>
                    <small>Te avisamos cuando empieza un hueco libre entre clases.</small>
                  </span>
                  <input
                    type="checkbox"
                    role="switch"
                    className={estilos.oculto}
                    checked={avisosActivos ?? false}
                    disabled={avisosActivos === null || guardandoAvisos}
                    onChange={(e) => cambiarAvisos(e.target.checked)}
                  />
                  <span className={avisosActivos ? estilos.rielActivo : estilos.riel} aria-hidden="true">
                    <motion.span
                      className={estilos.perilla}
                      animate={{ x: avisosActivos ? 22 : 0 }}
                      transition={reducir ? { duration: 0 } : { type: "spring", stiffness: 600, damping: 30 }}
                    />
                  </span>
                </label>
                {errorAvisos && (
                  <motion.p
                    className={estilos.error}
                    role="alert"
                    initial={reducir ? false : { x: 0 }}
                    animate={{ x: [0, -8, 8, -5, 5, 0] }}
                    transition={{ duration: 0.42 }}
                  >
                    {errorAvisos}
                  </motion.p>
                )}
                <label className={estilos.interruptor}>
                  <span className={estilos.interruptorTexto}>
                    <strong>Dejar que compañeros con tiempo compatible me encuentren</strong>
                    <small>Tus compañeros de campus verán tu nombre, tu carrera y el tramo libre que comparten. Nunca tu correo.</small>
                  </span>
                  <input
                    type="checkbox"
                    role="switch"
                    className={estilos.oculto}
                    checked={visibleMatching ?? false}
                    disabled={visibleMatching === null || guardandoMatching}
                    onChange={(e) => cambiarMatching(e.target.checked)}
                  />
                  <span className={visibleMatching ? estilos.rielActivo : estilos.riel} aria-hidden="true">
                    <motion.span
                      className={estilos.perilla}
                      animate={{ x: visibleMatching ? 22 : 0 }}
                      transition={reducir ? { duration: 0 } : { type: "spring", stiffness: 600, damping: 30 }}
                    />
                  </span>
                </label>
                {errorMatching && (
                  <motion.p
                    className={estilos.error}
                    role="alert"
                    initial={reducir ? false : { x: 0 }}
                    animate={{ x: [0, -8, 8, -5, 5, 0] }}
                    transition={{ duration: 0.42 }}
                  >
                    {errorMatching}
                  </motion.p>
                )}
                <Link href="/configuracion/ubicacion" className={estilos.secundario}>
                  <IconoAjustes tamano={18} /> Configurar campus y permiso de ubicación
                </Link>
                <button type="button" className={estilos.salir} onClick={salir}>
                  <IconoSalir tamano={18} /> Cerrar sesión
                </button>
              </div>
            )}

            {pestana === "seguridad" && perfil?.usaContrasena === false && (
              // Los estudiantes entran solo con Google: no hay contraseña de BREAKU que cambiar ni recuperar.
              <section className={estilos.formulario}>
                <h2 className={estilos.seccion}>Seguridad</h2>
                {avisoCuentaVisible}
                <p className={estilos.nota}>
                  Entras con tu Google institucional ({perfil.correo}). BREAKU no usa una contraseña aparte: tu acceso lo
                  protege Google, con su verificación en dos pasos y sus avisos de inicio de sesión.
                </p>
                <p className={estilos.nota}>
                  ¿Olvidaste la contraseña de tu correo?{" "}
                  <a href="https://accounts.google.com/signin/recovery" target="_blank" rel="noopener noreferrer">
                    Recupérala en Google
                  </a>
                  . Si usas una computadora compartida, cierra también tu sesión de Google al terminar.
                </p>
              </section>
            )}

            {pestana === "seguridad" && perfil && perfil.usaContrasena !== false && (
              <form
                className={estilos.formulario}
                noValidate
                onSubmit={async (e) => {
                  e.preventDefault();
                  if (!perfil || guardandoContrasena) return;
                  const tieneContrasena = perfil.tieneContrasena !== false;
                  if (tieneContrasena && !contrasenaActual) return setErrorContrasena("Escribe tu contraseña actual.");
                  const error = errorContrasenaNueva(contrasenaNueva, contrasenaConfirmacion);
                  if (error) return setErrorContrasena(error);
                  setErrorContrasena("");
                  setGuardandoContrasena(true);
                  try {
                    await cambiarContrasena(tieneContrasena ? contrasenaActual : null, contrasenaNueva, contrasenaConfirmacion);
                    setPerfil({ ...perfil, tieneContrasena: true });
                    setContrasenaActual("");
                    setContrasenaNueva("");
                    setContrasenaConfirmacion("");
                    cerrarAvisoCuenta();
                    aviso.mostrar(tieneContrasena ? "Tu contraseña se cambió." : "Listo: ya puedes entrar también con tu correo y contraseña.");
                  } catch (err) {
                    setErrorContrasena(err instanceof Error ? err.message : "No pudimos cambiar la contraseña. Inténtalo de nuevo.");
                  } finally {
                    setGuardandoContrasena(false);
                  }
                }}
              >
                <h2 className={estilos.seccion}>Seguridad</h2>
                {avisoCuentaVisible}
                {perfil?.conGoogle && (
                  <p className={estilos.nota}>
                    Tu cuenta está enlazada con Google: puedes entrar con «Continuar con Google»
                    {perfil.tieneContrasena === false ? "." : " o con tu correo y contraseña."}
                  </p>
                )}
                {perfil?.tieneContrasena === false ? (
                  <p className={estilos.nota}>
                    Todavía no tienes contraseña. Crea una si también quieres entrar con tu correo institucional.
                  </p>
                ) : (
                  <label className={estilos.campo}>
                    Contraseña actual
                    <input
                      type="password"
                      autoComplete="current-password"
                      value={contrasenaActual}
                      onChange={(e) => setContrasenaActual(e.target.value)}
                      disabled={!perfil}
                    />
                  </label>
                )}
                <label className={estilos.campo}>
                  Nueva contraseña
                  <input
                    type="password"
                    autoComplete="new-password"
                    value={contrasenaNueva}
                    onChange={(e) => setContrasenaNueva(e.target.value)}
                    aria-describedby="reglas-contrasena"
                    disabled={!perfil}
                  />
                  <small id="reglas-contrasena">Al menos 8 caracteres, con una letra y un número.</small>
                </label>
                <label className={estilos.campo}>
                  Confirmar nueva contraseña
                  <input
                    type="password"
                    autoComplete="new-password"
                    value={contrasenaConfirmacion}
                    onChange={(e) => setContrasenaConfirmacion(e.target.value)}
                    disabled={!perfil}
                  />
                </label>
                {errorContrasena && (
                  <motion.p
                    key={errorContrasena}
                    className={estilos.errorCampo}
                    role="alert"
                    initial={reducir ? false : { x: 0 }}
                    animate={{ x: [0, -8, 8, -5, 5, 0] }}
                    transition={{ duration: 0.42 }}
                  >
                    {errorContrasena}
                  </motion.p>
                )}
                <button
                  type="submit"
                  className={estilos.primario}
                  disabled={!perfil || guardandoContrasena || !contrasenaNueva || !contrasenaConfirmacion}
                >
                  {guardandoContrasena
                    ? "Guardando…"
                    : perfil?.tieneContrasena === false
                      ? "Crear contraseña"
                      : "Cambiar contraseña"}
                </button>
              </form>
            )}

            {pestana === "seguridad" && perfil && <EliminarCuenta perfil={perfil} />}

            {pestana === "reportar" && (
              <form
                className={estilos.formulario}
                noValidate
                onSubmit={async (e) => {
                  e.preventDefault();
                  if (enviandoReporte) return;
                  const limpio = textoReporte.trim();
                  const conLugar = tipoReporte === "LUGAR_INCORRECTO";
                  if (conLugar && !lugarReporte) return setErrorReporte("Elige el lugar que tiene la información incorrecta.");
                  if (limpio.length < LARGO_MINIMO_REPORTE) return setErrorReporte("Cuéntanos un poco más: al menos 10 caracteres.");
                  if (limpio.length > LARGO_MAXIMO_REPORTE) return setErrorReporte(`Máximo ${LARGO_MAXIMO_REPORTE} caracteres.`);
                  setErrorReporte("");
                  setEnviandoReporte(true);
                  try {
                    await enviarReporte(tipoReporte, limpio, { lugarId: conLugar ? Number(lugarReporte) : null });
                    setTextoReporte("");
                    setLugarReporte("");
                    aviso.mostrar("¡Gracias! Puedes seguirlo en Mis reportes.");
                  } catch (err) {
                    setErrorReporte((err as Error).message);
                  } finally {
                    setEnviandoReporte(false);
                  }
                }}
              >
                <h2 className={estilos.seccion}>Reportar un problema</h2>
                <div className={estilos.campo}>
                  Tipo de reporte
                  <Selector
                    valor={tipoReporte}
                    opciones={TIPOS_REPORTE}
                    onCambio={(v) => {
                      setTipoReporte(v as MotivoReporte);
                      if (errorReporte) setErrorReporte("");
                      if (v === "LUGAR_INCORRECTO" && lugaresReportables === null)
                        void listarLugaresReportables().then(setLugaresReportables).catch(() => setLugaresReportables([]));
                    }}
                    etiqueta="Tipo de reporte"
                  />
                </div>
                {tipoReporte === "LUGAR_INCORRECTO" && (
                  <div className={estilos.campo}>
                    Lugar
                    <Selector
                      valor={lugarReporte}
                      opciones={(lugaresReportables ?? []).map((l) => ({ valor: String(l.id), etiqueta: l.nombre }))}
                      onCambio={(v) => {
                        setLugarReporte(v);
                        if (errorReporte) setErrorReporte("");
                      }}
                      etiqueta="Lugar"
                      placeholder={lugaresReportables === null ? "Cargando lugares…" : "Elige el lugar"}
                      deshabilitado={lugaresReportables === null}
                    />
                  </div>
                )}
                <label className={estilos.campo}>
                  Cuéntanos qué pasó
                  <textarea
                    rows={4}
                    value={textoReporte}
                    maxLength={LARGO_MAXIMO_REPORTE}
                    placeholder="Ej: la cafetería figura abierta, pero cierra a las 15:00."
                    aria-invalid={!!errorReporte}
                    aria-describedby="contador-reporte"
                    onChange={(e) => {
                      setTextoReporte(e.target.value);
                      if (errorReporte) setErrorReporte("");
                    }}
                  />
                  <span className={estilos.pieCampo}>
                    {errorReporte ? (
                      <motion.small
                        key={errorReporte}
                        className={estilos.errorCampo}
                        role="alert"
                        initial={reducir ? false : { x: 0 }}
                        animate={{ x: [0, -6, 6, -3, 3, 0] }}
                        transition={{ duration: 0.4 }}
                      >
                        {errorReporte}
                      </motion.small>
                    ) : (
                      <small>Un aviso breve y concreto.</small>
                    )}
                    <small
                      id="contador-reporte"
                      className={textoReporte.length >= LARGO_MAXIMO_REPORTE * 0.9 ? estilos.contadorLimite : estilos.contador}
                    >
                      {textoReporte.length}/{LARGO_MAXIMO_REPORTE}
                    </small>
                  </span>
                </label>
                <button type="submit" className={estilos.primario} disabled={enviandoReporte}>
                  {enviandoReporte ? "Enviando…" : "Enviar reporte"}
                </button>
                <p className={estilos.notaReporte}>
                  Puedes tener hasta {MAXIMO_PENDIENTES} reportes en revisión. Sigue su estado y la respuesta del equipo en{" "}
                  <button type="button" className={estilos.enlaceTexto} onClick={() => setPestana("mis-reportes")}>
                    Mis reportes
                  </button>
                  .
                </p>
              </form>
            )}

            {pestana === "mis-reportes" && (
              <MisReportes destacado={reporteDestacado} onReportar={() => setPestana("reportar")} />
            )}
          </motion.section>
        </AnimatePresence>
      </Pieza>

      <AvisoFlotante texto={aviso.texto} />
    </Entrada>
  );
}
