import EscenaLogin from "@/components/auth/EscenaLogin";
import PanelMarca from "@/components/auth/PanelMarca";
import styles from "@/app/login/login.module.css";

/** El marco de las pantallas de acceso fuera del login: video y marca, con el contenido en la tarjeta. */
export default function MarcoAcceso({ children }: { children: React.ReactNode }) {
  return (
    <div className={styles.pagina}>
      <EscenaLogin />
      <div className={styles.soloCelular}>
        <PanelMarca />
      </div>
      <main className={styles.principal}>
        <div className={styles.tarjeta}>{children}</div>
      </main>
    </div>
  );
}
