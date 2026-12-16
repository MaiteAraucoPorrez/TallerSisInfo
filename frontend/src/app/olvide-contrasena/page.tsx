import type { Metadata } from "next";
import MarcoAcceso from "@/components/auth/MarcoAcceso";
import OlvideContrasena from "@/components/auth/OlvideContrasena";

export const metadata: Metadata = { title: "Olvidé mi contraseña · BreakU" };

/** HU40: pedir el enlace para restablecer la contraseña. */
export default function PaginaOlvideContrasena() {
  return (
    <MarcoAcceso>
      <OlvideContrasena />
    </MarcoAcceso>
  );
}
