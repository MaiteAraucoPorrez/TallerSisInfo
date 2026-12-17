import EscenaLogin from "@/components/auth/EscenaLogin";
import LoginForm from "@/components/auth/LoginForm";
import PanelMarca from "@/components/auth/PanelMarca";
import styles from "./login.module.css";

type Props = {
  searchParams: Promise<{ modo?: string }>;
};

export default async function Login({ searchParams }: Props) {
  const { modo } = await searchParams;
  return (
    <div className={styles.pagina}>
      <EscenaLogin />
      <div className={styles.soloCelular}>
        <PanelMarca />
      </div>
      <main className={styles.principal}>
        <div className={styles.tarjeta}>
          <LoginForm key={modo ?? "login"} modoInicial={modo === "registro" ? "registro" : "login"} sobreVideo />
        </div>
      </main>
    </div>
  );
}
