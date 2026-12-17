import { pedirApi } from "./api";
import { MotivoReporte, ObjetoDeReporte, cuerpoReporte } from "./reglasReportes";

export {
  LARGO_MAXIMO_REPORTE,
  LARGO_MINIMO_REPORTE,
  MAXIMO_PENDIENTES,
  enlaceMisReportes,
  errorDescripcionReporte,
} from "./reglasReportes";
export type { MotivoReporte } from "./reglasReportes";

export type EstadoReporte = "PENDIENTE" | "RESUELTO" | "DESCARTADO";

export type ObjetoReporte = "LUGAR" | "COMUNIDAD" | "EVENTO";

export type LugarReportable = { id: number; nombre: string };

export type MiReporte = {
  id: number;
  motivo: MotivoReporte;
  objetoTipo: ObjetoReporte | null;
  objetoId: number | null;
  objeto: string | null;
  descripcion: string | null;
  estado: EstadoReporte;
  creadoEn: string;
  revisadoEn: string | null;
  respuesta: string | null;
};

export const ETIQUETA_MOTIVO: Record<MotivoReporte, string> = {
  ERROR_APP: "Algo no funciona",
  SUGERENCIA: "Sugerencia",
  LUGAR_INCORRECTO: "Información de un lugar",
  COMUNIDAD_INAPROPIADA: "Comunidad inapropiada",
  EVENTO_INAPROPIADO: "Evento inapropiado",
};

export const ETIQUETA_ESTADO: Record<EstadoReporte, string> = {
  PENDIENTE: "En revisión",
  RESUELTO: "Resuelto",
  DESCARTADO: "Descartado",
};

export const MOTIVO_DE_OBJETO = { COMUNIDAD: "COMUNIDAD_INAPROPIADA", EVENTO: "EVENTO_INAPROPIADO" } as const;

export const listarLugaresReportables = () => pedirApi<LugarReportable[]>("/api/reportes/lugares");

export const listarMisReportes = () => pedirApi<MiReporte[]>("/api/reportes/mios");

export const enviarReporte = (motivo: MotivoReporte, descripcion: string, objeto: ObjetoDeReporte = {}) =>
  pedirApi<{ id: number; estado: string }>("/api/reportes", {
    method: "POST",
    body: JSON.stringify(cuerpoReporte(motivo, descripcion, objeto)),
  });
