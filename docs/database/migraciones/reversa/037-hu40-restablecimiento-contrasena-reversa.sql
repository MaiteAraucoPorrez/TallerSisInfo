SET NAMES utf8mb4;

-- Reversa de la 037 (HU40): borra la tabla restablecimiento_contrasena (se pierden los enlaces pendientes; los usuarios
-- y sus contraseñas no cambian). Antes hay que volver al backend anterior.

DROP TABLE IF EXISTS restablecimiento_contrasena;
