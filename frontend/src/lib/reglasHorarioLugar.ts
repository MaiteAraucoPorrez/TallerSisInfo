export type HorarioLugar = {
  apertura: string;
  cierre: string;
  cierraALas?: string | null;
  abreALas?: string | null;
};

export const HORARIO_NO_DISPONIBLE = "Horario no disponible";

export const TODO_EL_DIA = { apertura: "00:00", cierre: "23:59" } as const;

export const esTodoElDia = (h: { apertura: string; cierre: string }) =>
  h.apertura === TODO_EL_DIA.apertura && h.cierre === TODO_EL_DIA.cierre;

export const textoHorario = (h: HorarioLugar | null | undefined) =>
  !h ? HORARIO_NO_DISPONIBLE : esTodoElDia(h) ? "Abierto todo el día" : `Atiende de ${h.apertura} a ${h.cierre}`;

export const avisosHorario = (h: HorarioLugar | null | undefined): string[] =>
  h ? [h.abreALas && `Abre a las ${h.abreALas}`, h.cierraALas && `Cierra a las ${h.cierraALas}`].filter((a): a is string => Boolean(a)) : [];
