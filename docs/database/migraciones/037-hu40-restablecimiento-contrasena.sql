SET NAMES utf8mb4;

-- HU40 (issue #414): «Olvidé mi contraseña» con un enlace por correo. Lleva una base con la 036 a la versión actual de
-- schema.sql. Se ejecuta UNA sola vez, con la base de datos ya seleccionada (sin USE). No hace falta en una base nueva
-- creada con el schema.sql actual. Se deshace con reversa/037-hu40-restablecimiento-contrasena-reversa.sql.
-- Si falla con "Table 'restablecimiento_contrasena' already exists", la migración ya estaba aplicada.
--
-- IMPORTANTE: correrla ANTES de desplegar el backend de HU40. Ese backend también borra de esta tabla al purgar una
-- cuenta (baja o eliminación), así que sin ella la purga falla.
--
-- Qué cambia:
--   · restablecimiento_contrasena: un enlace por fila. Solo se guarda el hash SHA-256 del token (hexadecimal, 64
--     caracteres), nunca el token. Vence en 1 h (expira_en) y es de un solo uso (usado_en). Pedir otro deja vencidos los
--     anteriores. Si se borra el usuario, se borran sus enlaces (ON DELETE CASCADE); la purga además los borra de forma
--     explícita porque la baja conserva la fila de usuario. ix_restab_usuario (usuario_id, created_at) sirve para contar
--     los pedidos (1 por minuto y 5 por hora por cuenta).

CREATE TABLE restablecimiento_contrasena (
  id          BIGINT       NOT NULL AUTO_INCREMENT,
  usuario_id  INT          NOT NULL,
  token_hash  CHAR(64)     NOT NULL,
  expira_en   DATETIME(6)  NOT NULL,
  usado_en    DATETIME(6)  NULL,
  created_at  DATETIME(6)  NOT NULL DEFAULT (UTC_TIMESTAMP(6)),
  PRIMARY KEY (id),
  CONSTRAINT uq_restab_token UNIQUE (token_hash),
  KEY ix_restab_usuario (usuario_id, created_at),
  CONSTRAINT fk_restab_usuario FOREIGN KEY (usuario_id) REFERENCES usuario (id) ON DELETE CASCADE
) ENGINE=InnoDB;
