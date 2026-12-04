import assert from "node:assert/strict";
import { test } from "node:test";
import { debeCambiarContrasena, errorAltaAdministrador, haceCuanto, textoAlta } from "./reglasAdministradores.ts";

test("el alta pide nombre y correo institucional, igual que el servidor", () => {
  assert.equal(errorAltaAdministrador("Ana Quiroga", "ana.quiroga@ucb.edu.bo"), null);
  assert.equal(errorAltaAdministrador("Ana Quiroga", " Ana.Quiroga@UCB.edu.bo "), null);
  assert.match(errorAltaAdministrador("An", "ana@ucb.edu.bo") ?? "", /al menos 3/);
  assert.match(errorAltaAdministrador("Ana Quiroga", "ana@gmail.com") ?? "", /@ucb\.edu\.bo/);
  assert.match(errorAltaAdministrador("Ana Quiroga", "ana@@ucb.edu.bo") ?? "", /@ucb\.edu\.bo/);
});

test("debajo de cada cuenta se ve quién la agregó", () => {
  assert.match(textoAlta("Maite Arauco", "2026-12-03T20:00:00Z"), /^Agregada por Maite Arauco · /);
  assert.match(textoAlta(null, "2026-11-01T20:00:00Z"), /^Cuenta inicial · /);
});

test("la actividad dice hace cuánto", () => {
  const ahora = new Date("2026-12-03T20:00:00Z");
  assert.equal(haceCuanto("2026-12-03T19:59:40Z", ahora), "recién");
  assert.equal(haceCuanto("2026-12-03T19:45:00Z", ahora), "hace 15 min");
  assert.equal(haceCuanto("2026-12-03T17:00:00Z", ahora), "hace 3 h");
  assert.equal(haceCuanto("2026-12-02T18:00:00Z", ahora), "ayer");
  assert.equal(haceCuanto("2026-11-30T20:00:00Z", ahora), "hace 3 días");
});

test("con contraseña temporal, el panel lleva a Mi cuenta (y ahí deja estar)", () => {
  assert.equal(debeCambiarContrasena(true, "/admin"), true);
  assert.equal(debeCambiarContrasena(true, "/admin/cuenta"), false);
  assert.equal(debeCambiarContrasena(false, "/admin"), false);
  assert.equal(debeCambiarContrasena(undefined, "/admin"), false);
});
