import test from "node:test";
import assert from "node:assert/strict";
import { errorFinDeClase, errorInicioDeClase, horaInicioMaximaPara, horaMaximaPara, notaRangoDeClases } from "./reglasDiasDeClase.ts";

test("de lunes a viernes las clases terminan hasta las 21:00", () => {
  for (const dia of [1, 2, 3, 4, 5]) {
    assert.equal(horaMaximaPara(dia), "21:00");
    assert.equal(horaInicioMaximaPara(dia), "20:15");
    assert.equal(errorFinDeClase(dia, "21:00"), null);
    assert.equal(errorFinDeClase(dia, "21:05"), "Las clases terminan, como muy tarde, a las 21:00.");
  }
});

test("los sábados las clases terminan hasta las 15:00", () => {
  assert.equal(horaMaximaPara(6), "15:00");
  assert.equal(errorInicioDeClase(6, "14:15"), null);
  assert.equal(errorInicioDeClase(6, "14:20"), "Los sábados las clases empiezan, como muy tarde, a las 14:15.");
  assert.equal(errorFinDeClase(6, "15:00"), null);
  assert.equal(errorFinDeClase(6, "15:05"), "Los sábados las clases terminan, como muy tarde, a las 15:00.");
});

test("todos los días empiezan desde las 07:15", () => {
  assert.equal(errorInicioDeClase(1, "07:10"), "Las clases empiezan desde las 07:15.");
  assert.equal(errorInicioDeClase(6, "07:10"), "Las clases empiezan desde las 07:15.");
  assert.equal(errorInicioDeClase(6, "07:15"), null);
});

test("la nota del formulario cambia según el día", () => {
  assert.match(notaRangoDeClases(6), /^Los sábados hay clases de 07:15 a 15:00/);
  assert.match(notaRangoDeClases(1), /^De lunes a viernes hay clases de 07:15 a 21:00/);
});
