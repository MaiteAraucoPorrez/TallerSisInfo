"use client";

import Link from "next/link";
import { motion, useReducedMotion } from "motion/react";
import type { ComunidadActiva } from "@/lib/comunidades";
import type { EventoEnPuente } from "@/lib/eventos";
import { EnTuPuente, cuantosEnTuPuente } from "@/lib/recomendaciones";
import { IconoCalendario, IconoFlechaDerecha, IconoPersonas, IconoPin, IconoReloj } from "./Iconos";
import { SALIDA } from "./Movimiento";
import estilos from "./TambienEnTuPuente.module.css";

type Props = {
  datos: EnTuPuente | null;
  /** Dentro del chat: sin título grande, justo debajo de la respuesta de la IA. */
  enChat?: boolean;
};

/** Estado de la comunidad para quien mira, en pocas palabras. */
function etiquetaComunidad(c: ComunidadActiva): { texto: string; tono: "mia" | "voy" | "invitacion" | "llena" } | null {
  if (c.esMia) return { texto: "La creaste tú", tono: "mia" };
  if (c.miEstado === "CONFIRMADO") return { texto: "Vas", tono: "voy" };
  if (c.confirmados >= c.maxParticipantes) return { texto: "Completa", tono: "llena" };
  if (c.miEstado === "PENDIENTE") return { texto: "Te invitaron", tono: "invitacion" };
  return null;
}

/**
 * «También en tu puente»: el RAG solo recomienda lugares del catálogo, así que los eventos y las comunidades de hoy que
 * caben en el puente se muestran aparte, con sus datos reales (no los elige ni los explica la IA).
 */
export default function TambienEnTuPuente({ datos, enChat = false }: Props) {
  const reducir = useReducedMotion();
  if (!datos || cuantosEnTuPuente(datos) === 0) return null;

  const items = [
    ...datos.eventos.map((e) => ({ tipo: "evento" as const, clave: `e${e.id}`, evento: e })),
    ...datos.comunidades.map((c) => ({ tipo: "comunidad" as const, clave: `c${c.id}`, comunidad: c })),
  ];

  return (
    <section className={enChat ? estilos.enChat : estilos.seccion} aria-label="También en tu puente">
      {!enChat && (
        <header className={estilos.cabecera}>
          <h2 className={estilos.titulo}>También en tu puente</h2>
          <p className={estilos.bajada}>Eventos y grupos de hoy que coinciden con tu tiempo libre.</p>
        </header>
      )}
      <motion.ul
        className={estilos.lista}
        initial={reducir ? false : "oculto"}
        animate="visible"
        variants={{ oculto: {}, visible: { transition: { staggerChildren: 0.07 } } }}
      >
        {items.map((item) => (
          <motion.li
            key={item.clave}
            variants={{
              oculto: { opacity: 0, y: 14 },
              visible: { opacity: 1, y: 0, transition: { duration: 0.45, ease: SALIDA } },
            }}
          >
            {item.tipo === "evento" ? <Evento evento={item.evento} /> : <Comunidad comunidad={item.comunidad} />}
          </motion.li>
        ))}
      </motion.ul>
    </section>
  );
}

function Evento({ evento }: { evento: EventoEnPuente }) {
  return (
    <Link href={`/eventos/${evento.id}`} className={estilos.tarjeta}>
      <span className={`${estilos.tipo} ${estilos.tipoEvento}`}>
        <IconoCalendario tamano={14} /> Evento
      </span>
      <strong className={estilos.nombre}>{evento.titulo}</strong>
      <span className={estilos.datos}>
        <span>
          <IconoReloj tamano={14} /> {evento.inicio}–{evento.fin}
        </span>
        <span>
          <IconoPin tamano={14} /> {evento.lugar}
        </span>
      </span>
      <span className={estilos.detalle}>{evento.explicacion}</span>
      <span className={estilos.accion}>
        Ver evento <IconoFlechaDerecha tamano={16} />
      </span>
    </Link>
  );
}

function Comunidad({ comunidad }: { comunidad: ComunidadActiva }) {
  const etiqueta = etiquetaComunidad(comunidad);
  return (
    <Link href={`/comunidades?pestana=descubrir&comunidad=${comunidad.id}`} className={estilos.tarjeta}>
      <span className={estilos.filaTipo}>
        <span className={`${estilos.tipo} ${estilos.tipoGrupo}`}>
          <IconoPersonas tamano={14} /> Grupo
        </span>
        {etiqueta && <span className={`${estilos.estado} ${estilos[etiqueta.tono]}`}>{etiqueta.texto}</span>}
      </span>
      <strong className={estilos.nombre}>{comunidad.actividad}</strong>
      <span className={estilos.datos}>
        <span>
          <IconoReloj tamano={14} /> Hoy, {comunidad.horaInicio}–{comunidad.horaFin}
        </span>
        <span>
          <IconoPersonas tamano={14} /> {comunidad.confirmados}/{comunidad.maxParticipantes} van
        </span>
      </span>
      {!comunidad.esMia && <span className={estilos.detalle}>Creada por {comunidad.creador}</span>}
      <span className={estilos.accion}>
        {comunidad.esMia || comunidad.miEstado === "CONFIRMADO" ? "Ver grupo" : "Ver y unirme"} <IconoFlechaDerecha tamano={16} />
      </span>
    </Link>
  );
}
