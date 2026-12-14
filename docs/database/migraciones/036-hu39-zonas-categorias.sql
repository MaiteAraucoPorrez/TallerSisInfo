SET NAMES utf8mb4;

-- HU39 (issue #405): el administrador crea, edita y desactiva zonas (campus) y categorías desde el panel.
-- Actualiza el esquema a la versión con categoria.activa y con CATEGORIA en el historial de cambios.
-- Se ejecuta UNA sola vez, con la base de datos ya seleccionada (sin USE, como seed-dev.sql),
-- con --default-character-set=utf8mb4. No hace falta en una base nueva creada con el schema.sql actual.
-- Si falla con "Duplicate column name 'activa'", la migración ya estaba aplicada.
-- Se deshace con reversa/036-hu39-zonas-categorias-reversa.sql.

-- Qué cambia:
--   · categoria.activa: una categoría se puede desactivar sin borrarla, porque lugar.categoria_id no permite
--     borrar la fila y los lugares asociados tienen que conservarse. Las formularios nuevos solo ofrecen las activas.
--   · ck_hist_entidad: historial_cambio admite CATEGORIA (además de ZONA) para registrar quién creó, editó
--     o desactivó cada zona o categoría. Se amplía, no se restringe.

ALTER TABLE categoria
  ADD COLUMN activa BOOLEAN NOT NULL DEFAULT TRUE AFTER nombre;

ALTER TABLE historial_cambio
  DROP CHECK ck_hist_entidad,
  ADD CONSTRAINT ck_hist_entidad CHECK (entidad IN ('USUARIO','LUGAR','ZONA','EVENTO','CATEGORIA'));
