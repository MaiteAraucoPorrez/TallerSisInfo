import type { TipoMovimiento } from "./administradores";

export function errorAltaAdministrador(nombre: string, correo: string): string | null {
  const limpio = nombre.trim();
  if (limpio.length < 3) return "Escribe el nombre completo (al menos 3 caracteres).";
  if (limpio.length > 100) return "El nombre no puede superar 100 caracteres.";
  const valor = correo.trim();
  const arroba = valor.lastIndexOf("@");
  if (arroba <= 0 || valor.indexOf("@") !== arroba || valor.slice(arroba + 1).toLowerCase() !== "ucb.edu.bo")
    return "Usa un correo institucional @ucb.edu.bo.";
  if (valor.length > 120) return "El correo no puede superar 120 caracteres.";
  return null;
}

export const ETIQUETA_MOVIMIENTO: Record<TipoMovimiento, string> = {
  LUGAR: "Catálogo",
  EVENTO: "Eventos",
  ADMINISTRADOR: "Administradores",
  CUENTA: "Su cuenta",
  CAMPUS: "Campus",
  CATEGORIA: "Categorías",
  REPORTE: "Reportes",
  SANCION: "Sanciones",
};

export function textoAlta(agregadoPor: string | null, creadoEn: string): string {
  const fecha = new Date(creadoEn).toLocaleDateString("es-BO", { day: "numeric", month: "short", year: "numeric" });
  return agregadoPor ? `Agregada por ${agregadoPor} · ${fecha}` : `Cuenta inicial · ${fecha}`;
}

export function haceCuanto(iso: string, ahora: Date): string {
  const minutos = Math.max(0, Math.round((ahora.getTime() - new Date(iso).getTime()) / 60000));
  if (minutos < 1) return "recién";
  if (minutos < 60) return `hace ${minutos} min`;
  const horas = Math.round(minutos / 60);
  if (horas < 24) return `hace ${horas} h`;
  const dias = Math.round(horas / 24);
  if (dias < 7) return dias === 1 ? "ayer" : `hace ${dias} días`;
  return new Date(iso).toLocaleDateString("es-BO", { day: "numeric", month: "short" });
}

export const debeCambiarContrasena = (contrasenaTemporal: boolean | undefined, ruta: string) =>
  contrasenaTemporal === true && ruta !== RUTA_MI_CUENTA;

export const RUTA_MI_CUENTA = "/admin/cuenta";

export const AVISO_PERFIL_ADMIN = "breaku:perfil-admin";
