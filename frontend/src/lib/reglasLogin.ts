export const MENSAJE_CAMPOS_LOGIN = "Por favor, complete todos los campos";

export function validarLogin(correo: string, password: string): string | null {
  return correo.trim() && password.trim() ? null : MENSAJE_CAMPOS_LOGIN;
}
