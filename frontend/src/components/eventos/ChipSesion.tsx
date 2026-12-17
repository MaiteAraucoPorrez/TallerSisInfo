import { SesionDeAfiche, textoNumeroSesion } from "@/lib/reglasSesionesFlyer";
import estilos from "./ChipSesion.module.css";

/** HU34: «Sesión 2 de 3» en un evento que salió de un afiche con varias fechas. No muestra nada si es un evento suelto. */
export default function ChipSesion({ sesion }: { sesion: SesionDeAfiche | null | undefined }) {
  const texto = textoNumeroSesion(sesion);
  return texto ? <span className={estilos.chip}>{texto}</span> : null;
}
