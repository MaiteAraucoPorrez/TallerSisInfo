"use client";

import { useRouter } from "next/navigation";
import { useEffect, useState } from "react";
import { AvisoFlotante, useAviso } from "@/components/app/Aviso";
import FondoVivo from "@/components/app/FondoVivo";
import fotoCuenta from "@/components/app/fotos/admin-cuenta.webp";
import { IconoCandado, IconoPersona } from "@/components/app/Iconos";
import { Entrada, Pieza, seguirPuntero } from "@/components/app/Movimiento";
import { LARGO_MAXIMO_NOMBRE, Perfil, actualizarPerfil, cambiarContrasena, errorContrasenaNueva, obtenerPerfil } from "@/lib/perfil";
import { debeIrAlInicio } from "@/lib/reglasAdmin";
import { AVISO_PERFIL_ADMIN } from "@/lib/reglasAdministradores";
import { useSesion } from "@/lib/useSesion";
import { actualizarNombreSesion, esAdmin } from "@/services/authService";
import estilos from "./cuenta.module.css";

const mensaje = (e: unknown, porDefecto: string) => (e instanceof Error && e.message ? e.message : porDefecto);

/**
 * «Mi cuenta» del administrador: su nombre (con el que firma lo que hace en el panel) y su contraseña. Si otro admin le dio
 * una contraseña temporal, el panel lo trae aquí hasta que cree la suya.
 */
export default function CuentaAdminPage() {
  const router = useRouter();
  const { sesion, listo } = useSesion();
  const fueraDeLugar = debeIrAlInicio(listo, Boolean(sesion), Boolean(sesion && esAdmin(sesion)));
  useEffect(() => {
    if (fueraDeLugar) router.replace("/inicio");
  }, [fueraDeLugar, router]);

  const aviso = useAviso();
  const [perfil, setPerfil] = useState<Perfil | null>(null);
  const [error, setError] = useState("");
  const [nombre, setNombre] = useState("");
  const [errorNombre, setErrorNombre] = useState("");
  const [guardandoNombre, setGuardandoNombre] = useState(false);
  const [actual, setActual] = useState("");
  const [nueva, setNueva] = useState("");
  const [confirmacion, setConfirmacion] = useState("");
  const [errorClave, setErrorClave] = useState("");
  const [guardandoClave, setGuardandoClave] = useState(false);

  useEffect(() => {
    if (!sesion) return;
    let activo = true;
    obtenerPerfil()
      .then((p) => {
        if (!activo) return;
        setPerfil(p);
        setNombre(p.nombre);
      })
      .catch((e) => activo && setError(mensaje(e, "No pudimos cargar tu cuenta.")));
    return () => {
      activo = false;
    };
  }, [sesion]);

  async function guardarNombre(e: React.FormEvent) {
    e.preventDefault();
    if (!perfil || guardandoNombre) return;
    const limpio = nombre.trim();
    if (limpio.length < 3) return setErrorNombre("Escribe tu nombre completo (al menos 3 caracteres).");
    if (limpio === perfil.nombre) return setErrorNombre("");
    setErrorNombre("");
    setGuardandoNombre(true);
    try {
      const actualizado = await actualizarPerfil({ nombre: limpio, carrera: null, semestre: null });
      setPerfil({ ...perfil, ...actualizado });
      actualizarNombreSesion(actualizado.nombre);
      aviso.mostrar("Tu nombre se guardó.");
    } catch (err) {
      setErrorNombre(mensaje(err, "No pudimos guardar tu nombre."));
    } finally {
      setGuardandoNombre(false);
    }
  }

  async function guardarClave(e: React.FormEvent) {
    e.preventDefault();
    if (!perfil || guardandoClave) return;
    if (!actual) return setErrorClave(perfil.contrasenaTemporal ? "Escribe la contraseña temporal que te dieron." : "Escribe tu contraseña actual.");
    const problema = errorContrasenaNueva(nueva, confirmacion);
    if (problema) return setErrorClave(problema);
    setErrorClave("");
    setGuardandoClave(true);
    try {
      await cambiarContrasena(actual, nueva, confirmacion);
      const eraTemporal = perfil.contrasenaTemporal === true;
      setPerfil({ ...perfil, contrasenaTemporal: false });
      setActual("");
      setNueva("");
      setConfirmacion("");
      // El panel deja de traerte aquí: ya tienes tu propia contraseña.
      window.dispatchEvent(new Event(AVISO_PERFIL_ADMIN));
      aviso.mostrar(eraTemporal ? "Listo: ya tienes tu propia contraseña y puedes usar el panel." : "Tu contraseña se cambió.");
    } catch (err) {
      setErrorClave(mensaje(err, "No pudimos cambiar la contraseña."));
    } finally {
      setGuardandoClave(false);
    }
  }

  if (fueraDeLugar) return null;

  return (
    <Entrada as="main" className={estilos.pagina}>
      <Pieza as="header">
        <div className={estilos.portada} onPointerMove={seguirPuntero}>
          <FondoVivo foto={fotoCuenta} enfoque="62% 40%" />
          <span className={estilos.etiqueta}>
            <IconoPersona tamano={14} /> Mi cuenta
          </span>
          <h1>Tu cuenta de administración</h1>
          <p>Lo que apruebes, rechaces o sanciones en el panel queda a tu nombre. Esta cuenta es solo tuya: no la compartas.</p>
        </div>
      </Pieza>

      {error && (
        <p className={estilos.error} role="alert">
          {error}
        </p>
      )}

      {perfil?.contrasenaTemporal && (
        <p className={estilos.temporal} role="status">
          <IconoCandado tamano={18} />
          <span>
            Estás usando una <b>contraseña temporal</b> que te dio otro administrador. Crea la tuya para seguir usando el panel.
          </span>
        </p>
      )}

      <div className={estilos.columnas}>
        <Pieza as="section" className={estilos.tarjeta} aria-labelledby="titulo-datos">
          <h2 id="titulo-datos">Tus datos</h2>
          <form className={estilos.formulario} onSubmit={guardarNombre} noValidate>
            <label className={estilos.campo}>
              Nombre
              <input
                value={nombre}
                onChange={(e) => setNombre(e.target.value)}
                maxLength={LARGO_MAXIMO_NOMBRE}
                disabled={!perfil}
                autoComplete="name"
              />
              <small>Es el que aparece en «Quién hizo qué».</small>
            </label>
            <div className={estilos.dato}>
              <span>Correo</span>
              <strong>{perfil?.correo ?? "…"}</strong>
            </div>
            <div className={estilos.dato}>
              <span>Rol</span>
              <strong>Administrador</strong>
            </div>
            {errorNombre && (
              <p className={estilos.error} role="alert">
                {errorNombre}
              </p>
            )}
            <button type="submit" className="hz-btn hz-btn-primary" disabled={!perfil || guardandoNombre || nombre.trim() === perfil?.nombre}>
              {guardandoNombre ? "Guardando…" : "Guardar nombre"}
            </button>
          </form>
        </Pieza>

        <Pieza as="section" className={estilos.tarjeta} aria-labelledby="titulo-clave">
          <h2 id="titulo-clave">Contraseña</h2>
          <form className={estilos.formulario} onSubmit={guardarClave} noValidate>
            <label className={estilos.campo}>
              {perfil?.contrasenaTemporal ? "Contraseña temporal" : "Contraseña actual"}
              <input type="password" autoComplete="current-password" value={actual} onChange={(e) => setActual(e.target.value)} disabled={!perfil} />
            </label>
            <label className={estilos.campo}>
              Nueva contraseña
              <input
                type="password"
                autoComplete="new-password"
                value={nueva}
                onChange={(e) => setNueva(e.target.value)}
                aria-describedby="reglas-clave-admin"
                disabled={!perfil}
              />
              <small id="reglas-clave-admin">Al menos 8 caracteres, con una letra y un número.</small>
            </label>
            <label className={estilos.campo}>
              Repite la nueva contraseña
              <input
                type="password"
                autoComplete="new-password"
                value={confirmacion}
                onChange={(e) => setConfirmacion(e.target.value)}
                disabled={!perfil}
              />
            </label>
            {errorClave && (
              <p className={estilos.error} role="alert">
                {errorClave}
              </p>
            )}
            <button type="submit" className="hz-btn hz-btn-primary" disabled={!perfil || guardandoClave}>
              {guardandoClave ? "Guardando…" : perfil?.contrasenaTemporal ? "Crear mi contraseña" : "Cambiar contraseña"}
            </button>
            <p className={estilos.nota}>¿La olvidaste? Pide a otro administrador una contraseña temporal desde Panel Admin › Administradores.</p>
          </form>
        </Pieza>
      </div>

      <AvisoFlotante texto={aviso.texto} />
    </Entrada>
  );
}
