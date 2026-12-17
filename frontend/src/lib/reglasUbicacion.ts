export const CLAVE_AVISO_UBICACION = "breaku:aviso-ubicacion-visto";

type EstadoParaAviso = {
  consentimientoActivo: boolean;
  zonaActual?: { id: number } | null;
} | null;

export function debeMostrarAvisoUbicacion(estado: EstadoParaAviso, visto: boolean): boolean {
  return estado !== null && !estado.consentimientoActivo && !estado.zonaActual && !visto;
}
