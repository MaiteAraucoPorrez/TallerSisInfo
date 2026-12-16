/** HU31: las mismas reglas que el backend (ReglasRegistro y ReglasCuenta.ValidarNueva), para avisar antes de llamar a la API. */

export const DOMINIO_INSTITUCIONAL = "@ucb.edu.bo";
export const MENSAJE_CORREO_NO_INSTITUCIONAL = "Usa tu correo institucional @ucb.edu.bo";
export const REGLA_CONTRASENA =
  "Mínimo 8 caracteres, con al menos una letra y un número, sin espacios al inicio ni al final (máximo 72).";

export const MENSAJE_REVISA_TU_CORREO = "Revisa tu correo (y la carpeta de spam)";
/** Neutro a propósito: el servidor responde igual exista o no la cuenta. */
export const MENSAJE_REENVIO = "Si el correo está registrado, te enviamos un enlace. Revisa tu carpeta de spam";
export const MENSAJE_ENLACE_INVALIDO = "Enlace inválido o vencido";
export const MENSAJE_VERIFICA_TU_CORREO = "Verifica tu correo para entrar";

export function errorCorreo(correo: string): string | null {
  const valor = correo.trim();
  if (!valor) return "Ingresa tu correo institucional.";
  const partes = valor.split("@");
  const institucional = partes.length === 2 && partes[0].length > 0 && `@${partes[1].toLowerCase()}` === DOMINIO_INSTITUCIONAL;
  return institucional && valor.length <= 120 && !/\s/.test(valor) ? null : MENSAJE_CORREO_NO_INSTITUCIONAL;
}

export function errorContrasena(contrasena: string): string | null {
  if (!contrasena) return "Escribe una contraseña.";
  if (contrasena.length < 8) return "La contraseña tiene que tener al menos 8 caracteres.";
  // BCrypt solo usa los primeros 72 bytes (las tildes y la ñ ocupan 2).
  if (new TextEncoder().encode(contrasena).length > 72) return "La contraseña es demasiado larga (máximo 72 caracteres sin tildes).";
  if (contrasena.trim() !== contrasena) return "La contraseña no puede empezar ni terminar con espacios.";
  if (!/\p{L}/u.test(contrasena) || !/\p{Nd}/u.test(contrasena)) return "La contraseña tiene que tener al menos una letra y un número.";
  return null;
}

export type DatosRegistro = { nombre: string; correo: string; contrasena: string; confirmacion: string };
export type ErroresRegistro = Partial<Record<keyof DatosRegistro, string>>;

export function validarRegistro(datos: DatosRegistro): ErroresRegistro {
  const errores: ErroresRegistro = {};
  if (!datos.nombre.trim()) errores.nombre = "Escribe tu nombre.";
  else if (datos.nombre.trim().length > 100) errores.nombre = "El nombre no puede tener más de 100 caracteres.";
  const correo = errorCorreo(datos.correo);
  if (correo) errores.correo = correo;
  const contrasena = errorContrasena(datos.contrasena);
  if (contrasena) errores.contrasena = contrasena;
  if (!datos.confirmacion) errores.confirmacion = "Repite la contraseña.";
  else if (datos.confirmacion !== datos.contrasena) errores.confirmacion = "Las contraseñas no coinciden.";
  return errores;
}

/** «45 s» o «12 min 5 s»: lo que falta para poder pedir otro correo. */
export function textoEspera(segundos: number): string {
  const total = Math.max(0, Math.ceil(segundos));
  if (total < 60) return `${total} s`;
  const resto = total % 60;
  return resto ? `${Math.floor(total / 60)} min ${resto} s` : `${total / 60} min`;
}
