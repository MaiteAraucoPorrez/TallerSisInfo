import type { Metadata } from "next";
import MarcoAcceso from "@/components/auth/MarcoAcceso";
import RestablecerContrasena from "@/components/auth/RestablecerContrasena";

export const metadata: Metadata = {
  title: "Restablece tu contraseña · BreakU",
  referrer: "no-referrer",
};

type Props = {
  searchParams: Promise<{ token?: string }>;
};

export default async function PaginaRestablecerContrasena({ searchParams }: Props) {
  const { token } = await searchParams;
  return (
    <MarcoAcceso>
      <RestablecerContrasena token={typeof token === "string" ? token : ""} />
    </MarcoAcceso>
  );
}
