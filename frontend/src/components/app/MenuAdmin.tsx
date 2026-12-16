"use client";

import Link from "next/link";
import { usePathname, useSearchParams } from "next/navigation";
import { useState } from "react";
import {
  GRUPOS,
  contadorDeGrupo,
  contadorDeSeccion,
  grupoDe,
  rutaSeccion,
  vistaDe,
  type Grupo,
  type Pendientes,
  type Seccion,
} from "@/lib/navegacionAdmin";
import { duo } from "./IconosDuo";
import estilos from "./ShellAdmin.module.css";

const ICONOS: Record<Seccion, ReturnType<typeof duo>> = {
  reportes: duo("bandera"),
  alertas: duo("alerta"),
  comunidades: duo("grupo"),
  catalogo: duo("lugar"),
  zonas: duo("mapa"),
  categorias: duo("catalogo"),
  usuarios: duo("usuarios"),
  administradores: duo("escudo"),
  metricas: duo("barras"),
  auditoria: duo("lupa"),
};

type Props = {
  pendientes: Pendientes;
  /** En el cajón del móvil los grupos van todos abiertos: así cualquier sección queda a dos toques. */
  todosAbiertos?: boolean;
  onNavegar?: () => void;
};

/** Las secciones del Panel Admin, agrupadas en acordeón: abierto queda el grupo de la sección que se está viendo. */
export default function MenuAdmin({ pendientes, todosAbiertos, onNavegar }: Props) {
  const pathname = usePathname();
  const parametros = useSearchParams();
  const vista = pathname === "/admin" ? vistaDe(parametros.get("pestana")) : null;
  const grupoActivo = vista && grupoDe(vista);

  // `undefined` = sigue a la sección activa; al navegar se vuelve a ese estado.
  const [elegido, setElegido] = useState<Grupo | null | undefined>(undefined);
  const [vistaAnterior, setVistaAnterior] = useState(vista);
  if (vistaAnterior !== vista) {
    setVistaAnterior(vista);
    setElegido(undefined);
  }
  const abierto = elegido === undefined ? grupoActivo : elegido;

  return (
    <div className={estilos.grupos}>
      {GRUPOS.map((g) => {
        const desplegado = todosAbiertos || abierto === g.id;
        const enGrupo = contadorDeGrupo(g.id, pendientes);
        return (
          <div key={g.id}>
            {todosAbiertos ? (
              <p className={grupoActivo === g.id ? estilos.grupoActivo : estilos.grupo}>
                <span>{g.nombre}</span>
                <Contador valor={enGrupo} />
              </p>
            ) : (
              <button
                type="button"
                className={grupoActivo === g.id ? estilos.grupoActivo : estilos.grupo}
                aria-expanded={desplegado}
                onClick={() => setElegido(desplegado ? null : g.id)}
              >
                <span>{g.nombre}</span>
                <Contador valor={enGrupo} />
                <span className={estilos.flecha} aria-hidden="true" />
              </button>
            )}
            {desplegado && (
              <ul className={estilos.secciones}>
                {g.secciones.map((s) => {
                  const Icono = ICONOS[s.id];
                  return (
                    <li key={s.id}>
                      <Link
                        href={rutaSeccion(s.id)}
                        className={vista === s.id ? estilos.seccionActiva : estilos.seccion}
                        aria-current={vista === s.id ? "page" : undefined}
                        onClick={onNavegar}
                      >
                        <Icono tamano={18} />
                        <span>{s.nombre}</span>
                        <Contador valor={contadorDeSeccion(s.id, pendientes)} />
                      </Link>
                    </li>
                  );
                })}
              </ul>
            )}
          </div>
        );
      })}
    </div>
  );
}

function Contador({ valor }: { valor: number }) {
  if (valor <= 0) return null;
  return (
    <span className={estilos.contador} aria-label={`${valor} por revisar`}>
      {valor}
    </span>
  );
}
