import { pedirApi } from "./api";

export type OpcionTest = { id: string; texto: string };

export type PreguntaTest = {
  id: string;
  bloque: string;
  texto: string;
  tipo: "UNICA" | "MULTIPLE";
  maximo: number;
  opcional: boolean;
  opciones: OpcionTest[];
};

export type RespuestasTest = Record<string, string[]>;

export type TestAfinidad = {
  version: number;
  minutosEstimados: number;
  preguntas: PreguntaTest[];
  completado: boolean;
  respuestas: RespuestasTest | null;
  actualizadoEn: string | null;
};

export const obtenerTest = () => pedirApi<TestAfinidad>("/api/afinidad/test");

export const guardarTest = (respuestas: RespuestasTest) =>
  pedirApi<TestAfinidad>("/api/afinidad/test", { method: "PUT", body: JSON.stringify({ respuestas }) });

export function preguntaLista(p: PreguntaTest, elegidas: string[] | undefined): boolean {
  const n = elegidas?.length ?? 0;
  if (n === 0) return p.opcional;
  return p.tipo === "UNICA" ? n === 1 : n <= p.maximo;
}

export function alternar(p: PreguntaTest, elegidas: string[], opcion: string): string[] {
  if (elegidas.includes(opcion)) return elegidas.filter((o) => o !== opcion);
  if (p.tipo === "UNICA") return [opcion];
  return elegidas.length >= p.maximo ? elegidas : [...elegidas, opcion];
}
