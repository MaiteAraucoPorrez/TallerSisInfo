"use client";

import { useCallback, useEffect, useState, type FormEvent } from "react";
import { IconoMas } from "@/components/app/Iconos";
import {
  type CatalogoAdmin,
  cambiarActivaCategoriaAdmin,
  cambiarActivaZonaAdmin,
  crearCategoriaAdmin,
  crearZonaAdmin,
  editarCategoriaAdmin,
  editarZonaAdmin,
  listarCatalogoAdmin,
} from "@/lib/catalogoAdmin";
import { esNombreRepetido, limpiarNombre, numero, textoConfirmarDesactivar, validarZona, validarNombre } from "@/lib/reglasCatalogoAdmin";
import estilos from "./ZonasYCategorias.module.css";

type Tipo = "zona" | "categoria";
type Forma = { tipo: Tipo; id: number | null };
type Confirmacion = { tipo: Tipo; id: number; nombre: string; lugares: number };

type Props = { vista: "zonas" | "categorias"; onAviso: (texto: string) => void };

const mensaje = (e: unknown, porDefecto: string) => (e instanceof Error && e.message ? e.message : porDefecto);

const ordenar = <T extends { nombre: string; activa: boolean }>(lista: T[]) =>
  [...lista].sort((a, b) => Number(b.activa) - Number(a.activa) || a.nombre.localeCompare(b.nombre, "es"));

/** HU39: el admin gestiona zonas (campus) y categorías del catálogo sin tocar la base. */
export default function ZonasYCategorias({ vista, onAviso }: Props) {
  const [catalogo, setCatalogo] = useState<CatalogoAdmin | null>(null);
  const [error, setError] = useState("");
  const [forma, setForma] = useState<Forma | null>(null);
  const [nombre, setNombre] = useState("");
  const [latitud, setLatitud] = useState("");
  const [longitud, setLongitud] = useState("");
  const [radio, setRadio] = useState("500");
  const [errorForma, setErrorForma] = useState("");
  const [guardando, setGuardando] = useState(false);
  const [confirmando, setConfirmando] = useState<Confirmacion | null>(null);
  const [procesando, setProcesando] = useState("");

  const cargar = useCallback(() => {
    listarCatalogoAdmin()
      .then(setCatalogo)
      .catch((e) => setError(mensaje(e, "No pudimos cargar el catálogo.")));
  }, []);

  useEffect(() => {
    cargar();
  }, [cargar]);

  function abrirNueva(tipo: Tipo) {
    setForma({ tipo, id: null });
    setNombre("");
    setLatitud("");
    setLongitud("");
    setRadio("500");
    setErrorForma("");
    setError("");
  }

  function abrirEditar(tipo: Tipo, item: CatalogoAdmin["zonas"][number] | CatalogoAdmin["categorias"][number]) {
    setForma({ tipo, id: item.id });
    setNombre(item.nombre);
    if (tipo === "zona") {
      const zona = item as CatalogoAdmin["zonas"][number];
      setLatitud(String(zona.latitud));
      setLongitud(String(zona.longitud));
      setRadio(String(zona.radioMaxM));
    }
    setErrorForma("");
    setError("");
  }

  function cerrarForma() {
    setForma(null);
    setErrorForma("");
  }

  async function guardar(e: FormEvent<HTMLFormElement>) {
    e.preventDefault();
    if (!forma || guardando) return;

    const limpio = limpiarNombre(nombre);
    const lat = numero(latitud);
    const lng = numero(longitud);
    const radioM = numero(radio);
    const problema = forma.tipo === "zona"
      ? validarZona(nombre, lat, lng, radioM)
      : validarNombre("categoria", nombre);
    if (problema) return setErrorForma(problema);
    if (lat === null || lng === null || radioM === null) return setErrorForma("Indica la latitud, la longitud y el radio.");

    const datos = { nombre: limpio, latitud: lat, longitud: lng, radioMaxM: radioM };
    setGuardando(true);
    setErrorForma("");
    setError("");
    try {
      if (forma.tipo === "zona") {
        if (forma.id === null) {
          const creada = await crearZonaAdmin(datos);
          setCatalogo((actual) => actual && ({
            ...actual,
            zonas: ordenar([...actual.zonas, { id: creada.id, ...datos, activa: true, lugares: 0 }]),
          }));
          onAviso(`La zona «${limpio}» ya está en el catálogo.`);
        } else {
          const id = forma.id;
          await editarZonaAdmin(id, datos);
          setCatalogo((actual) => actual && ({
            ...actual,
            zonas: ordenar(actual.zonas.map((z) => (z.id === id ? { ...z, ...datos } : z))),
          }));
          onAviso(`La zona «${limpio}» quedó actualizada.`);
        }
      } else if (forma.id === null) {
        const creada = await crearCategoriaAdmin(limpio);
        setCatalogo((actual) => actual && ({
          ...actual,
          categorias: ordenar([...actual.categorias, { id: creada.id, nombre: limpio, activa: true, lugares: 0 }]),
        }));
        onAviso(`La categoría «${limpio}» ya está en el catálogo.`);
      } else {
        const id = forma.id;
        await editarCategoriaAdmin(id, limpio);
        setCatalogo((actual) => actual && ({
          ...actual,
          categorias: ordenar(actual.categorias.map((c) => (c.id === id ? { ...c, nombre: limpio } : c))),
        }));
        onAviso(`La categoría «${limpio}» quedó actualizada.`);
      }
      cerrarForma();
    } catch (e) {
      setErrorForma(esNombreRepetido(e) ? "Ya existe con ese nombre." : mensaje(e, "No pudimos guardar."));
    } finally {
      setGuardando(false);
    }
  }

  async function cambiarActiva(tipo: Tipo, id: number, activa: boolean, nombre: string, lugares: number) {
    if (!activa) {
      setConfirmando({ tipo, id, nombre, lugares });
      return;
    }
    const clave = `${tipo}-${id}`;
    setProcesando(clave);
    setError("");
    try {
      if (tipo === "zona") await cambiarActivaZonaAdmin(id, true);
      else await cambiarActivaCategoriaAdmin(id, true);
      setCatalogo((actual) => actual && (tipo === "zona"
        ? { ...actual, zonas: ordenar(actual.zonas.map((z) => (z.id === id ? { ...z, activa: true } : z))) }
        : { ...actual, categorias: ordenar(actual.categorias.map((c) => (c.id === id ? { ...c, activa: true } : c))) }));
      onAviso(`«${nombre}» vuelve a estar activa.`);
    } catch (e) {
      setError(mensaje(e, "No pudimos reactivar."));
    } finally {
      setProcesando("");
    }
  }

  async function confirmarDesactivacion() {
    if (!confirmando) return;
    const { tipo, id, nombre, lugares } = confirmando;
    setProcesando(`${tipo}-${id}`);
    setError("");
    try {
      if (tipo === "zona") await cambiarActivaZonaAdmin(id, false);
      else await cambiarActivaCategoriaAdmin(id, false);
      setCatalogo((actual) => actual && (tipo === "zona"
        ? { ...actual, zonas: ordenar(actual.zonas.map((z) => (z.id === id ? { ...z, activa: false } : z))) }
        : { ...actual, categorias: ordenar(actual.categorias.map((c) => (c.id === id ? { ...c, activa: false } : c))) }));
      setConfirmando(null);
      onAviso(`«${nombre}» quedó desactivada; ${lugares === 1 ? "el lugar se conserva" : `los ${lugares} lugares se conservan`}.`);
    } catch (e) {
      setError(mensaje(e, "No pudimos desactivar."));
    } finally {
      setProcesando("");
    }
  }

  const formulario = (tipo: Tipo) => forma?.tipo === tipo && (
    <form className={estilos.formulario} onSubmit={(e) => void guardar(e)} noValidate>
      <label className={estilos.campo}>
        Nombre
        <input
          value={nombre}
          onChange={(e) => setNombre(e.target.value)}
          maxLength={tipo === "zona" ? 80 : 50}
          autoComplete="off"
          autoFocus
        />
      </label>
      {tipo === "zona" && (
        <div className={estilos.campos}>
          <label className={estilos.campo}>
            Latitud
            <input type="number" step="any" value={latitud} onChange={(e) => setLatitud(e.target.value)} placeholder="-17.371672" />
          </label>
          <label className={estilos.campo}>
            Longitud
            <input type="number" step="any" value={longitud} onChange={(e) => setLongitud(e.target.value)} placeholder="-66.143916" />
          </label>
          <label className={estilos.campo}>
            Radio (m)
            <input type="number" value={radio} onChange={(e) => setRadio(e.target.value)} min={50} max={10000} />
          </label>
        </div>
      )}
      {errorForma && <p className={estilos.error} role="alert">{errorForma}</p>}
      <div className={estilos.acciones}>
        <button type="submit" className="hz-btn hz-btn-primary" disabled={guardando}>
          {guardando ? "Guardando…" : forma.id === null ? "Crear" : "Guardar cambios"}
        </button>
        <button type="button" className="hz-btn" onClick={cerrarForma}>Cancelar</button>
      </div>
    </form>
  );

  return (
    <div className={estilos.contenedor}>
      {error && <p className={estilos.error} role="alert">{error}</p>}

      {vista === "zonas" && (
        <section className={estilos.bloque} aria-labelledby="titulo-zonas">
          <div className={estilos.cabecera}>
            <div>
              <h2 id="titulo-zonas">Zonas (campus)</h2>
              <p>Cada zona tiene un centro y un radio. Al desactivarla, los lugares se conservan pero deja de ofrecerse.</p>
            </div>
            {forma?.tipo !== "zona" && (
              <button type="button" className="hz-btn hz-btn-primary" onClick={() => abrirNueva("zona")}>
                <IconoMas tamano={18} /> Nueva zona
              </button>
            )}
          </div>

          {formulario("zona")}

          {catalogo === null ? (
            <div className={estilos.cargando} role="status" aria-label="Cargando zonas">
              <span className="hz-skeleton" /><span className="hz-skeleton" />
            </div>
          ) : catalogo.zonas.length === 0 ? (
            <p className={estilos.vacio}>Todavía no hay zonas. Crea al menos una para que los estudiantes elijan su campus.</p>
          ) : (
            <ul className={estilos.lista}>
              {catalogo.zonas.map((z) => (
                <li key={z.id} className={z.activa ? estilos.fila : `${estilos.fila} ${estilos.filaInactiva}`}>
                  <div className={estilos.datos}>
                    <span className={estilos.nombre}>{z.nombre}</span>
                    <span className={estilos.dato}>
                      {z.latitud}, {z.longitud} · {z.radioMaxM} m · {z.lugares} {z.lugares === 1 ? "lugar" : "lugares"}
                    </span>
                  </div>
                  <span className={z.activa ? estilos.activo : estilos.inactivo}>{z.activa ? "Activa" : "Desactivada"}</span>
                  <div className={estilos.accionesFila}>
                    <button type="button" className="hz-btn" onClick={() => abrirEditar("zona", z)}>Editar</button>
                    {confirmando?.tipo === "zona" && confirmando.id === z.id ? (
                      <>
                        <span className={estilos.pregunta}>{textoConfirmarDesactivar("zona", z.nombre, z.lugares)}</span>
                        <button type="button" className="hz-btn hz-btn-peligro" disabled={procesando === `zona-${z.id}`} onClick={() => void confirmarDesactivacion()}>
                          Sí, desactivar
                        </button>
                        <button type="button" className="hz-btn" onClick={() => setConfirmando(null)}>No</button>
                      </>
                    ) : (
                      <button
                        type="button"
                        className={z.activa ? "hz-btn hz-btn-peligro" : "hz-btn"}
                        disabled={procesando === `zona-${z.id}`}
                        onClick={() => void cambiarActiva("zona", z.id, !z.activa, z.nombre, z.lugares)}
                      >
                        {z.activa ? "Desactivar" : "Reactivar"}
                      </button>
                    )}
                  </div>
                </li>
              ))}
            </ul>
          )}
        </section>
      )}

      {vista === "categorias" && (
        <section className={estilos.bloque} aria-labelledby="titulo-categorias">
          <div className={estilos.cabecera}>
            <div>
              <h2 id="titulo-categorias">Categorías</h2>
              <p>Los tipos de lugar del catálogo. Una categoría desactivada no aparece en formularios nuevos.</p>
            </div>
            {forma?.tipo !== "categoria" && (
              <button type="button" className="hz-btn hz-btn-primary" onClick={() => abrirNueva("categoria")}>
                <IconoMas tamano={18} /> Nueva categoría
              </button>
            )}
          </div>

          {formulario("categoria")}

          {catalogo === null ? (
            <div className={estilos.cargando} role="status" aria-label="Cargando categorías">
              <span className="hz-skeleton" /><span className="hz-skeleton" />
            </div>
          ) : catalogo.categorias.length === 0 ? (
            <p className={estilos.vacio}>Todavía no hay categorías.</p>
          ) : (
            <ul className={estilos.lista}>
              {catalogo.categorias.map((c) => (
                <li key={c.id} className={c.activa ? estilos.fila : `${estilos.fila} ${estilos.filaInactiva}`}>
                  <div className={estilos.datos}>
                    <span className={estilos.nombre}>{c.nombre}</span>
                    <span className={estilos.dato}>{c.lugares} {c.lugares === 1 ? "lugar" : "lugares"}</span>
                  </div>
                  <span className={c.activa ? estilos.activo : estilos.inactivo}>{c.activa ? "Activa" : "Desactivada"}</span>
                  <div className={estilos.accionesFila}>
                    <button type="button" className="hz-btn" onClick={() => abrirEditar("categoria", c)}>Editar</button>
                    {confirmando?.tipo === "categoria" && confirmando.id === c.id ? (
                      <>
                        <span className={estilos.pregunta}>{textoConfirmarDesactivar("categoria", c.nombre, c.lugares)}</span>
                        <button type="button" className="hz-btn hz-btn-peligro" disabled={procesando === `categoria-${c.id}`} onClick={() => void confirmarDesactivacion()}>
                          Sí, desactivar
                        </button>
                        <button type="button" className="hz-btn" onClick={() => setConfirmando(null)}>No</button>
                      </>
                    ) : (
                      <button
                        type="button"
                        className={c.activa ? "hz-btn hz-btn-peligro" : "hz-btn"}
                        disabled={procesando === `categoria-${c.id}`}
                        onClick={() => void cambiarActiva("categoria", c.id, !c.activa, c.nombre, c.lugares)}
                      >
                        {c.activa ? "Desactivar" : "Reactivar"}
                      </button>
                    )}
                  </div>
                </li>
              ))}
            </ul>
          )}
        </section>
      )}
    </div>
  );
}
