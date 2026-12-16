SET NAMES utf8mb4;

-- Reversa de la 035 (HU31): borra la tabla verificacion_correo (se pierden los enlaces pendientes; los usuarios no cambian).
-- El UPDATE de correo_verificado de la 035 NO se deshace: no se sabe qué valor tenía cada cuenta antes y marcarlas como
-- verificadas es lo correcto para las de Google y las de admin. Antes de volver al backend anterior no hace falta nada más.

DROP TABLE IF EXISTS verificacion_correo;
