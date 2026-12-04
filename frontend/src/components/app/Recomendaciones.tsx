"use client";

import Link from "next/link";
import { AnimatePresence, motion, useReducedMotion } from "motion/react";
import { useEffect, useMemo, useRef, useState } from "react";
import { ESTADOS_ANIMO, EstadoAnimo } from "@/lib/maqueta";
import { Puente, duracionMin, esDespuesDeClases, hhmm, listarPuentes } from "@/lib/puentes";
import { EnTuPuente, RespuestaRecomendacion, cuantosEnTuPuente, pedirEnTuPuente, pedirRecomendaciones } from "@/lib/recomendaciones";
import { useSesion } from "@/lib/useSesion";
import fotoGradas from "@/components/onboarding/fotos/estudiantes.webp";
import FondoVivo from "./FondoVivo";
import IconoDuo from "./IconosDuo";
import { IconoDestello, IconoFlechaIzquierda, IconoLuna, IconoObjetivo, IconoPersonas, IconoPin, IconoRayo } from "./Iconos";
import { Entrada, Odometro, Pieza, RESORTE_TOQUE, SALIDA, seguirPuntero } from "./Movimiento";
import { Selector } from "./Selectores";
import estilos from "./Recomendaciones.module.css";
import ChatRecomendaciones from "./ChatRecomendaciones";
import SelectorAnimo from "./SelectorAnimo";
import TambienEnTuPuente from "./TambienEnTuPuente";
import TarjetaRecomendacion from "./TarjetaRecomendacion";

const ICONO_ESTADO = {
  cansado: IconoLuna,
  enfocado: IconoObjetivo,
  energia: IconoRayo,
  social: IconoPersonas,
};

const DIAS = ["", "Lunes", "Martes", "Miércoles", "Jueves", "Viernes", "Sábado"];

const aMin = (h: string) => {
  const [a, b] = h.split(":").map(Number);
  return a * 60 + b;
};

function puentePorDefecto(puentes: Puente[]): Puente | undefined {
  const ahora = new Date();
  const minutos = ahora.getHours() * 60 + ahora.getMinutes();
  const ordenados = [...puentes].sort((a, b) => a.diaSemana - b.diaSemana || aMin(a.horaInicio) - aMin(b.horaInicio));
  return ordenados.find((p) => p.diaSemana === ahora.getDay() && minutos < aMin(p.horaFin)) ?? ordenados[0];
}

type Props = {
  estadoInicial?: EstadoAnimo;
  minutosLibres?: number;
  puenteInicial?: number;
};

export default function Recomendaciones({ estadoInicial, minutosLibres, puenteInicial }: Props) {
  const { sesion } = useSesion();
  const reducir = useReducedMotion();
  const [estado, setEstado] = useState<EstadoAnimo | null>(estadoInicial ?? null);
  const [modo, setModo] = useState<"animo" | "chat">("animo");
  const [puentes, setPuentes] = useState<Puente[] | null>(null);
  const [puenteId, setPuenteId] = useState<number | undefined>(puenteInicial);
  const [respuesta, setRespuesta] = useState<RespuestaRecomendacion | null>(null);
  const [error, setError] = useState("");
  const [intento, setIntento] = useState(0);
  const pedido = useRef<string | null>(null);
  // Eventos y grupos de hoy en el puente elegido (sin IA). Se guarda con su puente para no mostrar los de otro.
  const [enTuPuente, setEnTuPuente] = useState<{ puenteId: number; datos: EnTuPuente | null } | null>(null);

  useEffect(() => {
    if (!sesion) return;
    listarPuentes()
      .then((lista) => {
        setPuentes(lista);
        setPuenteId((actual) => (lista.some((p) => p.id === actual) ? actual : puentePorDefecto(lista)?.id));
      })
      .catch((e: Error) => setError(e.message));
  }, [sesion]);

  const puente = useMemo(() => puentes?.find((p) => p.id === puenteId), [puentes, puenteId]);
  const minutos = minutosLibres ?? (puente ? duracionMin(puente) : undefined);
  const puenteActual = puente?.id;
  const extras = enTuPuente && enTuPuente.puenteId === puenteActual ? enTuPuente.datos : null;

  useEffect(() => {
    if (!puenteActual) return;
    let activo = true;
    pedirEnTuPuente(puenteActual)
      .then((datos) => activo && setEnTuPuente({ puenteId: puenteActual, datos }))
      // Es un complemento: si falla, «Para ti» sigue con los lugares de siempre.
      .catch(() => activo && setEnTuPuente({ puenteId: puenteActual, datos: null }));
    return () => {
      activo = false;
    };
  }, [puenteActual]);

  useEffect(() => {
    if (!estado || !puente) return;
    const clave = `${puente.id}-${estado}-${intento}`;
    if (pedido.current === clave) return;
    pedido.current = clave;

    const animo = ESTADOS_ANIMO.find((e) => e.id === estado)!;
    setRespuesta(null);
    setError("");
    pedirRecomendaciones(puente.id, `${animo.nombre}: ${animo.descripcion}`)
      .then((r) => pedido.current === clave && setRespuesta(r))
      .catch((e: Error) => pedido.current === clave && setError(e.message));
  }, [estado, puente, intento]);

  if (!estado) {
    return (
      <Entrada as="main" className={estilos.pagina}>
        <Pieza as="header" className={estilos.cabecera} onPointerMove={seguirPuntero}>
          <FondoVivo foto={fotoGradas} enfoque="80% 40%" />
          {minutos && (
            <span className={estilos.libres}>
              <IconoRayo tamano={14} /> <Odometro valor={minutos} /> min libres
            </span>
          )}
          <h1 className={estilos.titulo}>{modo === "animo" ? "¿Cómo te sientes ahorita?" : "¿Qué te gustaría hacer?"}</h1>
          <p className={estilos.bajada}>
            {modo === "animo"
              ? "Elige tu ánimo y te sugerimos lugares del campus que caben en tu puente."
              : "Escríbelo como se lo dirías a un amigo y te recomiendo lugares del campus para tu puente."}
          </p>
        </Pieza>

        <Pieza>
          <div className={estilos.modos} role="tablist" aria-label="Cómo quieres pedir recomendaciones">
            {(
              [
                ["animo", "Por cómo me siento"],
                ["chat", "Escríbele a la IA"],
              ] as const
            ).map(([id, etiqueta]) => (
              <motion.button
                key={id}
                type="button"
                role="tab"
                aria-selected={modo === id}
                className={modo === id ? estilos.modoActivo : estilos.modo}
                onClick={() => setModo(id)}
                whileTap={{ scale: 0.96 }}
                transition={RESORTE_TOQUE}
              >
                {modo === id && (
                  <motion.span
                    layoutId="modo-recomendaciones"
                    className={estilos.modoPastilla}
                    transition={reducir ? { duration: 0 } : { type: "spring", stiffness: 420, damping: 34 }}
                  />
                )}
                <span className={estilos.modoTexto}>
                  {id === "animo" ? <IconoLuna tamano={16} /> : <IconoDuo nombre="asistente" tamano={18} />} {etiqueta}
                </span>
              </motion.button>
            ))}
          </div>
        </Pieza>

        {puentes && puentes.length > 1 && (
          <Pieza>
            <div className={estilos.selector}>
              <span>Para qué puente</span>
              <Selector
                valor={puenteId ? String(puenteId) : ""}
                opciones={puentes.map((p) => ({
                  valor: String(p.id),
                  etiqueta: esDespuesDeClases(p)
                    ? `${DIAS[p.diaSemana]}, después de clases: ${hhmm(p.horaInicio)} a ${hhmm(p.horaFin)}`
                    : `${DIAS[p.diaSemana]}, de ${hhmm(p.horaInicio)} a ${hhmm(p.horaFin)} (${duracionMin(p)} min)`,
                }))}
                onCambio={(v) => setPuenteId(Number(v))}
                etiqueta="Para qué puente"
              />
            </div>
          </Pieza>
        )}

        {puentes && puentes.length === 0 ? (
          <Pieza>
            <p className={estilos.vacio}>
              Todavía no tienes puentes. <Link href="/horario">Registra tu horario</Link> para recibir recomendaciones.
            </p>
          </Pieza>
        ) : (
          <Pieza>
            <AnimatePresence mode="wait" initial={false}>
              <motion.div
                key={modo}
                initial={reducir ? false : { opacity: 0, y: 12, filter: "blur(4px)" }}
                animate={{ opacity: 1, y: 0, filter: "blur(0px)" }}
                exit={reducir ? undefined : { opacity: 0, y: -8, filter: "blur(4px)" }}
                transition={{ duration: 0.25, ease: SALIDA }}
              >
                {modo === "animo" ? <SelectorAnimo onElegir={setEstado} /> : <ChatRecomendaciones puente={puente} enTuPuente={extras} />}
              </motion.div>
            </AnimatePresence>
          </Pieza>
        )}
      </Entrada>
    );
  }

  const actual = ESTADOS_ANIMO.find((e) => e.id === estado)!;
  const Icono = ICONO_ESTADO[estado];
  const sinPuente = puentes !== null && !puente;
  const cargando = !respuesta && !error && !sinPuente;

  return (
    <Entrada as="main" className={estilos.pagina}>
      <Pieza>
        <button type="button" className={estilos.volver} onClick={() => setEstado(null)}>
          <IconoFlechaIzquierda tamano={18} /> Cambiar ánimo
        </button>
      </Pieza>

      <Pieza as="header" className={estilos.resumen} onPointerMove={seguirPuntero}>
        <FondoVivo foto={fotoGradas} enfoque="80% 40%" />
        <span className={estilos.resumenAnimo}>
          <Icono tamano={16} /> {actual.nombre}
        </span>
        <h1 className={estilos.resumenTitulo}>{puente && esDespuesDeClases(puente) ? "Para después de clases" : "Para tu puente"}</h1>
        <p className={estilos.resumenDetalle}>
          {puente
            ? `${DIAS[puente.diaSemana]}, de ${hhmm(puente.horaInicio)} a ${hhmm(puente.horaFin)}`
            : "Basadas en cómo te sientes"}
        </p>
      </Pieza>

      {error && (
        <motion.div
          key={`${error}-${intento}`}
          className={estilos.error}
          role="alert"
          initial={reducir ? false : { x: 0 }}
          animate={{ x: [0, -8, 8, -5, 5, 0] }}
          transition={{ duration: 0.42 }}
        >
          <p>{error}</p>
          <motion.button
            type="button"
            className={estilos.reintentar}
            onClick={() => setIntento((n) => n + 1)}
            whileTap={{ scale: 0.95 }}
            transition={RESORTE_TOQUE}
          >
            Reintentar
          </motion.button>
        </motion.div>
      )}

      {cargando && <Pensando />}

      {sinPuente && (
        <p className={estilos.vacio}>
          Todavía no tienes puentes. <Link href="/horario">Registra tu horario</Link> para recibir recomendaciones.
        </p>
      )}

      {/* Sin sede no hay desde dónde medir: en vez de «no hay opciones», se le pide elegir su campus. */}
      {respuesta?.estado === "SIN_ZONA" && (
        <motion.div className={estilos.sinResultados} initial={reducir ? false : { opacity: 0, y: 12 }} animate={{ opacity: 1, y: 0 }}>
          <span className={estilos.sinResultadosIcono} aria-hidden="true">
            <IconoPin tamano={26} />
          </span>
          <p>{respuesta.mensaje}</p>
          <Link href="/configuracion/ubicacion" className={`hz-btn hz-btn-primary ${estilos.elegirCampus}`}>
            Elegir mi campus
          </Link>
        </motion.div>
      )}

      {respuesta?.estado === "SIN_RESULTADOS" && (
        <motion.div className={estilos.sinResultados} initial={reducir ? false : { opacity: 0, y: 12 }} animate={{ opacity: 1, y: 0 }}>
          <span className={estilos.sinResultadosIcono} aria-hidden="true">
            <IconoDestello tamano={26} />
          </span>
          <p>
            {cuantosEnTuPuente(extras) > 0
              ? "Ningún lugar del campus encaja con tu ánimo, pero hoy en tu puente hay eventos o grupos: míralos abajo."
              : respuesta.mensaje}
          </p>
          <button type="button" className={estilos.volverAnimo} onClick={() => setEstado(null)}>
            Probar con otro ánimo
          </button>
        </motion.div>
      )}

      {respuesta?.estado === "OK" && (
        <>
          {respuesta.mensaje && (
            <p className={estilos.notaRespaldo} role="status">
              {respuesta.mensaje}
            </p>
          )}
          <motion.ol
            className={estilos.lista}
            initial={reducir ? false : "oculto"}
            animate="visible"
            variants={{ oculto: {}, visible: { transition: { staggerChildren: 0.09 } } }}
          >
            {respuesta.recomendaciones.map((r, i) => (
              <motion.li
                key={r.id}
                variants={{
                  oculto: { opacity: 0, y: 24, scale: 0.98, filter: "blur(6px)" },
                  visible: { opacity: 1, y: 0, scale: 1, filter: "blur(0px)", transition: { duration: 0.6, ease: SALIDA } },
                }}
              >
                <TarjetaRecomendacion recomendacion={r} destacada={i === 0} />
              </motion.li>
            ))}
          </motion.ol>
          <p className={estilos.nota}>
            <IconoDestello tamano={14} /> Solo lugares verificados del catálogo del campus. Las distancias y los tiempos salen del catálogo, no del asistente.
          </p>
        </>
      )}

      {respuesta && respuesta.estado !== "SIN_ZONA" && <TambienEnTuPuente datos={extras} />}
    </Entrada>
  );
}

const MENSAJES_PENSANDO = [
  "Revisando el catálogo del campus…",
  "Midiendo distancias desde tu zona…",
  "Descartando lo que no cabe en tu puente…",
  "Eligiendo lo que va con tu ánimo…",
];

function Pensando() {
  const reducir = useReducedMotion();
  const [i, setI] = useState(0);

  useEffect(() => {
    const t = setInterval(() => setI((n) => (n + 1) % MENSAJES_PENSANDO.length), 1800);
    return () => clearInterval(t);
  }, []);

  return (
    <div className={estilos.pensando} role="status">
      <FondoVivo />
      <span className={estilos.orbes} aria-hidden="true">
        <span />
        <span />
        <span />
      </span>
      <AnimatePresence mode="wait" initial={false}>
        <motion.p
          key={i}
          className={estilos.pensandoTexto}
          initial={reducir ? false : { opacity: 0, y: 10, filter: "blur(4px)" }}
          animate={{ opacity: 1, y: 0, filter: "blur(0px)" }}
          exit={{ opacity: 0, y: -10, filter: "blur(4px)" }}
          transition={{ duration: 0.35, ease: SALIDA }}
        >
          {MENSAJES_PENSANDO[i]}
        </motion.p>
      </AnimatePresence>
      <p className={estilos.pensandoNota}>Puede tardar hasta un minuto.</p>
    </div>
  );
}
