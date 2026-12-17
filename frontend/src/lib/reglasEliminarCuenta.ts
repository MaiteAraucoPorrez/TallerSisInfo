export const TEXTO_CONFIRMACION = "ELIMINAR";
export const MENSAJE_CUENTA_ELIMINADA = "Tu cuenta fue eliminada.";

export const TEXTO_ADVERTENCIA =
  "Esta acción es permanente: se borrarán tu cuenta, tus eventos y tus comunidades. Escribe ELIMINAR para confirmar.";

export const confirmacionValida = (escrito: string): boolean => escrito === TEXTO_CONFIRMACION;

export type FormasDeReautenticar = { contrasena: boolean; google: boolean };

export function formasDeReautenticar(perfil: {
  tieneContrasena?: boolean;
  conGoogle?: boolean;
  usaContrasena?: boolean;
}): FormasDeReautenticar {
  const google = perfil.conGoogle === true;
  if (perfil.usaContrasena === false && google) return { contrasena: false, google: true };
  const contrasena = perfil.tieneContrasena !== false;
  return { contrasena: contrasena || !google, google };
}

export const puedeEliminarConContrasena = (escrito: string, contrasena: string, enviando: boolean): boolean =>
  !enviando && confirmacionValida(escrito) && contrasena.length > 0;

export const puedeEliminarConGoogle = (escrito: string, enviando: boolean): boolean => !enviando && confirmacionValida(escrito);

export const MENSAJES_ELIMINAR_CUENTA: Record<string, string> = {
  CONTRASENA_INCORRECTA: "La contraseña no es correcta. Inténtalo de nuevo.",
  GOOGLE_INCORRECTO: "No pudimos confirmar tu cuenta de Google. Entra con la cuenta que tienes enlazada.",
  SANCION_ACTIVA: "Tienes una sanción activa; contacta al administrador",
  NO_ELIMINABLE: "Esta cuenta no se puede eliminar desde la app.",
  DEMASIADAS_SOLICITUDES: "Hiciste muchos intentos seguidos. Espera un minuto y vuelve a intentarlo.",
};

export function mensajeEliminarCuenta(codigo: string | undefined, mensajeServidor: string | undefined): string {
  return (
    (codigo ? MENSAJES_ELIMINAR_CUENTA[codigo] : undefined) ??
    (mensajeServidor?.trim() || "No pudimos eliminar tu cuenta. Inténtalo de nuevo en unos minutos.")
  );
}

export const puedeVerEliminarCuenta = (rol: string | undefined): boolean => rol !== "ADMIN";

export type ResultadoEliminacion = { ok: true } | { ok: false; error: unknown };

export async function eliminarYCerrarSesion(
  pedir: () => Promise<unknown>,
  guardarAviso: (mensaje: string) => void,
  cerrarSesion: () => void,
): Promise<ResultadoEliminacion> {
  try {
    await pedir();
  } catch (error) {
    return { ok: false, error };
  }
  guardarAviso(MENSAJE_CUENTA_ELIMINADA);
  cerrarSesion();
  return { ok: true };
}
