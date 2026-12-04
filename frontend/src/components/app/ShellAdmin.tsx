"use client";

import Link from "next/link";
import { usePathname, useRouter } from "next/navigation";
import { motion } from "motion/react";
import { useEffect, useState, useSyncExternalStore } from "react";
import { Logo } from "@/components/auth/Iconos";
import Notificaciones from "@/components/notificaciones/Notificaciones";
import { iniciales } from "@/lib/iniciales";
import { obtenerPerfil } from "@/lib/perfil";
import { AVISO_PERFIL_ADMIN, RUTA_MI_CUENTA, debeCambiarContrasena } from "@/lib/reglasAdministradores";
import { Sesion, cerrarSesion } from "@/services/authService";
import { IconoAjustes, IconoCalendario, IconoInicio, IconoSalir } from "./Iconos";
import estilos from "./ShellAdmin.module.css";

const RESORTE = { type: "spring", bounce: 0.18, duration: 0.45 } as const;

// Una sola campanita a la vez (la de la barra lateral o la de la barra de arriba): si no, cada aviso nuevo saldría dos veces.
const ESCRITORIO = "(min-width: 1025px)";
const seguirAncho = (avisar: () => void) => {
  const consulta = window.matchMedia(ESCRITORIO);
  consulta.addEventListener("change", avisar);
  return () => consulta.removeEventListener("change", avisar);
};

const SECCIONES = [
  { ruta: "/admin/inicio", nombre: "Inicio", Icono: IconoInicio },
  { ruta: "/admin", nombre: "Panel Admin", Icono: IconoAjustes },
  { ruta: "/admin/eventos", nombre: "Eventos", Icono: IconoCalendario },
];

export default function ShellAdmin({ sesion, children }: { sesion: Sesion; children: React.ReactNode }) {
  const pathname = usePathname();
  const router = useRouter();
  const activa = (ruta: string) => pathname === ruta || (ruta !== "/admin" && pathname.startsWith(`${ruta}/`));
  const fueraDeAdmin = !pathname.startsWith("/admin");
  const escritorio = useSyncExternalStore(seguirAncho, () => window.matchMedia(ESCRITORIO).matches, () => true);

  useEffect(() => {
    if (fueraDeAdmin) router.replace("/admin/inicio");
  }, [fueraDeAdmin, router]);

  // Con una contraseña temporal (la puso otro admin), el panel lleva a «Mi cuenta» hasta que la persona cree la suya.
  const [contrasenaTemporal, setContrasenaTemporal] = useState<boolean | undefined>(undefined);
  useEffect(() => {
    let activo = true;
    const consultar = () =>
      obtenerPerfil()
        .then((p) => activo && setContrasenaTemporal(p.contrasenaTemporal === true))
        .catch(() => undefined);
    void consultar();
    window.addEventListener(AVISO_PERFIL_ADMIN, consultar);
    return () => {
      activo = false;
      window.removeEventListener(AVISO_PERFIL_ADMIN, consultar);
    };
  }, []);
  const irAMiCuenta = !fueraDeAdmin && debeCambiarContrasena(contrasenaTemporal, pathname);
  useEffect(() => {
    if (irAMiCuenta) router.replace(RUTA_MI_CUENTA);
  }, [irAMiCuenta, router]);

  function salir() {
    cerrarSesion();
    router.replace("/login");
  }

  return (
    <div className={estilos.app}>
      <aside className={estilos.lateral} aria-label="Administración">
        <Link href="/admin/inicio" className={estilos.marca} aria-label="BreakU, ir al inicio">
          <span className={estilos.logo}>
            <Logo tamano={20} />
          </span>
          <span className={estilos.nombre}>
            Break<span className={estilos.u}>U</span>
          </span>
        </Link>

        <nav className={estilos.nav}>
          {SECCIONES.map(({ ruta, nombre, Icono }) => (
            <Link
              key={ruta}
              href={ruta}
              className={activa(ruta) ? estilos.enlaceActivo : estilos.enlace}
              aria-current={activa(ruta) ? "page" : undefined}
            >
              {activa(ruta) && <motion.span layoutId="indicador-admin" className={estilos.indicador} transition={RESORTE} />}
              <span className={estilos.textoEnlace}>
                <Icono tamano={20} /> {nombre}
              </span>
            </Link>
          ))}
        </nav>

        <div className={estilos.pie}>
          <div className={estilos.filaAvisos}>
            {escritorio && <Notificaciones recarga={0} admin />}
            <span>Notificaciones</span>
          </div>
          <div className={estilos.usuario}>
            <Link
              href={RUTA_MI_CUENTA}
              className={estilos.miCuenta}
              aria-current={pathname === RUTA_MI_CUENTA ? "page" : undefined}
              title="Mi cuenta"
            >
              <span className={estilos.avatar} aria-hidden="true">
                {iniciales(sesion.usuario.nombre)}
              </span>
              <span className={estilos.usuarioTexto}>
                <strong>{sesion.usuario.nombre}</strong>
                <small>Mi cuenta</small>
              </span>
            </Link>
            <button type="button" className={estilos.salir} onClick={salir} aria-label="Cerrar sesión" title="Cerrar sesión">
              <IconoSalir tamano={18} />
            </button>
          </div>
        </div>
      </aside>

      {}
      <header className={estilos.barra}>
        <Link href="/admin/inicio" className={estilos.marca} aria-label="BreakU, ir al inicio">
          <span className={estilos.logo}>
            <Logo tamano={20} />
          </span>
          <span className={estilos.nombre}>
            Break<span className={estilos.u}>U</span>
          </span>
          <span className={estilos.etiqueta}>Admin</span>
        </Link>
        <div className={estilos.acciones}>
          {!escritorio && <Notificaciones recarga={0} admin />}
          <Link href={RUTA_MI_CUENTA} className={estilos.avatarMovil} aria-label="Mi cuenta" title="Mi cuenta">
            {iniciales(sesion.usuario.nombre)}
          </Link>
          <button type="button" className={estilos.salirMovil} onClick={salir} aria-label="Cerrar sesión">
            <IconoSalir tamano={18} />
          </button>
        </div>
      </header>

      <div className={estilos.contenido} aria-busy={fueraDeAdmin || undefined}>
        {fueraDeAdmin || irAMiCuenta ? null : children}
      </div>

      <nav className={estilos.navInferior} aria-label="Administración">
        {SECCIONES.map(({ ruta, nombre, Icono }) => (
          <Link
            key={ruta}
            href={ruta}
            className={activa(ruta) ? estilos.itemActivo : estilos.item}
            aria-current={activa(ruta) ? "page" : undefined}
          >
            <span className={estilos.icono}>
              {activa(ruta) && <motion.span layoutId="indicador-admin-movil" className={estilos.pastilla} transition={RESORTE} />}
              <Icono tamano={22} />
            </span>
            {nombre}
          </Link>
        ))}
      </nav>
    </div>
  );
}
