import { pedirApi } from "./api";

export type Notificacion = {
  id: number;
  tipo:
    | "PUENTE_DISPONIBLE"
    | "DESPUES_DE_CLASES"
    | "INVITACION_COMUNIDAD"
    | "COMUNIDAD_CERRADA"
    | "INVITACION_EVENTO"
    | "ASISTENCIA_COMUNIDAD"
    | "SANCION_ADVERTENCIA"
    | "CONEXION_SOLICITADA"
    | "CONEXION_ACEPTADA"
    | "REPORTE_RESUELTO"
    | "EVENTO_APROBADO"
    | "EVENTO_RECHAZADO"
    | "EVENTO_BAJADO"
    | "REPORTE_NUEVO"
    | "EVENTO_POR_REVISAR"
    | "ALERTA_USUARIO_SOSPECHOSO"
    | "ALERTA_REPORTES_ACUMULADOS"
    | "COMUNIDAD_BAJADA"
    | "COMUNIDAD_RESTAURADA";
  mensaje: string;
  fecha: string | null;
  horaInicio: string | null;
  horaFin: string | null;
  duracionMinutos: number | null;
  leida: boolean;
  creadaEn: string;
  comunidadId?: number | null;
  reporteId?: number | null;
  eventoId?: number | null;
  usuarioObjetivoId?: number | null;
};

export type ConfiguracionNotificaciones = { notificacionesActivas: boolean };

export const INTERVALO_CONSULTA_MS = 15_000;

export const listarNotificaciones = () => pedirApi<Notificacion[]>("/api/notificaciones");
export const marcarLeida = (id: number) => pedirApi<void>(`/api/notificaciones/${id}/leida`, { method: "PATCH" });
export const obtenerConfiguracion = () => pedirApi<ConfiguracionNotificaciones>("/api/notificaciones/configuracion");
export const guardarConfiguracion = (c: ConfiguracionNotificaciones) =>
  pedirApi<ConfiguracionNotificaciones>("/api/notificaciones/configuracion", { method: "PUT", body: JSON.stringify(c) });
