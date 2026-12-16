/** HU36: horario de atención de un lugar (horas `HH:mm` de Bolivia). Los avisos los decide el backend según el puente. */
export type HorarioLugar = {
  apertura: string;
  cierre: string;
  /** Solo si cierra antes de que termine el puente. */
  cierraALas?: string | null;
  /** Solo si todavía está cerrado cuando empieza el puente. */
  abreALas?: string | null;
};

export const HORARIO_NO_DISPONIBLE = "Horario no disponible";

/** «Atiende de 10:30 a 14:00». Sin horario cargado no se inventa nada ni se dice que está cerrado. */
export const textoHorario = (h: HorarioLugar | null | undefined) =>
  h ? `Atiende de ${h.apertura} a ${h.cierre}` : HORARIO_NO_DISPONIBLE;

/** Los avisos para este puente, en el orden en que le pasan al estudiante: primero abre, después cierra. */
export const avisosHorario = (h: HorarioLugar | null | undefined): string[] =>
  h ? [h.abreALas && `Abre a las ${h.abreALas}`, h.cierraALas && `Cierra a las ${h.cierraALas}`].filter((a): a is string => Boolean(a)) : [];
