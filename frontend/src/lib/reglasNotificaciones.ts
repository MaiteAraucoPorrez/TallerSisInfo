import { enlaceMisReportes } from "./reglasReportes.ts";

export type IconoNotificacion = "rayo" | "personas" | "bandera" | "calendario";
export type ClaseNotificacion = "puente" | "invitacion" | "cerrada" | "advertencia" | "reporte";

export type PresentacionNotificacion = {
  titulo: string;
  clase: ClaseNotificacion;
  icono: IconoNotificacion;
};

const PRESENTACIONES: Record<string, PresentacionNotificacion> = {
  PUENTE_DISPONIBLE: { titulo: "Puente disponible", clase: "puente", icono: "rayo" },
  DESPUES_DE_CLASES: { titulo: "Terminaste tus clases", clase: "puente", icono: "rayo" },
  INVITACION_COMUNIDAD: { titulo: "Invitación a una comunidad", clase: "invitacion", icono: "personas" },
  COMUNIDAD_CERRADA: { titulo: "El grupo se llenó", clase: "cerrada", icono: "personas" },
  INVITACION_EVENTO: { titulo: "Te invitan a un evento", clase: "invitacion", icono: "calendario" },
  ASISTENCIA_COMUNIDAD: { titulo: "Cambió quién va a tu grupo", clase: "invitacion", icono: "personas" },
  SANCION_ADVERTENCIA: { titulo: "Advertencia del administrador", clase: "advertencia", icono: "bandera" },
  CONEXION_SOLICITADA: { titulo: "Alguien quiere conocerte", clase: "invitacion", icono: "personas" },
  CONEXION_ACEPTADA: { titulo: "Aceptaron tu saludo", clase: "invitacion", icono: "personas" },
  REPORTE_RESUELTO: { titulo: "Revisamos tu reporte", clase: "reporte", icono: "bandera" },
  EVENTO_APROBADO: { titulo: "Tu evento fue aprobado", clase: "reporte", icono: "calendario" },
  EVENTO_RECHAZADO: { titulo: "Tu evento fue rechazado", clase: "advertencia", icono: "calendario" },
  EVENTO_BAJADO: { titulo: "Tu evento fue retirado", clase: "advertencia", icono: "calendario" },
  REPORTE_NUEVO: { titulo: "Nuevo reporte", clase: "reporte", icono: "bandera" },
  EVENTO_POR_REVISAR: { titulo: "Evento por revisar", clase: "invitacion", icono: "calendario" },
  ALERTA_USUARIO_SOSPECHOSO: { titulo: "Intentos bloqueados por seguridad", clase: "advertencia", icono: "bandera" },
  ALERTA_REPORTES_ACUMULADOS: { titulo: "Reportes acumulados", clase: "advertencia", icono: "personas" },
  COMUNIDAD_BAJADA: { titulo: "Retiraron una comunidad", clase: "advertencia", icono: "personas" },
  COMUNIDAD_RESTAURADA: { titulo: "Una comunidad volvió", clase: "invitacion", icono: "personas" },
};

export const PRESENTACION_GENERICA: PresentacionNotificacion = {
  titulo: "Nuevo aviso",
  clase: "cerrada",
  icono: "rayo",
};

export function presentacionNotificacion(tipo: string): PresentacionNotificacion {
  return Object.hasOwn(PRESENTACIONES, tipo) ? PRESENTACIONES[tipo] : PRESENTACION_GENERICA;
}

type AvisoConDestino = {
  tipo: string;
  duracionMinutos?: number | null;
  comunidadId?: number | null;
  reporteId?: number | null;
  eventoId?: number | null;
  usuarioObjetivoId?: number | null;
};

export function rutaNotificacion(n: AvisoConDestino): string | null {
  switch (n.tipo) {
    case "SANCION_ADVERTENCIA":
    case "COMUNIDAD_BAJADA":
      return null;
    case "REPORTE_NUEVO":
      return "/admin?pestana=reportes";
    case "EVENTO_POR_REVISAR":
      return n.eventoId ? `/admin/eventos?evento=${n.eventoId}` : "/admin/eventos";
    case "ALERTA_USUARIO_SOSPECHOSO":
    case "ALERTA_REPORTES_ACUMULADOS":
      return n.usuarioObjetivoId ? `/admin?pestana=usuarios&usuario=${n.usuarioObjetivoId}` : "/admin?pestana=alertas";
    case "REPORTE_RESUELTO":
      return enlaceMisReportes(n.reporteId);
    case "INVITACION_EVENTO":
      return n.eventoId ? `/eventos/${n.eventoId}` : "/eventos";
    case "EVENTO_APROBADO":
    case "EVENTO_RECHAZADO":
    case "EVENTO_BAJADO":
      return "/eventos?pestana=mios";
    case "CONEXION_SOLICITADA":
    case "CONEXION_ACEPTADA":
      return "/comunidades?pestana=libres";
    case "PUENTE_DISPONIBLE":
    case "DESPUES_DE_CLASES":
      return n.duracionMinutos ? `/recomendaciones?min=${n.duracionMinutos}` : "/recomendaciones";
    default:
      return n.comunidadId ? `/comunidades?pestana=descubrir&comunidad=${n.comunidadId}` : "/comunidades?pestana=descubrir";
  }
}

export function bandejaVacia(filtro: "todas" | "sin-leer", admin: boolean): { titulo: string; detalle: string } {
  if (filtro === "sin-leer")
    return {
      titulo: "Ya leíste todo",
      detalle: "Cada aviso nuevo aparece aquí hasta que lo abras o lo marques como leído.",
    };
  return admin
    ? { titulo: "Sin avisos por ahora", detalle: "Te avisaremos cuando un estudiante envíe un reporte o un evento espere tu revisión." }
    : { titulo: "Sin avisos por ahora", detalle: "Te avisaremos en cuanto empiece uno de tus puentes." };
}
