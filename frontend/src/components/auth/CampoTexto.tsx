import styles from "./LoginForm.module.css";

type Props = {
  id: string;
  etiqueta: string;
  tipo?: "text" | "email";
  autoComplete: string;
  placeholder?: string;
  valor: string;
  alCambiar: (valor: string) => void;
  error?: string;
};

export default function CampoTexto({ id, etiqueta, tipo = "text", autoComplete, placeholder, valor, alCambiar, error }: Props) {
  return (
    <div className={styles.campo}>
      <label htmlFor={id}>{etiqueta}</label>
      <input
        id={id}
        type={tipo}
        autoComplete={autoComplete}
        placeholder={placeholder}
        value={valor}
        onChange={(e) => alCambiar(e.target.value)}
        aria-invalid={error ? true : undefined}
        aria-describedby={error ? `error-${id}` : undefined}
      />
      {error && (
        <span id={`error-${id}`} className={styles.errorCampo}>
          {error}
        </span>
      )}
    </div>
  );
}
