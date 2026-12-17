import assert from "node:assert/strict";
import { test } from "node:test";
import { aperturaMinimaSegundoTurno, avisosHorario, errorTurnos, textoHorario } from "./reglasHorarioLugar.ts";
import { textoPorQueTeGusta } from "./reglasRecomendaciones.ts";

test("con un motivo arma la frase en minúscula", () => {
  assert.equal(textoPorQueTeGusta(["Deporte"]), "Porque te gustan los planes de deporte");
});

test("con dos motivos los une con «y»", () => {
  assert.equal(textoPorQueTeGusta(["Deporte", "Aire libre"]), "Porque te gustan los planes de deporte y aire libre");
});

test("las siglas se quedan en mayúscula", () => {
  assert.equal(textoPorQueTeGusta(["UCB", "Música"]), "Porque te gustan los planes de UCB y música");
});

test("sin motivos no se muestra nada", () => {
  assert.equal(textoPorQueTeGusta([]), null);
  assert.equal(textoPorQueTeGusta(undefined), null);
  assert.equal(textoPorQueTeGusta(null), null);
  assert.equal(textoPorQueTeGusta(["  "]), null);
});

const horario = { apertura: "10:30", cierre: "14:00", cierraALas: null, abreALas: null };

test("con horario muestra a qué horas atiende", () => {
  assert.equal(textoHorario(horario), "Atiende de 10:30 a 14:00");
});

test("sin horario cargado dice que no está disponible, sin avisos", () => {
  assert.equal(textoHorario(null), "Horario no disponible");
  assert.equal(textoHorario(undefined), "Horario no disponible");
  assert.deepEqual(avisosHorario(null), []);
});

test("un parque sin horas de cierre dice que está abierto todo el día", () => {
  assert.equal(textoHorario({ apertura: "00:00", cierre: "23:59" }), "Abierto todo el día");
});

test("si cierra antes de que termine el puente, avisa la hora de cierre", () => {
  assert.deepEqual(avisosHorario({ ...horario, cierraALas: "14:00" }), ["Cierra a las 14:00"]);
});

test("abierto todo el puente no avisa nada", () => {
  assert.deepEqual(avisosHorario(horario), []);
});

test("si abre y cierra dentro del puente, avisa las dos cosas en orden", () => {
  assert.deepEqual(avisosHorario({ ...horario, abreALas: "10:30", cierraALas: "14:00" }), ["Abre a las 10:30", "Cierra a las 14:00"]);
});

test("con dos turnos muestra los dos", () => {
  assert.equal(textoHorario({ apertura: "09:00", cierre: "12:00", apertura2: "15:30", cierre2: "20:30" }), "Atiende de 09:00 a 12:00 y de 15:30 a 20:30");
  assert.equal(textoHorario({ ...horario, apertura2: null, cierre2: null }), "Atiende de 10:30 a 14:00");
});

test("el segundo turno empieza después de que cierra el primero", () => {
  const turnos = { apertura: "09:00", cierre: "12:00", apertura2: "15:30", cierre2: "20:30" };
  assert.equal(errorTurnos(turnos, true), null);
  assert.equal(errorTurnos({ ...turnos, apertura2: "12:00" }, true), "El segundo turno tiene que abrir después de las 12:00, cuando cierra el primero.");
  assert.equal(errorTurnos({ ...turnos, cierre2: "15:00" }, true), "El segundo turno tiene que cerrar después de abrir.");
  assert.equal(errorTurnos({ ...turnos, cierre: "08:00" }, true), "El cierre tiene que ser después de la apertura.");
  assert.equal(errorTurnos({ ...turnos, apertura2: "12:00" }, false), null);
  assert.equal(aperturaMinimaSegundoTurno("12:00"), "12:05");
  assert.equal(aperturaMinimaSegundoTurno("23:30"), "23:30");
});
