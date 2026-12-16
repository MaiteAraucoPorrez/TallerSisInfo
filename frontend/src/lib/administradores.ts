import { pedirApi } from "./api";

export type Administrador = {
  id: number;
  nombre: string;
  correo: string;
  activo: boolean;
  /** Es la cuenta de quien está mirando. */
  esTu: boolean;
  creadoEn: string;
  /** Quién la agregó; null para las cuentas creadas antes (por semilla). */
  agregadoPor: string | null;
};

export type AltaAdministrador = { administrador: Administrador; contrasenaTemporal: string };

export type TipoMovimiento = "LUGAR" | "EVENTO" | "ADMINISTRADOR" | "CUENTA" | "CAMPUS" | "CATEGORIA" | "REPORTE" | "SANCION";

export type MovimientoAdmin = {
  fecha: string;
  adminId: number;
  adminNombre: string;
  tipo: TipoMovimiento;
  objetoId: number | null;
  descripcion: string;
};

export const listarAdministradores = () => pedirApi<Administrador[]>("/api/admin/administradores");

export const agregarAdministrador = (nombre: string, correo: string) =>
  pedirApi<AltaAdministrador>("/api/admin/administradores", { method: "POST", body: JSON.stringify({ nombre, correo }) });

export const cambiarEstadoAdministrador = (id: number, activo: boolean) =>
  pedirApi<Administrador>(`/api/admin/administradores/${id}`, { method: "PATCH", body: JSON.stringify({ activo }) });

export const nuevaContrasenaTemporal = (id: number) =>
  pedirApi<{ contrasenaTemporal: string }>(`/api/admin/administradores/${id}/contrasena-temporal`, { method: "POST" });

export const listarActividadAdmin = (adminId?: number | null, limite = 60) =>
  pedirApi<MovimientoAdmin[]>(`/api/admin/actividad?limite=${limite}${adminId ? `&adminId=${adminId}` : ""}`);
