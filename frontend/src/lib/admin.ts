import { pedirApi } from "./api";

export type EstadoLugar = "ACTIVO" | "EN_REVISION" | "INACTIVO";

export type ResumenAdmin = {
  lugaresActivos: number;
  lugaresEnRevision: number;
  estudiantes: number;
  comunidadesHoy: number;
  consultasRagSemana: number;
  reportesPendientes: number;
};

export type LugarAdmin = {
  id: number;
  nombre: string;
  categoria: string;
  estado: EstadoLugar;
  duracionEstimadaMin: number;
  horaApertura: string | null;
  horaCierre: string | null;
  vecesRecomendado: number;
  validado: boolean;
  recomendable: boolean;
  tipoLugar: string | null;
  /** De 1 a 5, a partir de los votos de los estudiantes; null si nadie votó. */
  puntuacion?: number | null;
  votos?: number;
  /** HU30: los nombres de sus etiquetas de tipo de actividad. */
  etiquetas?: string[];
};

export type ReporteAdmin = {
  id: number;
  motivo: string;
  descripcion: string | null;
  estado: "PENDIENTE" | "RESUELTO" | "DESCARTADO";
  objeto: string;
  autor: string;
  creadoEn: string;
  /** HU28: el creador de la comunidad o del evento reportado (estudiante); null si no aplica o ya no existe. */
  usuarioReportadoId?: number | null;
  usuarioReportadoNombre?: string | null;
  /** HU27: a qué apunta (null en «algo no funciona» y sugerencias), su id, y la revisión del admin. */
  objetoTipo?: "LUGAR" | "COMUNIDAD" | "EVENTO" | null;
  objetoId?: number | null;
  respuesta?: string | null;
  revisadoEn?: string | null;
  /** HU38: estado del evento o la comunidad reportada (p. ej. PUBLICADO, RECHAZADO, ACTIVA, BAJADA). */
  objetoEstado?: string | null;
};

/** HU27: la respuesta opcional al resolver o descartar un reporte. */
export const LARGO_MAXIMO_RESPUESTA = 500;

/** HU27: cómo se nombra el objeto del reporte en la bandeja. */
export const TIPO_OBJETO_REPORTE: Record<"LUGAR" | "COMUNIDAD" | "EVENTO", string> = {
  LUGAR: "Lugar",
  COMUNIDAD: "Comunidad",
  EVENTO: "Evento",
};

export type MotivoRechazo = "INYECCION" | "FUERA_DE_ALCANCE" | "BIENESTAR" | "FUERA_DE_REGLAMENTO" | "FUERA_DE_CONTEXTO";

export type ConsultaRag = {
  id: number;
  fecha: string;
  usuario: string;
  tipo: string;
  entrada: string | null;
  estado: "OK" | "SIN_RESULTADOS" | "RECHAZADO_SEGURIDAD" | "ERROR" | "INCOMPLETO";
  modelo: string | null;
  latenciaMs: number | null;
  lugaresRecuperados: number;
  recomendados: number;
  motivoRechazo?: MotivoRechazo | null;
  /** Lo que contestó el estudiante en los turnos siguientes (crear una actividad: «¿A qué hora?» → «5»). */
  respuestas?: string[];
  turnos?: number;
};

export type MetricasAdmin = {
  consultasTotales: number;
  ok: number;
  sinResultados: number;
  rechazadas: number;
  errores: number;
  latenciaPromedioMs: number | null;
  masRecomendados: { nombre: string; categoria: string; veces: number; meGusta: number; noMeSirve: number }[];
  meGusta: number;
  noMeSirve: number;
  rechazosPorMotivo?: { motivo: MotivoRechazo | "SIN_MOTIVO"; cantidad: number }[];
  /** HU19: lo que esperaron las recomendaciones frente al objetivo de 3,5 s. */
  rendimiento?: {
    consultas: number;
    objetivoMs: number;
    p50Ms: number | null;
    p95Ms: number | null;
    dentroDelObjetivoPct: number | null;
    respaldos: number;
  } | null;
};

export const obtenerResumen = () => pedirApi<ResumenAdmin>("/api/admin/resumen");
export const listarLugaresAdmin = () => pedirApi<LugarAdmin[]>("/api/admin/lugares");
export const cambiarEstadoLugar = (id: number, estado: EstadoLugar) =>
  pedirApi<void>(`/api/admin/lugares/${id}/estado`, { method: "PATCH", body: JSON.stringify({ estado }) });
export const cambiarValidacionLugar = (id: number, validado: boolean) =>
  pedirApi<void>(`/api/admin/lugares/${id}/validacion`, { method: "PATCH", body: JSON.stringify({ validado }) });
// ---------- Catálogo: crear, editar y eliminar lugares ----------

export type CategoriaAdmin = { id: number; nombre: string };

/** Campus activo: un lugar tiene que quedar dentro de su radio. */
export type CampusAdmin = { id: number; nombre: string; latitud: number; longitud: number; radioMaxM: number };

/** Lo que se envía al crear o editar un lugar. Las horas en "HH:mm"; apertura y cierre van juntas o ninguna. */
export type GuardarLugar = {
  nombre: string;
  descripcion: string | null;
  categoriaId: number;
  latitud: number;
  longitud: number;
  duracionEstimadaMin: number;
  horaApertura: string | null;
  horaCierre: string | null;
  minAPieDesdeBloqueA: number | null;
  /** HU30: las etiquetas del catálogo. Al crear, al menos una; si no se manda al editar, se conservan. */
  etiquetaIds?: number[];
};

/** HU30: una etiqueta del catálogo de tipos de actividad. */
export type EtiquetaAdmin = { id: number; nombre: string };

export type LugarDetalleAdmin = GuardarLugar & {
  id: number;
  estado: EstadoLugar;
  validado: boolean;
  fotoUrl: string | null;
  etiquetas?: EtiquetaAdmin[];
  recomendable?: boolean;
  /** Nombre de la categoría actual, aunque esté desactivada (no viene en /categorias). */
  categoriaNombre?: string;
};

export const listarEtiquetasAdmin = () => pedirApi<EtiquetaAdmin[]>("/api/admin/etiquetas");
export const crearEtiquetaAdmin = (nombre: string) =>
  pedirApi<EtiquetaAdmin>("/api/admin/etiquetas", { method: "POST", body: JSON.stringify({ nombre }) });

export const listarCategoriasAdmin = () => pedirApi<CategoriaAdmin[]>("/api/admin/categorias");
export const listarCampusAdmin = () => pedirApi<CampusAdmin[]>("/api/admin/campus");
export const obtenerLugarAdmin = (id: number) => pedirApi<LugarDetalleAdmin>(`/api/admin/lugares/${id}`);
export const crearLugarAdmin = (lugar: GuardarLugar) =>
  pedirApi<{ id: number }>("/api/admin/lugares", { method: "POST", body: JSON.stringify(lugar) });
export const editarLugarAdmin = (id: number, lugar: GuardarLugar) =>
  pedirApi<void>(`/api/admin/lugares/${id}`, { method: "PUT", body: JSON.stringify(lugar) });
/** Sube o reemplaza la foto del lugar (ya achicada con `achicarFoto`). */
export function subirFotoLugarAdmin(id: number, foto: Blob) {
  const datos = new FormData();
  datos.append("foto", foto, foto.type === "image/webp" ? "foto.webp" : "foto.jpg");
  return pedirApi<{ fotoUrl: string }>(`/api/admin/lugares/${id}/foto`, { method: "PUT", body: datos });
}
export const quitarFotoLugarAdmin = (id: number) => pedirApi<void>(`/api/admin/lugares/${id}/foto`, { method: "DELETE" });
/** Solo si nunca se usó; si no, responde EN_USO y hay que desactivarlo. */
export const eliminarLugarAdmin = (id: number) => pedirApi<void>(`/api/admin/lugares/${id}`, { method: "DELETE" });

/** Cómo se lee el motivo de cada reporte en el panel. */
export const MOTIVO_REPORTE: Record<string, string> = {
  ERROR_APP: "Algo no funciona",
  SUGERENCIA: "Sugerencia",
  LUGAR_INCORRECTO: "Información incorrecta",
  COMUNIDAD_INAPROPIADA: "Comunidad inapropiada",
  EVENTO_INAPROPIADO: "Evento inapropiado",
};

export const listarReportes = () => pedirApi<ReporteAdmin[]>("/api/admin/reportes");
/** La respuesta vacía no se manda: es opcional. */
export const resolverReporte = (id: number, estado: "RESUELTO" | "DESCARTADO", respuesta = "") =>
  pedirApi<void>(`/api/admin/reportes/${id}`, {
    method: "PATCH",
    body: JSON.stringify({ estado, respuesta: respuesta.trim() || null }),
  });
export const listarConsultasRag = (limite = 50) => pedirApi<ConsultaRag[]>(`/api/admin/auditoria-rag?limite=${limite}`);
export const obtenerMetricas = () => pedirApi<MetricasAdmin>("/api/admin/metricas");
