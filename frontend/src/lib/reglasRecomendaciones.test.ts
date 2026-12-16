import assert from "node:assert/strict";
import { test } from "node:test";
import { avisosHorario, textoHorario } from "./reglasHorarioLugar.ts";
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

// HU36: horario de atención.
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
