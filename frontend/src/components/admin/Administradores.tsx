"use client";

import { AnimatePresence, motion, useReducedMotion } from "motion/react";
import { useCallback, useEffect, useState } from "react";
import { IconoCandado, IconoCheck, IconoMas, IconoPersonas } from "@/components/app/Iconos";
import { Selector } from "@/components/app/Selectores";
import {
  Administrador,
  MovimientoAdmin,
  agregarAdministrador,
  cambiarEstadoAdministrador,
  listarActividadAdmin,
  listarAdministradores,
  nuevaContrasenaTemporal,
} from "@/lib/administradores";
import { iniciales } from "@/lib/iniciales";
import { ETIQUETA_MOVIMIENTO, errorAltaAdministrador, haceCuanto, textoAlta } from "@/lib/reglasAdministradores";
import estilos from "./Administradores.module.css";

type Props = {
  /** Avisos breves del panel (el mismo toast de las demás pestañas). */
  onAviso: (texto: string) => void;
};

/** La contraseña temporal recién generada: se muestra una sola vez. */
type Credencial = { nombre: string; correo: string; contrasena: string; nueva: boolean };

const mensaje = (e: unknown, porDefecto: string) => (e instanceof Error && e.message ? e.message : porDefecto);

/**
 * Una cuenta de administración por persona: quién está en el equipo, agregar a alguien (con contraseña temporal),
 * desactivar o reactivar, y «Quién hizo qué» con lo que hizo cada uno.
 */
export default function Administradores({ onAviso }: Props) {
  const reducir = useReducedMotion();
  const [admins, setAdmins] = useState<Administrador[] | null>(null);
  const [actividad, setActividad] = useState<MovimientoAdmin[] | null>(null);
  const [filtro, setFiltro] = useState("");
  const [error, setError] = useState("");
  const [formAbierto, setFormAbierto] = useState(false);
  const [nombre, setNombre] = useState("");
  const [correo, setCorreo] = useState("");
  const [errorForm, setErrorForm] = useState("");
  const [guardando, setGuardando] = useState(false);
  const [credencial, setCredencial] = useState<Credencial | null>(null);
  const [copiada, setCopiada] = useState(false);
  const [confirmando, setConfirmando] = useState<number | null>(null);
  const [procesando, setProcesando] = useState<number | null>(null);
  const [ahora, setAhora] = useState(() => new Date());

  const cargarActividad = useCallback((adminId: string) => {
    listarActividadAdmin(adminId ? Number(adminId) : null)
      .then((lista) => {
        setActividad(lista);
        setAhora(new Date());
      })
      .catch((e) => setError(mensaje(e, "No pudimos cargar la actividad.")));
  }, []);

  useEffect(() => {
    let activo = true;
    listarAdministradores()
      .then((lista) => activo && setAdmins(lista))
      .catch((e) => activo && setError(mensaje(e, "No pudimos cargar las cuentas de administración.")));
    listarActividadAdmin(null)
      .then((lista) => activo && setActividad(lista))
      .catch((e) => activo && setError(mensaje(e, "No pudimos cargar la actividad.")));
    return () => {
      activo = false;
    };
  }, []);

  async function agregar(e: React.FormEvent) {
    e.preventDefault();
    if (guardando) return;
    const problema = errorAltaAdministrador(nombre, correo);
    if (problema) return setErrorForm(problema);
    setErrorForm("");
    setGuardando(true);
    try {
      const alta = await agregarAdministrador(nombre.trim(), correo.trim());
      setAdmins((lista) => [...(lista ?? []), alta.administrador]);
      setCredencial({ nombre: alta.administrador.nombre, correo: alta.administrador.correo, contrasena: alta.contrasenaTemporal, nueva: true });
      setCopiada(false);
      setNombre("");
      setCorreo("");
      setFormAbierto(false);
      cargarActividad(filtro);
    } catch (err) {
      setErrorForm(mensaje(err, "No pudimos agregar la cuenta."));
    } finally {
      setGuardando(false);
    }
  }

  async function cambiarEstado(a: Administrador) {
    setProcesando(a.id);
    setError("");
    try {
      const actualizada = await cambiarEstadoAdministrador(a.id, !a.activo);
      setAdmins((lista) => lista?.map((x) => (x.id === a.id ? actualizada : x)) ?? null);
      setConfirmando(null);
      onAviso(actualizada.activo ? `${a.nombre} puede volver a entrar.` : `${a.nombre} ya no puede entrar al panel.`);
      cargarActividad(filtro);
    } catch (err) {
      setError(mensaje(err, "No pudimos cambiar la cuenta."));
    } finally {
      setProcesando(null);
    }
  }

  async function generarTemporal(a: Administrador) {
    setProcesando(a.id);
    setError("");
    try {
      const r = await nuevaContrasenaTemporal(a.id);
      setCredencial({ nombre: a.nombre, correo: a.correo, contrasena: r.contrasenaTemporal, nueva: false });
      setCopiada(false);
      cargarActividad(filtro);
    } catch (err) {
      setError(mensaje(err, "No pudimos generar la contraseña."));
    } finally {
      setProcesando(null);
    }
  }

  async function copiar(texto: string) {
    try {
      await navigator.clipboard.writeText(texto);
      setCopiada(true);
    } catch {
      setCopiada(false);
    }
  }

  const activos = admins?.filter((a) => a.activo).length ?? 0;

  return (
    <div className={estilos.contenedor}>
      <section className={estilos.bloque} aria-labelledby="titulo-equipo">
        <div className={estilos.cabecera}>
          <div>
            <h2 id="titulo-equipo">Equipo de administración</h2>
            <p>
              Cada persona entra con su propia cuenta: así cada aprobación, rechazo o sanción queda a su nombre. Nunca compartan
              una cuenta.
            </p>
          </div>
          {!formAbierto && (
            <button type="button" className="hz-btn hz-btn-primary" onClick={() => setFormAbierto(true)}>
              <IconoMas tamano={18} /> Agregar administrador
            </button>
          )}
        </div>

        {error && (
          <p className={estilos.error} role="alert">
            {error}
          </p>
        )}

        <AnimatePresence initial={false}>
          {formAbierto && (
            <motion.form
              key="alta"
              className={estilos.formulario}
              onSubmit={agregar}
              noValidate
              initial={reducir ? false : { opacity: 0, y: -8 }}
              animate={{ opacity: 1, y: 0 }}
              exit={reducir ? undefined : { opacity: 0, y: -8 }}
              transition={{ duration: 0.2 }}
            >
              <label className={estilos.campo}>
                Nombre completo
                <input value={nombre} onChange={(e) => setNombre(e.target.value)} maxLength={100} autoComplete="off" />
              </label>
              <label className={estilos.campo}>
                Correo institucional
                <input
                  type="email"
                  inputMode="email"
                  value={correo}
                  onChange={(e) => setCorreo(e.target.value)}
                  placeholder="nombre.apellido@ucb.edu.bo"
                  maxLength={120}
                  autoComplete="off"
                  autoCapitalize="none"
                />
              </label>
              <p className={estilos.nota}>
                Usa un correo que todavía no tenga cuenta en BREAKU. Le vamos a dar una contraseña temporal: la cambia la primera vez
                que entra.
              </p>
              {errorForm && (
                <p className={estilos.error} role="alert">
                  {errorForm}
                </p>
              )}
              <div className={estilos.acciones}>
                <button type="submit" className="hz-btn hz-btn-primary" disabled={guardando}>
                  {guardando ? "Agregando…" : "Agregar"}
                </button>
                <button
                  type="button"
                  className="hz-btn"
                  onClick={() => {
                    setFormAbierto(false);
                    setErrorForm("");
                  }}
                >
                  Cancelar
                </button>
              </div>
            </motion.form>
          )}
        </AnimatePresence>

        {credencial && (
          <div className={estilos.credencial} role="status">
            <span className={estilos.credencialIcono} aria-hidden="true">
              <IconoCandado tamano={22} />
            </span>
            <div className={estilos.credencialTexto}>
              <strong>
                {credencial.nueva ? `Cuenta creada para ${credencial.nombre}` : `Contraseña temporal nueva para ${credencial.nombre}`}
              </strong>
              <span>
                Entra con <b>{credencial.correo}</b> y esta contraseña. Pásasela en persona o por un mensaje privado: es la única vez
                que se muestra y al entrar tendrá que cambiarla.
              </span>
              <code className={estilos.clave}>{credencial.contrasena}</code>
              <div className={estilos.acciones}>
                <button type="button" className="hz-btn hz-btn-primary" onClick={() => copiar(credencial.contrasena)}>
                  {copiada ? (
                    <>
                      <IconoCheck tamano={16} /> Copiada
                    </>
                  ) : (
                    "Copiar contraseña"
                  )}
                </button>
                <button type="button" className="hz-btn" onClick={() => setCredencial(null)}>
                  Ya la pasé
                </button>
              </div>
            </div>
          </div>
        )}

        {admins === null ? (
          <div className={estilos.cargando} role="status" aria-label="Cargando cuentas">
            <span className="hz-skeleton" />
            <span className="hz-skeleton" />
          </div>
        ) : (
          <ul className={estilos.lista}>
            {admins.map((a) => (
              <li key={a.id} className={a.activo ? estilos.fila : `${estilos.fila} ${estilos.filaInactiva}`}>
                <span className={estilos.avatar} aria-hidden="true">
                  {iniciales(a.nombre)}
                </span>
                <div className={estilos.datos}>
                  <span className={estilos.nombre}>
                    {a.nombre}
                    {a.esTu && <span className={estilos.tu}>Tú</span>}
                  </span>
                  <span className={estilos.dato}>{a.correo}</span>
                  <span className={estilos.alta}>{textoAlta(a.agregadoPor, a.creadoEn)}</span>
                </div>
                <span className={a.activo ? estilos.activo : estilos.inactivo}>{a.activo ? "Activa" : "Desactivada"}</span>
                {!a.esTu && (
                  <div className={estilos.accionesFila}>
                    {confirmando === a.id ? (
                      <>
                        <span className={estilos.pregunta}>
                          {a.activo
                            ? activos <= 1
                              ? "Es el último admin activo."
                              : `¿Desactivar a ${a.nombre}? No va a poder entrar.`
                            : `¿Reactivar a ${a.nombre}?`}
                        </span>
                        <button
                          type="button"
                          className={a.activo ? "hz-btn hz-btn-peligro" : "hz-btn hz-btn-primary"}
                          disabled={procesando === a.id}
                          onClick={() => cambiarEstado(a)}
                        >
                          {a.activo ? "Sí, desactivar" : "Sí, reactivar"}
                        </button>
                        <button type="button" className="hz-btn" onClick={() => setConfirmando(null)}>
                          No
                        </button>
                      </>
                    ) : (
                      <>
                        {a.activo && (
                          <button type="button" className="hz-btn" disabled={procesando === a.id} onClick={() => generarTemporal(a)}>
                            Nueva contraseña temporal
                          </button>
                        )}
                        <button type="button" className={a.activo ? "hz-btn hz-btn-peligro" : "hz-btn"} onClick={() => setConfirmando(a.id)}>
                          {a.activo ? "Desactivar" : "Reactivar"}
                        </button>
                      </>
                    )}
                  </div>
                )}
              </li>
            ))}
          </ul>
        )}
      </section>

      <section className={estilos.bloque} aria-labelledby="titulo-actividad">
        <div className={estilos.cabecera}>
          <div>
            <h2 id="titulo-actividad">Quién hizo qué</h2>
            <p>Lugares, eventos, reportes, sanciones y cuentas: cada acción con el nombre de quien la hizo.</p>
          </div>
          {admins && admins.length > 1 && (
            <div className={estilos.filtro}>
              <Selector
                valor={filtro}
                opciones={[{ valor: "", etiqueta: "Todo el equipo" }, ...admins.map((a) => ({ valor: String(a.id), etiqueta: a.nombre }))]}
                onCambio={(v) => {
                  setFiltro(v);
                  setActividad(null);
                  cargarActividad(v);
                }}
                etiqueta="Ver la actividad de"
                compacto
              />
            </div>
          )}
        </div>

        {actividad === null ? (
          <div className={estilos.cargando} role="status" aria-label="Cargando actividad">
            <span className="hz-skeleton" />
            <span className="hz-skeleton" />
            <span className="hz-skeleton" />
          </div>
        ) : actividad.length === 0 ? (
          <div className={estilos.vacio}>
            <IconoPersonas tamano={24} />
            <strong>Todavía no hay actividad</strong>
            <span>Cuando alguien apruebe un evento, resuelva un reporte o cambie el catálogo, aparece aquí.</span>
          </div>
        ) : (
          <ol className={estilos.actividad}>
            {actividad.map((m, i) => (
              <li key={`${m.fecha}-${m.tipo}-${m.objetoId}-${i}`} className={estilos.movimiento}>
                <span className={`${estilos.tipo} ${estilos[`tipo_${m.tipo}`] ?? ""}`}>{ETIQUETA_MOVIMIENTO[m.tipo] ?? m.tipo}</span>
                <span className={estilos.descripcion}>{m.descripcion}</span>
                <span className={estilos.quien}>
                  {m.adminNombre} ·{" "}
                  <time dateTime={m.fecha} title={new Date(m.fecha).toLocaleString("es-BO")}>
                    {haceCuanto(m.fecha, ahora)}
                  </time>
                </span>
              </li>
            ))}
          </ol>
        )}
      </section>
    </div>
  );
}
