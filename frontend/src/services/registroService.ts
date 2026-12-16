import { API_URL } from "@/lib/config";
import { MENSAJE_ENLACE_INVALIDO } from "@/lib/reglasRegistro";

/** HU31 y HU40: error de registro, verificación, reenvío o restablecimiento. `codigo` es el del backend; `esperaSegundos` viene con el límite de envíos. */
export class ErrorRegistro extends Error {
  constructor(
    mensaje: string,
    readonly codigo?: string,
    readonly esperaSegundos?: number,
  ) {
    super(mensaje);
  }
}

type Ruta = "registro" | "verificar-correo" | "reenviar-verificacion" | "olvide-contrasena" | "restablecer-contrasena";

async function enviar(ruta: Ruta, cuerpo: object): Promise<void> {
  let res: Response;
  try {
    res = await fetch(`${API_URL}/api/auth/${ruta}`, {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify(cuerpo),
    });
  } catch {
    throw new ErrorRegistro("No se pudo conectar con el servidor. Revisa tu conexión e inténtalo de nuevo.", "SIN_CONEXION");
  }
  if (res.ok) return;

  // Los errores de estos endpoints son ProblemDetails (detail); el límite por IP responde { codigo, mensaje }.
  const datos = await res.json().catch(() => null);
  throw new ErrorRegistro(
    datos?.detail ?? datos?.mensaje ?? "No pudimos completar la solicitud. Inténtalo de nuevo en unos minutos.",
    datos?.codigo,
    typeof datos?.esperaSegundos === "number" ? datos.esperaSegundos : undefined,
  );
}

export const registrar = (datos: { nombre: string; correo: string; contrasena: string; confirmacion: string }) =>
  enviar("registro", datos);

export const reenviarVerificacion = (correo: string) => enviar("reenviar-verificacion", { correo });

/** HU40: responde igual exista o no la cuenta. */
export const pedirRestablecimiento = (correo: string) => enviar("olvide-contrasena", { correo });

export const restablecerContrasena = (token: string, nueva: string) => enviar("restablecer-contrasena", { token, nueva });

const verificaciones = new Map<string, Promise<void>>();

/**
 * El enlace sirve una sola vez: la misma página no puede llamar dos veces (en desarrollo React monta los efectos dos veces
 * y la segunda llamada respondería «ya usado»). Si el enlace no quedó descartado, se olvida para poder reintentar.
 */
export function verificarCorreo(token: string): Promise<void> {
  if (!token) return Promise.reject(new ErrorRegistro(MENSAJE_ENLACE_INVALIDO, "ENLACE_INVALIDO"));
  let pendiente = verificaciones.get(token);
  if (!pendiente) {
    pendiente = enviar("verificar-correo", { token }).catch((e: unknown) => {
      if (!(e instanceof ErrorRegistro) || e.codigo !== "ENLACE_INVALIDO") verificaciones.delete(token);
      throw e;
    });
    verificaciones.set(token, pendiente);
  }
  return pendiente;
}
