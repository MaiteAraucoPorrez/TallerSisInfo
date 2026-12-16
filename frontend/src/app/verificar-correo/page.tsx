import type { Metadata } from "next";
import MarcoAcceso from "@/components/auth/MarcoAcceso";
import VerificarCorreo from "@/components/auth/VerificarCorreo";

export const metadata: Metadata = {
  title: "Verifica tu correo · BreakU",
  // La URL lleva el token: que no viaje en el encabezado Referer.
  referrer: "no-referrer",
};

type Props = {
  searchParams: Promise<{ token?: string }>;
};

/** HU31: a donde lleva el enlace del correo de verificación. */
export default async function PaginaVerificarCorreo({ searchParams }: Props) {
  const { token } = await searchParams;
  return (
    <MarcoAcceso>
      <VerificarCorreo token={typeof token === "string" ? token : ""} />
    </MarcoAcceso>
  );
}
