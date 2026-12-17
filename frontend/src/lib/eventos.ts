import { pedirApi } from "./api";
import { EstadoFlyer, EventoLeido, FLYER_BYTES_MAX, FLYER_TIPOS } from "./reglasFlyer";
import type { EstadoAnimo } from "./maqueta";
import type { SesionDeAfiche, SesionFlyer } from "./reglasSesionesFlyer";

export { FLYER_BYTES_MAX, FLYER_TIPOS };
export type { EstadoFlyer, SesionFlyer };

export type BorradorEvento = EventoLeido;

export type ImagenFlyer = { tipoMime: string; contenidoBase64: string; bytes: number };

export type LecturaFlyer = {
  consultaId: number;
  estado: EstadoFlyer;
  mensaje: string | null;
  evento: BorradorEvento;
  faltantes: string[];
  advertencias: string[];
  sesiones?: SesionFlyer[];
  imagen: ImagenFlyer | null;
};

export type LugarEvento = { id: number; nombre: string };
export type EventoEnPuente = {
  id: number;
  titulo: string;
  inicio: string;
  fin: string;
  lugar: string;
  asistencia: "FIJA" | "LIBRE";
  minutosPuedeQuedarse: number | null;
  explicacion: string;
  animos?: EstadoAnimo[];
};

export type EventoCampus = {
  id: number;
  titulo: string;
  descripcion: string | null;
  inicio: string;
  fin: string;
  lugarId: number | null;
  lugar: string;
  estado: "PENDIENTE" | "PUBLICADO" | "RECHAZADO" | "CANCELADO";
  origen: "FORMULARIO" | "FLYER" | "ADMIN";
  asistencia: "FIJA" | "LIBRE";
  visitaMin: number | null;
  visitaMax: number | null;
  motivo: string | null;
  fotoUrl: string | null;
  createdAt: string;
  aviso?: string | null;
  sesion?: SesionDeAfiche | null;
  /** Estados de ánimo con los que se recomienda el evento (opcional: puede venir vacío). */
  animos?: EstadoAnimo[];
};

export type CambiosEventoApi = {
  titulo: string;
  descripcion: string | null;
  inicio: string;
  fin: string;
  lugarId: number | null;
  lugarTexto: string | null;
  asistencia: "FIJA" | "LIBRE" | "";
  visitaMin: number | null;
  visitaMax: number | null;
};

export type DecidirEvento = { estado: "PUBLICADO" | "RECHAZADO"; motivo?: string | null; cambios?: CambiosEventoApi | null };

export function leerFlyer(entrada: File | string): Promise<LecturaFlyer> {
  const datos = new FormData();
  if (typeof entrada === "string") datos.append("texto", entrada);
  else datos.append("archivo", entrada);
  return pedirApi<LecturaFlyer>("/api/eventos/extraer", { method: "POST", body: datos });
}

export const listarLugaresEventos = () => pedirApi<LugarEvento[]>("/api/eventos/lugares");
export const listarEventosEnPuente = () => pedirApi<EventoEnPuente[]>("/api/eventos/en-puente");
export const listarMisEventos = () => pedirApi<EventoCampus[]>("/api/eventos/mios");
export const crearEvento = (datos: FormData) => pedirApi<EventoCampus>("/api/eventos", { method: "POST", body: datos });
export const actualizarEvento = (id: number, datos: FormData) =>
  pedirApi<EventoCampus>(`/api/eventos/${id}`, { method: "PUT", body: datos });
export const cancelarEvento = (id: number) =>
  pedirApi<EventoCampus>(`/api/eventos/${id}/cancelar`, { method: "PATCH" });
export const listarEventosPendientes = () => pedirApi<EventoCampus[]>("/api/admin/eventos/pendientes");
export const moderarEvento = (id: number, decision: DecidirEvento) =>
  pedirApi<void>(`/api/admin/eventos/${id}/moderacion`, {
    method: "PATCH",
    body: JSON.stringify(decision),
  });
export type SesionesRevisadas = { revisados: number[]; omitidos: { eventoId: number; codigo: string; mensaje: string }[] };
export const moderarSesiones = (eventoIds: number[], estado: "PUBLICADO" | "RECHAZADO", motivo: string | null) =>
  pedirApi<SesionesRevisadas>("/api/admin/eventos/sesiones/moderacion", {
    method: "PATCH",
    body: JSON.stringify({ eventoIds, estado, motivo }),
  });
export const listarEventosPublicadosAdmin = () => pedirApi<EventoCampus[]>("/api/admin/eventos/publicados");
export type EventoRechazado = { evento: EventoCampus; fueBajado: boolean; admin: string | null; rechazadoEn: string };
export const listarEventosRechazadosAdmin = () => pedirApi<EventoRechazado[]>("/api/admin/eventos/rechazados");
export const bajarEvento = (id: number, motivo: string, reporteId?: number | null) =>
  pedirApi<void>(`/api/admin/eventos/${id}/bajar`, {
    method: "PATCH",
    body: JSON.stringify({ motivo, reporteId: reporteId ?? null }),
  });

export type EventoPublico = {
  id: number;
  titulo: string;
  descripcion: string | null;
  inicio: string;
  fin: string;
  lugarId: number | null;
  lugar: string;
  fueraDelCampus: boolean;
  asistencia: "FIJA" | "LIBRE";
  visitaMin: number | null;
  visitaMax: number | null;
  fotoUrl: string | null;
  sesion?: SesionDeAfiche | null;
  animos?: EstadoAnimo[];
};

export type RangoEventos = "hoy" | "semana";

export const listarEventosDelCampus = (rango: RangoEventos) =>
  pedirApi<EventoPublico[]>(`/api/eventos?rango=${rango}`);
export const obtenerEventoDelCampus = (id: number) => pedirApi<EventoPublico>(`/api/eventos/${id}`);
