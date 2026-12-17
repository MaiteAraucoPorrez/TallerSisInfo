SET NAMES utf8mb4;

-- Segundo turno en el horario de los lugares (HU36) y tope de las clases del sábado (HU2). Lleva una base con la 038 a la
-- versión actual de schema.sql. Se ejecuta UNA sola vez, con la base de datos ya seleccionada (sin USE). No hace falta en
-- una base nueva creada con el schema.sql actual. Se deshace con reversa/039-dos-turnos-y-sabados-reversa.sql.
-- Si falla con "Duplicate column name 'hora_apertura_2'", la migración ya estaba aplicada.
--
-- IMPORTANTE: correrla ANTES de desplegar el backend que lee el segundo turno. Solo agrega: el backend anterior sigue igual.
--
-- Qué cambia:
--   · lugar.hora_apertura_2 y hora_cierre_2: el segundo turno de un lugar que cierra a mediodía (09:00–12:00 y
--     15:30–20:30). NULL/NULL = un solo turno, como hasta ahora. Los lugares que ya existen no cambian.
--   · ck_lugar_turno_2: el segundo turno va completo, necesita el primero y empieza después de que el primero cierra.
--   · ck_horario_sabado: los sábados las clases terminan, como muy tarde, a las 15:00. El domingo no hay clases
--     (ck_horario_dia ya va de 1 a 6).
--
-- Antes de correrla, esta consulta tiene que salir vacía (si no, hay que corregir esas clases):
--   SELECT id, usuario_id, materia, hora_inicio, hora_fin FROM horario WHERE dia_semana = 6 AND hora_fin > '15:00:00';

ALTER TABLE lugar
  ADD COLUMN hora_apertura_2 TIME NULL AFTER hora_cierre,
  ADD COLUMN hora_cierre_2   TIME NULL AFTER hora_apertura_2,
  ADD CONSTRAINT ck_lugar_turno_2 CHECK ((hora_apertura_2 IS NULL AND hora_cierre_2 IS NULL)
                                      OR (hora_cierre IS NOT NULL AND hora_apertura_2 IS NOT NULL AND hora_cierre_2 IS NOT NULL
                                          AND hora_apertura_2 > hora_cierre AND hora_cierre_2 > hora_apertura_2));

ALTER TABLE horario
  ADD CONSTRAINT ck_horario_sabado CHECK (dia_semana <> 6 OR hora_fin <= '15:00:00');

-- El tiempo «después de clases» del sábado también termina a las 15:00.
DELETE FROM puente
WHERE dia_semana = 6 AND tipo = 'DESPUES_DE_CLASES' AND TIME_TO_SEC(TIMEDIFF('15:00:00', hora_inicio)) < 45 * 60;

UPDATE puente SET hora_fin = '15:00:00'
WHERE dia_semana = 6 AND tipo = 'DESPUES_DE_CLASES' AND hora_fin > '15:00:00';
