export const FOTO_EVENTO_MAX_BYTES = 2 * 1024 * 1024;
const FOTO_EVENTO_TIPOS = ["image/jpeg", "image/png"];

export const CODIGO_EVENTO_DUPLICADO = "EVENTO_DUPLICADO";
export const PREFIJO_MOTIVO_DUPLICADO = "Posible duplicado de";
const MENSAJES_ERROR_EVENTO: Record<string, string> = {
  [CODIGO_EVENTO_DUPLICADO]: "Duplicado detectado.",
};

export function esMotivoDuplicado(motivo: string | null | undefined): boolean {
  return Boolean(motivo?.trimStart().startsWith(PREFIJO_MOTIVO_DUPLICADO));
}

export function mensajeErrorEvento(codigo: string | undefined, mensajeServidor: string | undefined): string {
  const propio = codigo ? MENSAJES_ERROR_EVENTO[codigo] : undefined;
  const detalle = mensajeServidor?.trim();
  if (propio && detalle) return `${propio} ${detalle}`;
  return detalle || propio || "No se pudo guardar el evento. Inténtalo de nuevo.";
}

export type CamposFormularioEvento = {
  titulo: string;
  inicio: string;
  fin: string;
  lugarId: string;
  lugarTexto: string;
  asistencia: "FIJA" | "LIBRE" | "";
  visitaMin: string;
  visitaMax: string;
};

export const MENSAJE_EVENTO_TERMINADO =
  "Ese horario ya pasó: el evento terminaría antes de publicarse. Elige una fecha y hora que todavía no hayan pasado.";

export function eventoYaTermino(fin: string, ahora: Date): boolean {
  const momento = new Date(fin).getTime();
  return Number.isFinite(momento) && momento <= ahora.getTime();
}

export function ubicarEventoBuscado(
  buscado: number | null,
  pendientes: { id: number }[],
  publicados: { id: number }[],
  rechazados: { evento: { id: number } }[],
): { pestana: "pendientes" | "publicados" | "rechazados"; destacar: boolean; aviso: string } | null {
  if (!buscado) return null;
  if (pendientes.some((e) => e.id === buscado)) return { pestana: "pendientes", destacar: true, aviso: "" };
  if (publicados.some((e) => e.id === buscado))
    return { pestana: "publicados", destacar: true, aviso: "Ese evento ya se revisó y está publicado." };
  if (rechazados.some((r) => r.evento.id === buscado))
    return { pestana: "rechazados", destacar: false, aviso: "Ese evento ya se revisó: fue rechazado o bajado." };
  return {
    pestana: "pendientes",
    destacar: false,
    aviso: "Ese evento ya no está en revisión: terminó antes de que alguien lo revisara o su autor lo canceló. No hace falta hacer nada.",
  };
}

export function validarFormularioEvento(campos: CamposFormularioEvento): string | null {
  if (!campos.titulo.trim()) return "Escribe el título del evento.";
  if (campos.titulo.trim().length > 120) return "El título no puede superar 120 caracteres.";
  if (!campos.inicio) return "Indica la fecha y hora de inicio.";
  if (!fechaHoraCompleta(campos.inicio)) return "Completa la fecha y la hora de inicio.";
  if (!campos.fin) return "Indica la fecha y hora de fin.";
  if (!fechaHoraCompleta(campos.fin)) return "Completa la fecha y la hora de fin.";
  if (!campos.lugarId && !campos.lugarTexto.trim()) return "Elige un lugar o escribe dónde será el evento.";
  if (campos.lugarTexto.trim().length > 150) return "El lugar no puede superar 150 caracteres.";
  if (campos.asistencia === "") return "Elige si hay que llegar a la hora o si se puede pasar un rato.";

  if (campos.asistencia === "LIBRE") {
    const minimo = Number(campos.visitaMin);
    const maximo = Number(campos.visitaMax);
    if (!campos.visitaMin || !campos.visitaMax) return "Indica el tiempo mínimo y máximo de visita.";
    if (!Number.isInteger(minimo) || !Number.isInteger(maximo) || minimo < 1 || maximo < minimo || maximo > 825)
      return "El tiempo de visita debe estar entre 1 y 825 minutos y el máximo no puede ser menor al mínimo.";
  }

  return null;
}

export function validarFotoEvento(archivo: Pick<File, "name" | "type" | "size">): string | null {
  const extensionValida = /\.(jpe?g|png)$/i.test(archivo.name);
  if (!FOTO_EVENTO_TIPOS.includes(archivo.type) && !(archivo.type === "" && extensionValida))
    return "La foto del evento debe ser JPG o PNG.";
  if (archivo.size === 0) return "La foto seleccionada está vacía.";
  if (archivo.size > FOTO_EVENTO_MAX_BYTES) return "La foto no puede superar los 2 MB.";
  return null;
}

export function fechaBoliviaParaApi(valor: string): string {
  return valor ? `${valor}:00-04:00` : "";
}

export function fechaBoliviaParaFormulario(valor: string): string {
  return valor.slice(0, 16);
}

export function ahoraBoliviaParaFormulario(ahora = new Date()): string {
  return new Date(ahora.getTime() - 4 * 60 * 60 * 1000).toISOString().slice(0, 16);
}

const FECHA_HORA = /^\d{4}-\d{2}-\d{2}T\d{2}:\d{2}$/;

export const fechaHoraCompleta = (valor: string): boolean => FECHA_HORA.test(valor);

export function partirFechaHora(valor: string): { fecha: string; hora: string } {
  const [fecha = "", hora = ""] = valor.split("T");
  return { fecha, hora: hora.slice(0, 5) };
}

export function unirFechaHora(fecha: string, hora: string): string {
  return fecha || hora ? `${fecha}T${hora}` : "";
}

const DIAS_CORTOS = ["dom", "lun", "mar", "mié", "jue", "vie", "sáb"];
const MESES_CORTOS = ["ene", "feb", "mar", "abr", "may", "jun", "jul", "ago", "sep", "oct", "nov", "dic"];

export function etiquetaFecha(fecha: string, hoy: string): string {
  const d = new Date(`${fecha}T00:00:00Z`);
  const base = `${DIAS_CORTOS[d.getUTCDay()]} ${d.getUTCDate()} ${MESES_CORTOS[d.getUTCMonth()]}`;
  return fecha.slice(0, 4) === hoy.slice(0, 4) ? base : `${base} ${fecha.slice(0, 4)}`;
}

export function opcionesDeFecha(hoy: string, dias = 120, extra = ""): { valor: string; etiqueta: string }[] {
  const inicio = Date.parse(`${hoy}T00:00:00Z`);
  const dia = (i: number) => new Date(inicio + i * 86_400_000).toISOString().slice(0, 10);
  const fechas = Array.from({ length: dias }, (_, i) => dia(i));
  if (/^\d{4}-\d{2}-\d{2}$/.test(extra) && !fechas.includes(extra)) fechas.push(extra);
  fechas.sort((a, b) => a.localeCompare(b));
  const relativos = new Map([[dia(0), "Hoy"], [dia(1), "Mañana"]]);
  return fechas.map((fecha) => {
    const etiqueta = etiquetaFecha(fecha, hoy);
    const relativo = relativos.get(fecha);
    return { valor: fecha, etiqueta: relativo ? `${relativo} · ${etiqueta}` : etiqueta };
  });
}

export function motivosDeRevision(inicio: string, fin: string, lugarDelCatalogo: boolean, lugarEscrito: boolean, ahora: string): string[] {
  const motivos: string[] = [];
  if (fechaHoraCompleta(inicio) && inicio <= ahora) motivos.push("La fecha de inicio ya pasó.");
  if (fechaHoraCompleta(inicio) && fechaHoraCompleta(fin)) {
    const a = partirFechaHora(inicio);
    const b = partirFechaHora(fin);
    if (a.fecha !== b.fecha || a.hora < "07:15" || b.hora > "21:00") motivos.push("Es fuera del horario del campus (07:15 a 21:00).");
  }
  if (!lugarDelCatalogo && lugarEscrito) motivos.push("El lugar no está en el catálogo.");
  return motivos;
}

export function rangoLegible(inicio: string, fin: string, hoy: string): string {
  if (!fechaHoraCompleta(inicio)) return "";
  const a = partirFechaHora(inicio);
  const desde = `${etiquetaFecha(a.fecha, hoy)}, ${a.hora}`;
  if (!fechaHoraCompleta(fin)) return desde;
  const b = partirFechaHora(fin);
  return b.fecha === a.fecha ? `${desde} – ${b.hora}` : `${desde} – ${etiquetaFecha(b.fecha, hoy)}, ${b.hora}`;
}

export function formDataEvento(
  campos: CamposFormularioEvento & { descripcion: string; animos?: string[] },
  foto: File | null,
  nombreLugarSeleccionado?: string,
  origen?: "FORMULARIO" | "FLYER",
  quitarFoto = false,
): FormData {
  const datos = new FormData();
  if (origen) datos.set("Origen", origen);
  if (quitarFoto && !foto) datos.set("QuitarFoto", "true");
  datos.set("Titulo", campos.titulo.trim());
  datos.set("Descripcion", campos.descripcion.trim());
  datos.set("Inicio", fechaBoliviaParaApi(campos.inicio));
  datos.set("Fin", fechaBoliviaParaApi(campos.fin));
  datos.set("LugarId", campos.lugarId);
  datos.set("LugarTexto", campos.lugarId ? nombreLugarSeleccionado ?? "" : campos.lugarTexto.trim());
  datos.set("Asistencia", campos.asistencia);
  datos.set("VisitaMin", campos.asistencia === "LIBRE" ? campos.visitaMin : "");
  datos.set("VisitaMax", campos.asistencia === "LIBRE" ? campos.visitaMax : "");
  for (const animo of campos.animos ?? []) datos.append("Animos", animo);
  if (foto) datos.set("Foto", foto);
  return datos;
}

export type EstadoEvento = "PENDIENTE" | "PUBLICADO" | "RECHAZADO" | "CANCELADO";

export type PresentacionEvento = {
  clave: EstadoEvento | "VENCIDO";
  etiqueta: string;
  editable: boolean;
  cancelable: boolean;
};

const ETIQUETAS_EVENTO: Record<EstadoEvento, string> = {
  PENDIENTE: "En revisión",
  PUBLICADO: "Publicado",
  RECHAZADO: "Rechazado",
  CANCELADO: "Cancelado",
};

export function presentacionEvento(
  estado: EstadoEvento,
  inicio: string,
  fin: string,
  ahoraMs: number,
): PresentacionEvento {
  const empezo = new Date(inicio).getTime() <= ahoraMs;
  const vencido = estado === "PENDIENTE" && new Date(fin).getTime() <= ahoraMs;
  return {
    clave: vencido ? "VENCIDO" : estado,
    etiqueta: vencido ? "Vencido" : ETIQUETAS_EVENTO[estado],
    editable: (estado === "PENDIENTE" || estado === "PUBLICADO") && !empezo,
    cancelable: estado !== "CANCELADO" && !empezo,
  };
}

export function camposDesdeEvento(evento: {
  titulo: string;
  descripcion: string | null;
  inicio: string;
  fin: string;
  lugarId: number | null;
  lugar: string;
  asistencia: "FIJA" | "LIBRE";
  visitaMin: number | null;
  visitaMax: number | null;
}): CamposFormularioEvento & { descripcion: string } {
  return {
    titulo: evento.titulo,
    descripcion: evento.descripcion ?? "",
    inicio: fechaBoliviaParaFormulario(evento.inicio),
    fin: fechaBoliviaParaFormulario(evento.fin),
    lugarId: evento.lugarId === null ? "" : String(evento.lugarId),
    lugarTexto: evento.lugarId === null ? evento.lugar : "",
    asistencia: evento.asistencia,
    visitaMin: evento.visitaMin === null ? "" : String(evento.visitaMin),
    visitaMax: evento.visitaMax === null ? "" : String(evento.visitaMax),
  };
}

export function cambiosEventoParaApi(campos: CamposFormularioEvento & { descripcion: string }, nombreLugarSeleccionado?: string) {
  const libre = campos.asistencia === "LIBRE";
  return {
    titulo: campos.titulo.trim(),
    descripcion: campos.descripcion.trim() || null,
    inicio: fechaBoliviaParaApi(campos.inicio),
    fin: fechaBoliviaParaApi(campos.fin),
    lugarId: campos.lugarId ? Number(campos.lugarId) : null,
    lugarTexto: campos.lugarId ? nombreLugarSeleccionado ?? null : campos.lugarTexto.trim() || null,
    asistencia: campos.asistencia,
    visitaMin: libre && campos.visitaMin ? Number(campos.visitaMin) : null,
    visitaMax: libre && campos.visitaMax ? Number(campos.visitaMax) : null,
  };
}

const FALTA_MOTIVO: Record<"rechazar" | "bajar" | "quitar", string> = {
  rechazar: "Escribe el motivo del rechazo.",
  bajar: "Escribe el motivo para bajar el evento.",
  quitar: "Escribe el motivo para quitar la comunidad.",
};

export function validarMotivoModeracion(motivo: string, accion: "rechazar" | "bajar" | "quitar"): string | null {
  const limpio = motivo.trim();
  if (!limpio) return FALTA_MOTIVO[accion];
  if (limpio.length > 500) return "El motivo no puede superar 500 caracteres.";
  return null;
}
