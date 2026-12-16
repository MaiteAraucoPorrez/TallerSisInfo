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

/** Convierte un campo del formulario: vacío no es cero (evita crear una zona en (0, 0)). */
export function numero(texto: string): number | null {
  const limpio = texto.trim().replace(",", ".");
  if (limpio === "") return null;
  const valor = Number(limpio);
  return Number.isFinite(valor) ? valor : null;
}

export function validarZona(nombre: string, latitud: number | null, longitud: number | null, radioMaxM: number | null): string | null {
  const problemaNombre = validarNombre("zona", nombre);
  if (problemaNombre) return problemaNombre;
  if (latitud === null || longitud === null || radioMaxM === null) return "Indica la latitud, la longitud y el radio.";
  if (!Number.isFinite(latitud) || latitud < -90 || latitud > 90) return "La latitud tiene que estar entre -90 y 90.";
  if (!Number.isFinite(longitud) || longitud < -180 || longitud > 180) return "La longitud tiene que estar entre -180 y 180.";
  if (!Number.isFinite(radioMaxM) || radioMaxM < RADIO_MINIMO_M || radioMaxM > RADIO_MAXIMO_M) {
    return `El radio tiene que ser de ${RADIO_MINIMO_M} a ${RADIO_MAXIMO_M} metros.`;
  }
  return null;
}

/** Los campos del formulario, tal como se escriben. Una categoría solo usa el nombre. */
export type CamposCatalogo = { nombre: string; latitud: string; longitud: string; radio: string };

/** El primer problema del formulario, o null. La ubicación solo se revisa en las zonas: una categoría no tiene. */
export function validarFormulario(tipo: "zona" | "categoria", c: CamposCatalogo): string | null {
  return tipo === "zona"
    ? validarZona(c.nombre, numero(c.latitud), numero(c.longitud), numero(c.radio))
    : validarNombre("categoria", c.nombre);
}

/** Lo que se envía de una zona que ya pasó `validarFormulario`. */
export const datosZona = (c: CamposCatalogo) => ({
  nombre: limpiarNombre(c.nombre),
  latitud: numero(c.latitud)!,
  longitud: numero(c.longitud)!,
  radioMaxM: numero(c.radio)!,
});

export const MENSAJE_ULTIMA_ZONA = "Es la única zona activa. Activa otra antes de desactivarla.";

/** Sin ninguna zona activa, los estudiantes no reciben recomendaciones. */
export const esUltimaZonaActiva = (zonas: { id: number; activa: boolean }[], id: number) =>
  zonas.every((z) => !z.activa || z.id === id);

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

/** HU39: /categorias solo trae las activas; al editar se ofrece además la categoría actual aunque esté desactivada. */
export function opcionesCategoria(
  categorias: { id: number; nombre: string }[],
  actual?: { id: number; nombre?: string } | null,
): { valor: string; etiqueta: string }[] {
  const opciones = categorias.map((c) => ({ valor: String(c.id), etiqueta: c.nombre }));
  if (actual && !categorias.some((c) => c.id === actual.id)) {
    opciones.push({ valor: String(actual.id), etiqueta: `${actual.nombre ?? "Desactivada"} (desactivada)` });
  }
  return opciones;
}

export function codigoDeError(e: unknown): string | undefined {
  if (e && typeof e === "object" && "codigo" in e) {
    const codigo = (e as { codigo?: unknown }).codigo;
    if (typeof codigo === "string") return codigo;
  }
  return undefined;
}

export const esNombreRepetido = (e: unknown) => codigoDeError(e) === "NOMBRE_REPETIDO";
