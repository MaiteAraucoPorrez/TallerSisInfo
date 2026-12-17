SET NAMES utf8mb4;

-- Estado de ánimo de un evento (etiquetas opcionales para «Por cómo me siento»). Lleva una base con la 037 a la versión
-- actual de schema.sql. Se ejecuta UNA sola vez, con la base de datos ya seleccionada (sin USE). No hace falta en una
-- base nueva creada con el schema.sql actual. Se deshace con reversa/038-evento-animo-reversa.sql.
-- Si falla con "Table 'evento_animo' already exists", la migración ya estaba aplicada.
--
-- IMPORTANTE: correrla ANTES de desplegar el backend que lee y guarda los ánimos de los eventos.
--
-- Qué cambia:
--   · evento_animo: un ánimo por fila. Un evento puede tener varios (cansado, enfocado, energia, social) o ninguno: los
--     eventos que ya existen quedan sin ánimo y no se recomiendan por cómo se siente el estudiante. La clave primaria
--     (evento_id, animo) evita repetidos. Si se borra el evento, se borran sus ánimos (ON DELETE CASCADE).

CREATE TABLE evento_animo (
  evento_id  INT          NOT NULL,
  animo      VARCHAR(10)  NOT NULL,
  PRIMARY KEY (evento_id, animo),
  KEY ix_evento_animo_animo (animo),
  CONSTRAINT ck_evento_animo CHECK (animo IN ('cansado','enfocado','energia','social')),
  CONSTRAINT fk_evento_animo_evento FOREIGN KEY (evento_id) REFERENCES evento (id) ON DELETE CASCADE
) ENGINE=InnoDB;
