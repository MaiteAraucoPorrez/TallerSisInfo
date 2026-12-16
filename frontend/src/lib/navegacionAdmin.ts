/** Secciones del Panel Admin: cómo se agrupan en la barra lateral y cuál está abierta según la URL (?pestana=…). */

export type Seccion =
  | "reportes"
  | "alertas"
  | "comunidades"
  | "catalogo"
  | "zonas"
  | "categorias"
  | "usuarios"
  | "administradores"
  | "metricas"
  | "auditoria";

/** «pendientes» es la pantalla de entrada (/admin sin parámetro): reportes y alertas juntos. */
export type Vista = Seccion | "pendientes";

export type Grupo = "moderacion" | "catalogo" | "personas" | "analisis";

export const GRUPOS: { id: Grupo; nombre: string; secciones: { id: Seccion; nombre: string }[] }[] = [
  {
    id: "moderacion",
    nombre: "Moderación",
    secciones: [
      { id: "reportes", nombre: "Reportes" },
      { id: "alertas", nombre: "Alertas" },
      { id: "comunidades", nombre: "Comunidades" },
    ],
  },
  {
    id: "catalogo",
    nombre: "Catálogo",
    secciones: [
      { id: "catalogo", nombre: "Lugares" },
      { id: "zonas", nombre: "Zonas" },
      { id: "categorias", nombre: "Categorías" },
    ],
  },
  {
    id: "personas",
    nombre: "Personas",
    secciones: [
      { id: "usuarios", nombre: "Usuarios" },
      { id: "administradores", nombre: "Administradores" },
    ],
  },
  {
    id: "analisis",
    nombre: "Análisis",
    secciones: [
      { id: "metricas", nombre: "Métricas" },
      { id: "auditoria", nombre: "Auditoría RAG" },
    ],
  },
];

export const vistaDe = (pedida: string | null): Vista =>
  GRUPOS.some((g) => g.secciones.some((s) => s.id === pedida)) ? (pedida as Seccion) : "pendientes";

export const grupoDe = (vista: Vista): Grupo =>
  GRUPOS.find((g) => g.secciones.some((s) => s.id === vista))?.id ?? "moderacion";

export const rutaSeccion = (seccion: Seccion) => `/admin?pestana=${seccion}`;

export type Pendientes = { reportes?: number; alertas?: number; revision?: number };

export const contadorDeSeccion = (seccion: Seccion, p: Pendientes): number =>
  (seccion === "reportes" ? p.reportes : seccion === "alertas" ? p.alertas : seccion === "catalogo" ? p.revision : 0) ?? 0;

/** La cifra del título del grupo: solo Moderación, con los reportes y las alertas que esperan una decisión. */
export const contadorDeGrupo = (grupo: Grupo, p: Pendientes): number =>
  grupo === "moderacion" ? (p.reportes ?? 0) + (p.alertas ?? 0) : 0;

/** El panel avisa al menú que las cifras cambiaron, sin que el menú tenga que volver a pedirlas. */
export const AVISO_PENDIENTES = "breaku:pendientes-admin";

export function avisarPendientes(pendientes: Pendientes) {
  window.dispatchEvent(new CustomEvent<Pendientes>(AVISO_PENDIENTES, { detail: pendientes }));
}
