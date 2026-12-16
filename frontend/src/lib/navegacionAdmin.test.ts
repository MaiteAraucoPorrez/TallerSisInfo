import assert from "node:assert/strict";
import { test } from "node:test";
import { GRUPOS, contadorDeGrupo, contadorDeSeccion, grupoDe, rutaSeccion, vistaDe } from "./navegacionAdmin.ts";
import { rutaNotificacion } from "./reglasNotificaciones.ts";

test("los grupos y sus secciones van en el orden acordado", () => {
  assert.deepEqual(
    GRUPOS.map((g) => [g.nombre, g.secciones.map((s) => s.nombre)]),
    [
      ["Moderación", ["Reportes", "Alertas", "Comunidades"]],
      ["Catálogo", ["Lugares", "Zonas", "Categorías"]],
      ["Personas", ["Usuarios", "Administradores"]],
      ["Análisis", ["Métricas", "Auditoría RAG"]],
    ],
  );
});

test("cada sección tiene su URL y se recupera al recargar", () => {
  for (const g of GRUPOS) {
    for (const s of g.secciones) {
      const pestana = new URL(rutaSeccion(s.id), "http://localhost").searchParams.get("pestana");
      assert.equal(vistaDe(pestana), s.id);
      assert.equal(grupoDe(s.id), g.id);
    }
  }
});

test("sin parámetro (o con uno desconocido) se entra por lo pendiente, dentro de Moderación", () => {
  assert.equal(vistaDe(null), "pendientes");
  assert.equal(vistaDe("otra"), "pendientes");
  assert.equal(grupoDe("pendientes"), "moderacion");
});

test("los enlaces de las notificaciones siguen abriendo su sección", () => {
  for (const [tipo, seccion] of [["REPORTE_NUEVO", "reportes"], ["ALERTA_REPORTES_ACUMULADOS", "alertas"]] as const) {
    const ruta = rutaNotificacion({ tipo }) as string;
    assert.equal(vistaDe(new URL(ruta, "http://localhost").searchParams.get("pestana")), seccion);
  }
});

test("los contadores salen junto a su sección y Moderación suma reportes y alertas", () => {
  const p = { reportes: 3, alertas: 2, revision: 4 };
  assert.equal(contadorDeSeccion("reportes", p), 3);
  assert.equal(contadorDeSeccion("alertas", p), 2);
  assert.equal(contadorDeSeccion("catalogo", p), 4);
  assert.equal(contadorDeSeccion("comunidades", p), 0);
  assert.equal(contadorDeGrupo("moderacion", p), 5);
  assert.equal(contadorDeGrupo("catalogo", p), 0);
  assert.equal(contadorDeGrupo("moderacion", {}), 0);
});
