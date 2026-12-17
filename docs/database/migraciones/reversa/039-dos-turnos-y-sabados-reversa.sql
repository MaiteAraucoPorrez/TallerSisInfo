SET NAMES utf8mb4;

-- Reversa de la 039: quita el segundo turno de los lugares (se pierde ese dato; el primer turno no cambia) y el tope del
-- sábado. Antes hay que volver al backend anterior. Los tramos «después de clases» del sábado se rehacen solos cuando el
-- estudiante guarda su horario.

ALTER TABLE horario DROP CHECK ck_horario_sabado;

ALTER TABLE lugar DROP CHECK ck_lugar_turno_2;

ALTER TABLE lugar
  DROP COLUMN hora_cierre_2,
  DROP COLUMN hora_apertura_2;
