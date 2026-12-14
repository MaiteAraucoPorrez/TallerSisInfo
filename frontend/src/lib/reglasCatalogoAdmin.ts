/** HU39: reglas del panel de zonas y categorías (el servidor manda; acá solo se avisa antes). */

export const LARGO_MAXIMO_ZONA = 80;
export const LARGO_MAXIMO_CATEGORIA = 50;
export const RADIO_MINIMO_M = 50;
export const RADIO_MAXIMO_M = 10000;

export function limpiarNombre(nombre: string): string {
  return nombre.replace(/\s+/g, " ").trim();
}

export function validarNombre(tipo: "zona" | "categoria", nombre: string): string | null {
  const limpio = limpiarNombre(nombre);
  const maximo = tipo === "zona" ? LARGO_MAXIMO_ZONA : LARGO_MAXIMO_CATEGORIA;
  if (limpio.length === 0 || limpio.length > maximo) {
    return `Escribe un nombre de hasta ${maximo} caracteres.`;
  }
  return null;
}

export function validarZona(nombre: string, latitud: number, longitud: number, radioMaxM: number): string | null {
  const problemaNombre = validarNombre("zona", nombre);
  if (problemaNombre) return problemaNombre;
  if (!Number.isFinite(latitud) || latitud < -90 || latitud > 90) return "La latitud tiene que estar entre -90 y 90.";
  if (!Number.isFinite(longitud) || longitud < -180 || longitud > 180) return "La longitud tiene que estar entre -180 y 180.";
  if (!Number.isFinite(radioMaxM) || radioMaxM < RADIO_MINIMO_M || radioMaxM > RADIO_MAXIMO_M) {
    return `El radio tiene que ser de ${RADIO_MINIMO_M} a ${RADIO_MAXIMO_M} metros.`;
  }
  return null;
}

/** Pregunta que se hace antes de desactivar: dice cuántos lugares se quedan sin esta zona o categoría. */
export function textoConfirmarDesactivar(tipo: "zona" | "categoria", nombre: string, lugares: number): string {
  const articulo = tipo === "zona" ? "la zona" : "la categoría";
  const consecuencia = tipo === "zona"
    ? "Los lugares se conservan, pero la zona deja de ofrecerse al elegir campus."
    : "Los lugares se conservan, pero la categoría deja de ofrecerse en formularios nuevos.";
  const aviso = lugares > 0
    ? ` Tiene ${lugares} ${lugares === 1 ? "lugar asociado" : "lugares asociados"}.`
    : "";
  return `¿Desactivar ${articulo} «${nombre}»?${aviso} ${consecuencia}`;
}

export function codigoDeError(e: unknown): string | undefined {
  if (e && typeof e === "object" && "codigo" in e) {
    const codigo = (e as { codigo?: unknown }).codigo;
    if (typeof codigo === "string") return codigo;
  }
  return undefined;
}

export const esNombreRepetido = (e: unknown) => codigoDeError(e) === "NOMBRE_REPETIDO";
