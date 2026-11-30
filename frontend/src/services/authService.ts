import { API_URL } from "@/lib/config";
import { mensajeDeLoginBloqueado } from "@/lib/reglasUsuarios";

export type Rol = "ESTUDIANTE" | "ADMIN";
export type UsuarioSesion = { id: number; nombre: string; correo: string; rol?: Rol };
export type Sesion = { token: string; usuario: UsuarioSesion };

const CLAVE_SESION = "breaku.sesion";

let sesion: Sesion | null = null;
let cargada = false;
const oyentes = new Set<() => void>();

function avisar() {
  oyentes.forEach((oyente) => oyente());
}

function expiracionMs(token: string): number | null {
  try {
    const payload = token.split(".")[1];
    const json = atob(payload.replace(/-/g, "+").replace(/_/g, "/"));
    const { exp } = JSON.parse(json) as { exp?: unknown };
    return typeof exp === "number" ? exp * 1000 : null;
  } catch {
    return null;
  }
}

function leerCarga(token: string): Record<string, unknown> | null {
  try {
    const payload = token.split(".")[1];
    return JSON.parse(atob(payload.replace(/-/g, "+").replace(/_/g, "/"))) as Record<string, unknown>;
  } catch {
    return null;
  }
}

// «¿Olvidaste tu contraseña?»: el backend deja cambiarla sin la actual hasta 15 minutos después de entrar con Google
// (claim entro_con_google; ReglasCuenta.PuedeCambiarSinActual). El frontend solo decide si muestra el campo.
export const MINUTOS_PARA_CAMBIAR_SIN_ACTUAL = 15;

/** True si esta sesión se abrió con Google hace 15 minutos o menos. */
export function puedeCambiarSinActual(ahora = Date.now()): boolean {
  const token = obtenerSesion()?.token;
  const entro = token ? leerCarga(token)?.entro_con_google : undefined;
  const ms = typeof entro === "number" ? entro * 1000 : typeof entro === "string" ? Number(entro) * 1000 : NaN;
  return Number.isFinite(ms) && ms <= ahora + 60_000 && ahora - ms <= MINUTOS_PARA_CAMBIAR_SIN_ACTUAL * 60_000;
}

function tokenVigente(token: string): boolean {
  const exp = expiracionMs(token);
  return exp === null || exp > Date.now();
}

function leerAlmacen(): Sesion | null {
  try {
    const crudo = window.sessionStorage.getItem(CLAVE_SESION);
    if (!crudo) return null;
    const guardada = JSON.parse(crudo) as Sesion;
    if (!guardada?.token || !guardada?.usuario || !tokenVigente(guardada.token)) {
      window.sessionStorage.removeItem(CLAVE_SESION);
      return null;
    }
    return guardada;
  } catch {
    return null;
  }
}

function escribirAlmacen(nueva: Sesion | null) {
  try {
    if (nueva) window.sessionStorage.setItem(CLAVE_SESION, JSON.stringify(nueva));
    else window.sessionStorage.removeItem(CLAVE_SESION);
  } catch {
  }
}

function establecerSesion(nueva: Sesion | null) {
  sesion = nueva;
  cargada = true;
  escribirAlmacen(nueva);
  avisar();
}

export function suscribirSesion(oyente: () => void): () => void {
  oyentes.add(oyente);
  return () => {
    oyentes.delete(oyente);
  };
}

export function obtenerSesion(): Sesion | null {
  if (!cargada && typeof window !== "undefined") {
    sesion = leerAlmacen();
    cargada = true;
  }
  return sesion;
}

export const obtenerToken = (): string | null => obtenerSesion()?.token ?? null;

export const esAdmin = (s: Sesion | null): boolean => s?.usuario.rol === "ADMIN";

// Si al entrar con Google se descartó la contraseña no verificada, se entra directo a Seguridad para crear otra.
export const rutaDeEntrada = (s: Sesion | null): string =>
  esAdmin(s) ? "/admin/inicio" : hayAvisoCuenta() ? RUTA_AVISO_CUENTA : "/inicio";

export function actualizarNombreSesion(nombre: string) {
  const actual = obtenerSesion();
  if (actual) establecerSesion({ ...actual, usuario: { ...actual.usuario, nombre } });
}

export function cerrarSesion() {
  establecerSesion(null);
}

export class ErrorAuth extends Error {}

// HU28: si el servidor corta la sesión por una sanción, el motivo se guarda aquí para mostrarlo una sola vez en el login.
const CLAVE_AVISO_LOGIN = "breaku.aviso_login";

export function guardarAvisoLogin(mensaje: string) {
  avisoLeido = null;
  try {
    window.sessionStorage.setItem(CLAVE_AVISO_LOGIN, mensaje);
  } catch {
  }
}

let avisoLeido: string | null = null;

/** Lee (y borra del almacén) el aviso pendiente; mientras la página siga abierta devuelve siempre el mismo texto. */
export function tomarAvisoLogin(): string {
  if (avisoLeido !== null) return avisoLeido;
  try {
    avisoLeido = window.sessionStorage.getItem(CLAVE_AVISO_LOGIN) ?? "";
    window.sessionStorage.removeItem(CLAVE_AVISO_LOGIN);
  } catch {
    avisoLeido = "";
  }
  return avisoLeido;
}

// Aviso que trae la respuesta de Google (hoy: se descartó la contraseña con la que alguien registró este correo sin
// verificarlo). Se muestra una vez en Perfil → Seguridad, que es donde se crea la contraseña nueva.
const CLAVE_AVISO_CUENTA = "breaku.aviso_cuenta";
export const RUTA_AVISO_CUENTA = "/perfil?pestana=seguridad";

function guardarAvisoCuenta(mensaje: string) {
  avisoCuentaLeido = null;
  try {
    window.sessionStorage.setItem(CLAVE_AVISO_CUENTA, mensaje);
  } catch {
  }
}

function hayAvisoCuenta(): boolean {
  try {
    return typeof window !== "undefined" && !!window.sessionStorage.getItem(CLAVE_AVISO_CUENTA);
  } catch {
    return false;
  }
}

let avisoCuentaLeido: string | null = null;

/** Lee (y borra del almacén) el aviso de la cuenta; mientras la página siga abierta devuelve el mismo texto. */
export function tomarAvisoCuenta(): string {
  if (avisoCuentaLeido !== null) return avisoCuentaLeido;
  try {
    avisoCuentaLeido = window.sessionStorage.getItem(CLAVE_AVISO_CUENTA) ?? "";
    window.sessionStorage.removeItem(CLAVE_AVISO_CUENTA);
  } catch {
    avisoCuentaLeido = "";
  }
  return avisoCuentaLeido;
}

/** Ya se leyó: no se vuelve a mostrar al volver a Perfil. */
export function descartarAvisoCuenta() {
  avisoCuentaLeido = "";
}

type RespuestaAuth = { token: string; userId: number; nombre: string; email: string; rol?: Rol; aviso?: string | null };

async function autenticar(ruta: "login" | "google", cuerpo: object, rolRequerido?: Rol): Promise<Sesion> {
  let res: Response;
  try {
    res = await fetch(`${API_URL}/api/auth/${ruta}`, {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify(cuerpo),
    });
  } catch {
    throw new ErrorAuth("No se pudo conectar con el servidor. Revisa tu conexión e inténtalo de nuevo.");
  }

  if (ruta === "login" && res.status === 401) {
    throw new ErrorAuth("Correo o contraseña incorrectos");
  }
  const datos = await res.json().catch(() => null);
  // HU28: cuenta suspendida o dada de baja (403): el backend manda el motivo y la fecha de fin ya redactados.
  const bloqueada = mensajeDeLoginBloqueado(res.status, datos);
  if (bloqueada) throw new ErrorAuth(bloqueada);
  if (!res.ok) {
    throw new ErrorAuth(
      datos?.mensaje ?? datos?.detail ?? datos?.message ?? "No pudimos completar la solicitud. Inténtalo de nuevo en unos minutos.",
    );
  }

  const r = datos as RespuestaAuth;
  if (rolRequerido && r.rol !== rolRequerido) throw new ErrorAuth("Esta cuenta no tiene permisos de administración.");
  const nueva: Sesion = { token: r.token, usuario: { id: r.userId, nombre: r.nombre, correo: r.email, rol: r.rol ?? "ESTUDIANTE" } };
  // Antes de establecer la sesión: el login redirige apenas la ve, y la ruta depende de este aviso.
  if (r.aviso) guardarAvisoCuenta(r.aviso);
  establecerSesion(nueva);
  return nueva;
}

export const iniciarSesion = (correo: string, password: string) =>
  autenticar("login", { email: correo, password });

export const iniciarSesionAdmin = (correo: string, password: string) =>
  autenticar("login", { email: correo, password }, "ADMIN");

/** Entra (o se registra) con el ID token que dio Google. El backend lo verifica y solo acepta cuentas @ucb.edu.bo. */
export const iniciarSesionConGoogle = (credencial: string) => autenticar("google", { credencial });
