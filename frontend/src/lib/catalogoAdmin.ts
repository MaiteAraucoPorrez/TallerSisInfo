import { pedirApi } from "@/lib/api";

export type ZonaAdmin = {
  id: number;
  nombre: string;
  latitud: number;
  longitud: number;
  radioMaxM: number;
  activa: boolean;
  lugares: number;
};

export type CategoriaGestionAdmin = { id: number; nombre: string; activa: boolean; lugares: number };

export type CatalogoAdmin = { zonas: ZonaAdmin[]; categorias: CategoriaGestionAdmin[] };

export type GuardarZona = { nombre: string; latitud: number; longitud: number; radioMaxM: number };

export const listarCatalogoAdmin = () => pedirApi<CatalogoAdmin>("/api/admin/catalogo");

export const crearZonaAdmin = (zona: GuardarZona) =>
  pedirApi<{ id: number }>("/api/admin/zonas", { method: "POST", body: JSON.stringify(zona) });

export const editarZonaAdmin = (id: number, zona: GuardarZona) =>
  pedirApi<void>(`/api/admin/zonas/${id}`, { method: "PUT", body: JSON.stringify(zona) });

export const cambiarActivaZonaAdmin = (id: number, activa: boolean) =>
  pedirApi<void>(`/api/admin/zonas/${id}/activa`, { method: "PATCH", body: JSON.stringify({ activa }) });

export const crearCategoriaAdmin = (nombre: string) =>
  pedirApi<{ id: number }>("/api/admin/categorias", { method: "POST", body: JSON.stringify({ nombre }) });

export const editarCategoriaAdmin = (id: number, nombre: string) =>
  pedirApi<void>(`/api/admin/categorias/${id}`, { method: "PUT", body: JSON.stringify({ nombre }) });

export const cambiarActivaCategoriaAdmin = (id: number, activa: boolean) =>
  pedirApi<void>(`/api/admin/categorias/${id}/activa`, { method: "PATCH", body: JSON.stringify({ activa }) });
