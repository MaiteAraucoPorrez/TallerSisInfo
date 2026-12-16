import type { Metadata } from "next";
import MarcoAcceso from "@/components/auth/MarcoAcceso";
import RestablecerContrasena from "@/components/auth/RestablecerContrasena";

export const metadata: Metadata = {
  title: "Restablece tu contraseña · BreakU",
  // La URL lleva el token: que no viaje en el encabezado Referer.
  referrer: "no-referrer",
};

type Props = {
  searchParams: Promise<{ token?: string }>;
};

/** HU40: a donde lleva el enlace del correo. Abrirlo no gasta el token: solo al enviar el formulario. */
export default async function PaginaRestablecerContrasena({ searchParams }: Props) {
  const { token } = await searchParams;
  return (
    <MarcoAcceso>
      <RestablecerContrasena token={typeof token === "string" ? token : ""} />
    </MarcoAcceso>
  );
}
