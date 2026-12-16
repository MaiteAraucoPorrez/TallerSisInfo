import { pedirApi } from "./api";
import type { HorarioLugar } from "./reglasHorarioLugar";

export type LugarViable = {
  lugarId: number;
  nombre: string;
  categoria: string;
  descripcion: string | null;
  distanciaM: number;
  tiempoTrasladoMin: number;
  duracionEstimadaMin: number;
  validado: boolean;
  tipoLugar: string | null;
  modalidad: string[];
  nivelEnergia: string[];
  actividadesSugeridas: string[];
  /** Ruta de la foto real (con versión), o null: se muestra la ilustración de la categoría. */
  fotoUrl?: string | null;
  /** De 1 a 5, a partir de los votos de los estudiantes; null si nadie votó. */
  puntuacion?: number | null;
  votos?: number;
  /** HU36: horario de atención; null si el lugar no lo tiene cargado («Horario no disponible»). */
  horario?: HorarioLugar | null;
};

export type ResultadoLugares = {
  estado: "OK" | "SIN_RESULTADOS" | "SIN_ZONA";
  mensaje: string | null;
  zona: { id: number; nombre: string } | null;
  radioAplicadoM: number | null;
  minutosDisponibles: number;
  lugares: LugarViable[];
};

const MENSAJE_SIN_RESULTADOS = "No encontramos opciones cercanas para este tiempo disponible.";

export const lugarTieneMetricasCompletas = (l: LugarViable) =>
  Boolean(l.nombre?.trim()) &&
  Boolean(l.categoria?.trim()) &&
  Number.isFinite(l.distanciaM) && l.distanciaM >= 0 &&
  Number.isFinite(l.tiempoTrasladoMin) && l.tiempoTrasladoMin >= 0 &&
  Number.isFinite(l.duracionEstimadaMin) && l.duracionEstimadaMin > 0;

const soloConMetricas = (r: ResultadoLugares): ResultadoLugares => {
  if (r.estado !== "OK") return r;
  const lugares = r.lugares.filter(lugarTieneMetricasCompletas);
  return lugares.length > 0
    ? { ...r, lugares }
    : { ...r, estado: "SIN_RESULTADOS", mensaje: MENSAJE_SIN_RESULTADOS, lugares: [] };
};

/** Con `rato` busca solo para esa parte del puente: el tiempo y el horario se miran en esas horas. */
export const buscarLugaresViables = (puenteId: number, rato?: { horaInicio: string; horaFin: string }) =>
  pedirApi<ResultadoLugares>(
    `/api/lugares/viables?puenteId=${puenteId}${rato ? `&desde=${encodeURIComponent(rato.horaInicio)}&hasta=${encodeURIComponent(rato.horaFin)}` : ""}`,
  ).then(soloConMetricas);