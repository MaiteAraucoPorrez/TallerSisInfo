export type HorarioLugar = {
  apertura: string;
  cierre: string;
  apertura2?: string | null;
  cierre2?: string | null;
  cierraALas?: string | null;
  abreALas?: string | null;
};

export const HORARIO_NO_DISPONIBLE = "Horario no disponible";

export const TODO_EL_DIA = { apertura: "00:00", cierre: "23:59" } as const;

export const esTodoElDia = (h: { apertura: string; cierre: string }) =>
  h.apertura === TODO_EL_DIA.apertura && h.cierre === TODO_EL_DIA.cierre;

export const textoHorario = (h: HorarioLugar | null | undefined) =>
  !h
    ? HORARIO_NO_DISPONIBLE
    : esTodoElDia(h)
      ? "Abierto todo el día"
      : `Atiende de ${h.apertura} a ${h.cierre}${h.apertura2 && h.cierre2 ? ` y de ${h.apertura2} a ${h.cierre2}` : ""}`;

const aMinutos = (hora: string) => {
  const [h, m] = hora.split(":").map(Number);
  return h * 60 + m;
};
const aHora = (minutos: number) => `${String(Math.floor(minutos / 60)).padStart(2, "0")}:${String(minutos % 60).padStart(2, "0")}`;

export const CIERRE_MAXIMO = "23:30";

export const TURNO_PARTIDO = { apertura: "09:00", cierre: "12:00", apertura2: "15:30", cierre2: "20:30" } as const;

export const aperturaMinimaSegundoTurno = (cierre: string) => aHora(Math.min(aMinutos(cierre) + 5, aMinutos(CIERRE_MAXIMO)));

export function errorTurnos(h: { apertura: string; cierre: string; apertura2: string; cierre2: string }, conSegundo: boolean): string | null {
  if (h.cierre <= h.apertura) return "El cierre tiene que ser después de la apertura.";
  if (!conSegundo) return null;
  if (h.apertura2 <= h.cierre) return `El segundo turno tiene que abrir después de las ${h.cierre}, cuando cierra el primero.`;
  if (h.cierre2 <= h.apertura2) return "El segundo turno tiene que cerrar después de abrir.";
  return null;
}

export const avisosHorario = (h: HorarioLugar | null | undefined): string[] =>
  h ? [h.abreALas && `Abre a las ${h.abreALas}`, h.cierraALas && `Cierra a las ${h.cierraALas}`].filter((a): a is string => Boolean(a)) : [];
