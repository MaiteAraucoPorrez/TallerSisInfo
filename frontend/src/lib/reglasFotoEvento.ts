export type EstadoFoto<T> =
  | { tipo: "sinTocar" }
  | { tipo: "nueva"; archivo: T }
  | { tipo: "quitar" };

export const FOTO_SIN_TOCAR = { tipo: "sinTocar" } as const;

export function elegirFoto<T>(archivo: T | null): EstadoFoto<T> {
  return archivo === null ? FOTO_SIN_TOCAR : { tipo: "nueva", archivo };
}

export const archivoNuevo = <T>(estado: EstadoFoto<T>): T | null => (estado.tipo === "nueva" ? estado.archivo : null);

export function quitarFotoActual<T>(estado: EstadoFoto<T>): EstadoFoto<T> {
  return estado.tipo === "nueva" ? FOTO_SIN_TOCAR : { tipo: "quitar" };
}

export const deshacerQuitar = <T>(estado: EstadoFoto<T>): EstadoFoto<T> =>
  estado.tipo === "quitar" ? FOTO_SIN_TOCAR : estado;

export function datosDeFoto<T>(estado: EstadoFoto<T>): { foto: T | null; quitarFoto: boolean } {
  return { foto: archivoNuevo(estado), quitarFoto: estado.tipo === "quitar" };
}

export type AccionesFoto = {
  quitar: boolean;
  deshacer: boolean;
  descartarNueva: boolean;
};

export function accionesFoto<T>(estado: EstadoFoto<T>, tieneFotoActual: boolean): AccionesFoto {
  return {
    quitar: tieneFotoActual && estado.tipo === "sinTocar",
    deshacer: estado.tipo === "quitar",
    descartarNueva: estado.tipo === "nueva",
  };
}

export type VistaFoto = "actual" | "nueva" | "quitada" | "ninguna";

export function vistaFoto<T>(estado: EstadoFoto<T>, tieneFotoActual: boolean): VistaFoto {
  if (estado.tipo === "nueva") return "nueva";
  if (estado.tipo === "quitar") return "quitada";
  return tieneFotoActual ? "actual" : "ninguna";
}
