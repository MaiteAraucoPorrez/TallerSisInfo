import { SesionDeAfiche, textoNumeroSesion } from "@/lib/reglasSesionesFlyer";
import estilos from "./ChipSesion.module.css";

export default function ChipSesion({ sesion }: { sesion: SesionDeAfiche | null | undefined }) {
  const texto = textoNumeroSesion(sesion);
  return texto ? <span className={estilos.chip}>{texto}</span> : null;
}
