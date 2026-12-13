SET NAMES utf8mb4;

-- HU31: registro con correo @ucb.edu.bo y contraseña, con verificación por correo. Lleva una base con la 034 a la versión
-- actual de schema.sql. Se ejecuta UNA sola vez, con la base de datos ya seleccionada (sin USE). No hace falta en una base
-- nueva creada con el schema.sql actual. Se deshace con reversa/035-hu31-registro-verificacion-correo-reversa.sql.
-- Si falla con "Table 'verificacion_correo' already exists", la tabla ya estaba creada (el UPDATE de abajo se puede repetir).
--
-- IMPORTANTE: correrla ANTES de desplegar el backend de HU31. Ese backend responde 403 al login de una cuenta con
-- correo_verificado = 0, y el UPDATE de abajo es lo que deja verificadas las cuentas que ya entraban.
--
-- Qué cambia:
--   · verificacion_correo: un enlace de verificación por fila. Solo se guarda el hash SHA-256 del token (en hexadecimal,
--     64 caracteres), nunca el token. Vence en 24 h (expira_en) y es de un solo uso (usado_en). Al reenviar, los enlaces
--     anteriores quedan vencidos (expira_en = ahora). Si se borra el usuario, se borran sus enlaces (ON DELETE CASCADE);
--     la purga de cuenta además los borra de forma explícita porque la baja conserva la fila de usuario.
--     ix_verif_usuario (usuario_id, created_at) sirve para contar los reenvíos (1 por minuto y 5 por hora por cuenta).
--   · usuario.password_hash ya es NULL y usuario.correo_verificado ya existe: no hay columnas nuevas en usuario.
--   · Las cuentas de Google y las de admin cuentan como verificadas (las demás quedan como están y se verifican con el
--     reenvío). Los estudiantes que ya existen con contraseña y correo_verificado = 0 quedan sin verificar.

CREATE TABLE verificacion_correo (
  id          BIGINT       NOT NULL AUTO_INCREMENT,
  usuario_id  INT          NOT NULL,
  token_hash  CHAR(64)     NOT NULL,
  expira_en   DATETIME(6)  NOT NULL,
  usado_en    DATETIME(6)  NULL,
  created_at  DATETIME(6)  NOT NULL DEFAULT (UTC_TIMESTAMP(6)),
  PRIMARY KEY (id),
  CONSTRAINT uq_verif_token UNIQUE (token_hash),
  KEY ix_verif_usuario (usuario_id, created_at),
  CONSTRAINT fk_verif_usuario FOREIGN KEY (usuario_id) REFERENCES usuario (id) ON DELETE CASCADE
) ENGINE=InnoDB;

UPDATE usuario SET correo_verificado = 1 WHERE google_sub IS NOT NULL OR rol = 'ADMIN';
