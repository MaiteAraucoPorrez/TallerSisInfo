export const LARGO_MAXIMO_ETIQUETA = 50;

export const MENSAJE_SIN_ETIQUETA = "Elige al menos un tipo de actividad: sin eso el lugar no se puede activar ni recomendar.";

export function quedaActivoYRecomendable(lugar: { estado?: string; recomendable?: boolean } | null): boolean {
  if (!lugar) return true;
  return lugar.estado === "ACTIVO" && lugar.recomendable !== false;
}

export function errorEtiquetas(seleccion: readonly number[], requiereUna: boolean): string {
  return requiereUna && seleccion.length === 0 ? MENSAJE_SIN_ETIQUETA : "";
}

export function puedeActivarse(lugar: { recomendable: boolean; etiquetas?: readonly string[] }): boolean {
  return !lugar.recomendable || (lugar.etiquetas?.length ?? 0) > 0;
}

export function alternar(seleccion: readonly number[], id: number): number[] {
  return seleccion.includes(id) ? seleccion.filter((x) => x !== id) : [...seleccion, id].sort((a, b) => a - b);
}

export function limpiarNombreEtiqueta(nombre: string): string {
  const limpio = nombre.replace(/\s+/g, " ").trim();
  return limpio.length > LARGO_MAXIMO_ETIQUETA ? "" : limpio;
}
