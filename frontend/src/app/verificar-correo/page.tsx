import type { Metadata } from "next";
import MarcoAcceso from "@/components/auth/MarcoAcceso";
import VerificarCorreo from "@/components/auth/VerificarCorreo";

export const metadata: Metadata = {
  title: "Verifica tu correo · BreakU",
  referrer: "no-referrer",
};

type Props = {
  searchParams: Promise<{ token?: string }>;
};

export default async function PaginaVerificarCorreo({ searchParams }: Props) {
  const { token } = await searchParams;
  return (
    <MarcoAcceso>
      <VerificarCorreo token={typeof token === "string" ? token : ""} />
    </MarcoAcceso>
  );
}
