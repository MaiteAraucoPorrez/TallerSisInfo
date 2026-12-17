SET NAMES utf8mb4;

-- Reversa de la 038: borra la tabla evento_animo (se pierden los ánimos de los eventos; los eventos no cambian).
-- Antes hay que volver al backend anterior.

DROP TABLE IF EXISTS evento_animo;
