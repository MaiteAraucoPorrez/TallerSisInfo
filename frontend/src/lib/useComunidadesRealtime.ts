"use client";

import { useEffect } from "react";
import { seguirComunidad, useEventoEnVivo } from "./tiempoReal";

export type EventoComunidad = {
  comunidadId: number;
  estado: string;
  confirmados: number;
};

export function useComunidadesRealtime(comunidadIds: readonly number[], onActualizada: (evento: EventoComunidad) => void) {
  const ids = comunidadIds.join(",");

  useEventoEnVivo("comunidadActualizada", onActualizada);

  useEffect(() => {
    const soltar = ids ? ids.split(",").map((id) => seguirComunidad(Number(id))) : [];
    return () => soltar.forEach((f) => f());
  }, [ids]);
}
