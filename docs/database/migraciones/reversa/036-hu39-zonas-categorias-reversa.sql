SET NAMES utf8mb4;

-- Deshace la migración 036-hu39-zonas-categorias.sql (HU39, issue #405).
-- Se ejecuta con la base de datos ya seleccionada (sin USE), con --default-character-set=utf8mb4.
-- Las categorías desactivadas vuelven a estar activas: la columna se elimina, no se conserva su valor.

DELETE FROM historial_cambio WHERE entidad = 'CATEGORIA';

ALTER TABLE historial_cambio
  DROP CHECK ck_hist_entidad,
  ADD CONSTRAINT ck_hist_entidad CHECK (entidad IN ('USUARIO','LUGAR','ZONA','EVENTO'));

ALTER TABLE categoria DROP COLUMN activa;
