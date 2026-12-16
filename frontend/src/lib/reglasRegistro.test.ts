import assert from "node:assert/strict";
import { test } from "node:test";
import {
  MENSAJE_CORREO_NO_INSTITUCIONAL,
  errorContrasena,
  errorCorreo,
  errorCorreoRecuperacion,
  textoEspera,
  validarContrasenaNueva,
  validarRegistro,
} from "./reglasRegistro.ts";

test("HU31: solo correos @ucb.edu.bo", () => {
  assert.equal(errorCorreo("ana@ucb.edu.bo"), null);
  assert.equal(errorCorreo("  ana@UCB.edu.bo "), null);
  for (const malo of ["ana@gmail.com", "ana@ucb.edu.bo.evil.com", "a@b@ucb.edu.bo", "@ucb.edu.bo", "a b@ucb.edu.bo"])
    assert.equal(errorCorreo(malo), MENSAJE_CORREO_NO_INSTITUCIONAL, malo);
});

test("HU31: la contraseña sigue la misma regla que el backend", () => {
  assert.equal(errorContrasena("breaku2026"), null);
  assert.equal(errorContrasena("Ñandú-2026"), null);
  assert.match(errorContrasena("corta1") ?? "", /al menos 8/);
  assert.match(errorContrasena("soloLetras") ?? "", /una letra y un número/);
  assert.match(errorContrasena("12345678") ?? "", /una letra y un número/);
  assert.match(errorContrasena(" breaku2026") ?? "", /espacios/);
  assert.equal(errorContrasena("a1".repeat(36)), null); // 72 bytes
  assert.match(errorContrasena("a1".repeat(36) + "a") ?? "", /demasiado larga/);
  assert.match(errorContrasena("ñ1".repeat(25)) ?? "", /demasiado larga/); // 75 bytes, 50 letras
});

test("HU31: el formulario pide nombre y que las contraseñas coincidan", () => {
  const bien = { nombre: "Ana", correo: "ana@ucb.edu.bo", contrasena: "breaku2026", confirmacion: "breaku2026" };
  assert.deepEqual(validarRegistro(bien), {});
  assert.deepEqual(Object.keys(validarRegistro({ ...bien, nombre: "  ", confirmacion: "otra2026" })), ["nombre", "confirmacion"]);
});

test("HU31: la espera se muestra en segundos o minutos", () => {
  assert.equal(textoEspera(40), "40 s");
  assert.equal(textoEspera(60), "1 min");
  assert.equal(textoEspera(725), "12 min 5 s");
});

test("HU40: para pedir el enlace sirve cualquier correo con formato válido", () => {
  assert.equal(errorCorreoRecuperacion(" jefe@gmail.com "), null);
  assert.equal(errorCorreoRecuperacion("ana@ucb.edu.bo"), null);
  for (const malo of ["", "ana", "ana@ucb", "a b@ucb.edu.bo"]) assert.notEqual(errorCorreoRecuperacion(malo), null, malo);
});

test("HU40: la contraseña nueva sigue la misma regla y hay que repetirla igual", () => {
  assert.deepEqual(validarContrasenaNueva("breaku2026", "breaku2026"), {});
  assert.match(validarContrasenaNueva("corta1", "corta1").contrasena ?? "", /al menos 8/);
  assert.match(validarContrasenaNueva("soloLetras", "soloLetras").contrasena ?? "", /una letra y un número/);
  assert.deepEqual(Object.keys(validarContrasenaNueva("breaku2026", "breaku2027")), ["confirmacion"]);
  assert.deepEqual(Object.keys(validarContrasenaNueva("", "")), ["contrasena", "confirmacion"]);
});
