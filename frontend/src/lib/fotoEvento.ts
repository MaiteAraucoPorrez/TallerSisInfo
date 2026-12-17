import {
  avisoFotoDescartada,
  avisoFotoReducida,
  buscarReduccion,
  dimensionesReducidas,
  nombreJpeg,
  planFoto,
  type IntentoReduccion,
} from "./reglasBorradorFlyer";

export type FotoPreparada = { foto: File | null; aviso: string | null };

async function cargarImagen(archivo: File): Promise<ImageBitmap | HTMLImageElement> {
  if (typeof createImageBitmap === "function") return createImageBitmap(archivo);
  const url = URL.createObjectURL(archivo);
  try {
    const img = new Image();
    img.src = url;
    await img.decode();
    return img;
  } finally {
    URL.revokeObjectURL(url);
  }
}

function aBlobJpeg(canvas: HTMLCanvasElement, calidad: number): Promise<Blob | null> {
  return new Promise((resolve) => canvas.toBlob(resolve, "image/jpeg", calidad));
}

async function reducirFoto(archivo: File): Promise<File | null> {
  const imagen = await cargarImagen(archivo);
  const anchoOriginal = "naturalWidth" in imagen ? imagen.naturalWidth : imagen.width;
  const altoOriginal = "naturalHeight" in imagen ? imagen.naturalHeight : imagen.height;
  if (!anchoOriginal || !altoOriginal) return null;

  return buscarReduccion(async ({ ladoMax, calidad }: IntentoReduccion) => {
    const { ancho, alto } = dimensionesReducidas(anchoOriginal, altoOriginal, ladoMax);
    const canvas = document.createElement("canvas");
    canvas.width = ancho;
    canvas.height = alto;
    const contexto = canvas.getContext("2d");
    if (!contexto) return null;
    contexto.fillStyle = "#ffffff";
    contexto.fillRect(0, 0, ancho, alto);
    contexto.drawImage(imagen, 0, 0, ancho, alto);
    const blob = await aBlobJpeg(canvas, calidad);
    return blob ? new File([blob], nombreJpeg(archivo.name), { type: "image/jpeg" }) : null;
  });
}

export async function prepararFotoDelBorrador(archivo: File): Promise<FotoPreparada> {
  const plan = planFoto(archivo);
  if (plan === "usar") return { foto: archivo, aviso: null };
  if (plan === "descartar") return { foto: null, aviso: avisoFotoDescartada(archivo.size) };

  try {
    const reducida = await reducirFoto(archivo);
    if (reducida) return { foto: reducida, aviso: avisoFotoReducida(archivo.size, reducida.size) };
  } catch {
  }
  return { foto: null, aviso: avisoFotoDescartada(archivo.size) };
}
