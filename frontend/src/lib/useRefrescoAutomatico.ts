"use client";
import { useEffect, useRef } from "react";
import { useAlReconectar, useEventoEnVivo } from "./tiempoReal";

export function useRefrescoAutomatico(refrescar: () => void) {
  const actual = useRef(refrescar);
  useEffect(() => {
    actual.current = refrescar;
  }, [refrescar]);

  useEventoEnVivo("avisosCambiaron", () => actual.current());
  useAlReconectar(() => actual.current());

  useEffect(() => {
    const alVolver = () => {
      if (document.visibilityState === "visible") actual.current();
    };
    document.addEventListener("visibilitychange", alVolver);
    return () => document.removeEventListener("visibilitychange", alVolver);
  }, []);
}
