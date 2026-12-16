import assert from "node:assert/strict";
import { test } from "node:test";
import {
  LARGO_MAXIMO_CATEGORIA,
  LARGO_MAXIMO_ZONA,
  codigoDeError,
  datosZona,
  esNombreRepetido,
  esUltimaZonaActiva,
  limpiarNombre,
  numero,
  opcionesCategoria,
  textoConfirmarDesactivar,
  validarFormulario,
  validarNombre,
  validarZona,
} from "./reglasCatalogoAdmin.ts";

test("HU39: los nombres se limpian de espacios de más", () => {
  assert.equal(limpiarNombre("  Campus   UCB  "), "Campus UCB");
  assert.equal(limpiarNombre("   "), "");
});

test("HU39: el nombre de la zona va hasta 80 caracteres y el de la categoría hasta 50", () => {
  assert.equal(validarNombre("zona", "a".repeat(LARGO_MAXIMO_ZONA)), null);
  assert.ok(validarNombre("zona", "a".repeat(LARGO_MAXIMO_ZONA + 1)));
  assert.equal(validarNombre("categoria", "a".repeat(LARGO_MAXIMO_CATEGORIA)), null);
  assert.ok(validarNombre("categoria", "a".repeat(LARGO_MAXIMO_CATEGORIA + 1)));
  assert.ok(validarNombre("categoria", "   "));
});

test("HU39: una zona válida no da error", () => {
  assert.equal(validarZona("Campus UCB Cochabamba", -17.371672, -66.143916, 500), null);
});

test("HU39: coordenadas y radio fuera de rango dan error", () => {
  assert.ok(validarZona("Campus", -91, -66, 500));
  assert.ok(validarZona("Campus", -17, -181, 500));
  assert.ok(validarZona("Campus", -17, -66, 49));
  assert.ok(validarZona("Campus", -17, -66, 10001));
});

test("HU39: un campo vacío no se convierte en la coordenada 0", () => {
  assert.equal(numero(""), null);
  assert.equal(numero("   "), null);
  assert.equal(numero("abc"), null);
  assert.equal(numero("0"), 0);
  assert.equal(numero("-17,5"), -17.5);
  assert.ok(validarZona("Campus", numero(""), numero("-66"), numero("500")));
  assert.ok(validarZona("Campus", numero("-17"), numero(""), numero("500")));
  assert.ok(validarZona("Campus", numero("-17"), numero("-66"), numero("")));
});

test("HU39: una categoría se guarda solo con el nombre, sin pedir ubicación", () => {
  const campos = { nombre: "Arte", latitud: "", longitud: "", radio: "" };
  assert.equal(validarFormulario("categoria", campos), null);
  assert.ok(validarFormulario("categoria", { ...campos, nombre: " " }));
  assert.match(validarFormulario("zona", campos)!, /latitud/);
});

test("HU39: los datos de la zona salen limpios y como números", () => {
  const campos = { nombre: "  Campus   UCB ", latitud: "-17,37", longitud: "-66.14", radio: "500" };
  assert.equal(validarFormulario("zona", campos), null);
  assert.deepEqual(datosZona(campos), { nombre: "Campus UCB", latitud: -17.37, longitud: -66.14, radioMaxM: 500 });
});

test("HU39: no se puede desactivar la única zona activa", () => {
  const zonas = [{ id: 1, activa: false }, { id: 2, activa: true }];
  assert.equal(esUltimaZonaActiva(zonas, 2), true);
  assert.equal(esUltimaZonaActiva([...zonas, { id: 3, activa: true }], 2), false);
});

test("HU39: antes de desactivar se dice cuántos lugares tiene", () => {
  const texto = textoConfirmarDesactivar("zona", "Campus UCB", 13);
  assert.match(texto, /Campus UCB/);
  assert.match(texto, /13 lugares asociados/);
  assert.match(texto, /se conservan/);
  assert.match(textoConfirmarDesactivar("categoria", "Estudio", 1), /1 lugar asociado/);
  assert.doesNotMatch(textoConfirmarDesactivar("categoria", "Estudio", 0), /lugares asociados/);
});

test("HU39: al editar se ofrece la categoría actual aunque esté desactivada", () => {
  assert.deepEqual(opcionesCategoria([{ id: 1, nombre: "Comida" }], { id: 2, nombre: "Estudio" }), [
    { valor: "1", etiqueta: "Comida" },
    { valor: "2", etiqueta: "Estudio (desactivada)" },
  ]);
  assert.equal(opcionesCategoria([{ id: 2, nombre: "Estudio" }], { id: 2, nombre: "Estudio" }).length, 1);
});

test("HU39: el conflicto de nombre se reconoce por su código", () => {
  assert.equal(codigoDeError({ codigo: "NOMBRE_REPETIDO" }), "NOMBRE_REPETIDO");
  assert.equal(esNombreRepetido({ codigo: "NOMBRE_REPETIDO" }), true);
  assert.equal(esNombreRepetido({ codigo: "VALIDACION" }), false);
  assert.equal(esNombreRepetido(new Error("otro")), false);
});
