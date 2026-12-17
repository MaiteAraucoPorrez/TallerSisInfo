import { pedirApi } from "./api";
import type { ComunidadActiva } from "./comunidades";
import type { EventoEnPuente } from "./eventos";
import type { HorarioLugar } from "./reglasHorarioLugar";

export type Recomendacion = {
  id: number;
  lugarId: number;
  nombre: string;
  categoria: string;
  distanciaM: number;
  tiempoTrasladoMin: number;
  duracionEstimadaMin: number;
  explicacion: string;
  feedback: "LIKE" | "DISLIKE" | null;
  fotoUrl?: string | null;
  /** De 1 a 5, a partir de los votos de los estudiantes; null si nadie votó. */
  puntuacion?: number | null;
  votos?: number;
  /** Verificado por el equipo de BreakU. */
  verificado?: boolean;
  /** HU30: tipos de actividad del lugar que al estudiante le suelen gustar («Porque te gusta…»). */
  porQueTeGusta?: string[];
  /** HU36: horario de atención; null si el lugar no lo tiene cargado («Horario no disponible»). */
  horario?: HorarioLugar | null;
};

export type RespuestaRecomendacion = {
  consultaId: number;
  /** `SIN_ZONA`: el estudiante todavía no eligió su campus; se le muestra el enlace a Ubicación. */
  estado: "OK" | "SIN_RESULTADOS" | "SIN_ZONA";
  mensaje: string | null;
  recomendaciones: Recomendacion[];
};

const MENSAJE_SIN_RESULTADOS = "No encontramos opciones cercanas para este tiempo disponible.";

export const tieneMetricasCompletas = (r: Recomendacion) =>
  Boolean(r.nombre?.trim()) &&
  Boolean(r.categoria?.trim()) &&
  Number.isFinite(r.distanciaM) && r.distanciaM >= 0 &&
  Number.isFinite(r.tiempoTrasladoMin) && r.tiempoTrasladoMin >= 0 &&
  Number.isFinite(r.duracionEstimadaMin) && r.duracionEstimadaMin > 0;

const soloConMetricas = (resp: RespuestaRecomendacion): RespuestaRecomendacion => {
  if (resp.estado !== "OK") return resp;
  const recomendaciones = resp.recomendaciones.filter(tieneMetricasCompletas);
  return recomendaciones.length > 0
    ? { ...resp, recomendaciones }
    : { ...resp, estado: "SIN_RESULTADOS", mensaje: MENSAJE_SIN_RESULTADOS, recomendaciones: [] };
};

export const pedirRecomendaciones = (puenteId: number, entrada?: string) =>
  pedirApi<RespuestaRecomendacion>("/api/recomendaciones", {
    method: "POST",
    body: JSON.stringify({ puenteId, entrada }),
  }).then(soloConMetricas);

export type Valoracion = "LIKE" | "DISLIKE";
export type FeedbackGuardado = { recomendacionId: number; feedback: Valoracion; fechaFeedback: string };

export const guardarFeedback = (id: number, feedback: Valoracion) =>
  pedirApi<FeedbackGuardado>(`/api/recomendaciones/${id}/feedback`, {
    method: "PATCH",
    body: JSON.stringify({ feedback }),
  });

/** «También en tu puente»: eventos y comunidades de hoy que caben en el puente (sin IA). `esHoy` es falso si el puente es de otro día. */
export type EnTuPuente = {
  esHoy: boolean;
  eventos: EventoEnPuente[];
  comunidades: ComunidadActiva[];
  /** Solo con una entrada escrita: de hoy y del mismo tema, pero que no caben en el puente. */
  eventosFuera?: EventoEnPuente[];
  comunidadesFuera?: ComunidadActiva[];
};

export const pedirEnTuPuente = (puenteId: number, entrada?: string) =>
  pedirApi<EnTuPuente>(
    `/api/recomendaciones/en-tu-puente?puenteId=${puenteId}${entrada ? `&entrada=${encodeURIComponent(entrada)}` : ""}`,
  );

/** Cuántas cosas hay en el puente además de los lugares. */
export const cuantosEnTuPuente = (datos: EnTuPuente | null | undefined) =>
  datos
    ? datos.eventos.length + datos.comunidades.length + (datos.eventosFuera?.length ?? 0) + (datos.comunidadesFuera?.length ?? 0)
    : 0;
