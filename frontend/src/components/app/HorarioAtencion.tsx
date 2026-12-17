import { HorarioLugar, avisosHorario, textoHorario } from "@/lib/reglasHorarioLugar";
import { IconoReloj } from "./Iconos";
import estilos from "./HorarioAtencion.module.css";

export default function HorarioAtencion({ horario }: { horario: HorarioLugar | null | undefined }) {
  return (
    <p className={estilos.horario} data-sin-horario={!horario || undefined}>
      <span className={estilos.atiende}>
        <IconoReloj tamano={14} /> {textoHorario(horario)}
      </span>
      {avisosHorario(horario).map((aviso) => (
        <strong key={aviso} className={estilos.aviso}>
          {aviso}
        </strong>
      ))}
    </p>
  );
}
