export const SABADO = 6;
export const HORA_MINIMA = "07:15";
export const HORA_MAXIMA = "21:00";
export const HORA_MAXIMA_SABADO = "15:00";
export const HORA_INICIO_MAXIMA = "20:15";
export const HORA_INICIO_MAXIMA_SABADO = "14:15";

export const horaMaximaPara = (dia: number) => (dia === SABADO ? HORA_MAXIMA_SABADO : HORA_MAXIMA);
export const horaInicioMaximaPara = (dia: number) => (dia === SABADO ? HORA_INICIO_MAXIMA_SABADO : HORA_INICIO_MAXIMA);

export function errorInicioDeClase(dia: number, inicio: string): string | null {
  if (inicio < HORA_MINIMA) return `Las clases empiezan desde las ${HORA_MINIMA}.`;
  if (inicio <= horaInicioMaximaPara(dia)) return null;
  return dia === SABADO
    ? `Los sábados las clases empiezan, como muy tarde, a las ${HORA_INICIO_MAXIMA_SABADO}.`
    : `Las clases empiezan, como muy tarde, a las ${HORA_INICIO_MAXIMA}.`;
}

export function errorFinDeClase(dia: number, fin: string): string | null {
  if (fin <= horaMaximaPara(dia)) return null;
  return dia === SABADO
    ? `Los sábados las clases terminan, como muy tarde, a las ${HORA_MAXIMA_SABADO}.`
    : `Las clases terminan, como muy tarde, a las ${HORA_MAXIMA}.`;
}

export const notaRangoDeClases = (dia: number) =>
  dia === SABADO
    ? `Los sábados hay clases de ${HORA_MINIMA} a ${HORA_MAXIMA_SABADO} y duran al menos 45 minutos.`
    : `De lunes a viernes hay clases de ${HORA_MINIMA} a ${HORA_MAXIMA} y duran al menos 45 minutos.`;
