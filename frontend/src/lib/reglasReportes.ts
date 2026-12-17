export type MotivoReporte = "ERROR_APP" | "SUGERENCIA" | "LUGAR_INCORRECTO" | "COMUNIDAD_INAPROPIADA" | "EVENTO_INAPROPIADO";

export const LARGO_MINIMO_REPORTE = 10;
export const LARGO_MAXIMO_REPORTE = 500;
export const MAXIMO_PENDIENTES = 5;

export function errorDescripcionReporte(texto: string): string {
  const largo = texto.trim().length;
  if (largo < LARGO_MINIMO_REPORTE) return "Cuéntanos un poco más: al menos 10 caracteres.";
  if (largo > LARGO_MAXIMO_REPORTE) return `Máximo ${LARGO_MAXIMO_REPORTE} caracteres.`;
  return "";
}

export type ObjetoDeReporte = { lugarId?: number | null; comunidadId?: number | null; eventoId?: number | null };

export function cuerpoReporte(motivo: MotivoReporte, descripcion: string, objeto: ObjetoDeReporte = {}) {
  return {
    motivo,
    descripcion: descripcion.trim(),
    lugarId: motivo === "LUGAR_INCORRECTO" ? (objeto.lugarId ?? null) : null,
    comunidadId: motivo === "COMUNIDAD_INAPROPIADA" ? (objeto.comunidadId ?? null) : null,
    eventoId: motivo === "EVENTO_INAPROPIADO" ? (objeto.eventoId ?? null) : null,
  };
}

export function enlaceMisReportes(reporteId?: number | null): string {
  return reporteId ? `/perfil?pestana=mis-reportes&reporte=${reporteId}` : "/perfil?pestana=mis-reportes";
}
