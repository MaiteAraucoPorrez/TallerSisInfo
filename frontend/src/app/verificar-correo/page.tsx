import type { Metadata } from "next";
import EscenaLogin from "@/components/auth/EscenaLogin";
import PanelMarca from "@/components/auth/PanelMarca";
import VerificarCorreo from "@/components/auth/VerificarCorreo";
import styles from "../login/login.module.css";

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
    <div className={styles.pagina}>
      <EscenaLogin />
      <div className={styles.soloCelular}>
        <PanelMarca />
      </div>
      <main className={styles.principal}>
        <div className={styles.tarjeta}>
          <VerificarCorreo token={typeof token === "string" ? token : ""} />
        </div>
      </main>
    </div>
  );
}
