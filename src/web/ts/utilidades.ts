export type SuperficieDental = "O" | "M" | "D" | "V" | "L" | "COMPLETO";

export type CondicionDental =
  | "CARIES"
  | "RESINA"
  | "CARILLA"
  | "ENDODONCIA"
  | "IMPLANTE"
  | "CORONA"
  | "AUSENTE";

export function formatearMonedaCop(valor: number): string {
  return new Intl.NumberFormat("es-CO", {
    style: "currency",
    currency: "COP",
    maximumFractionDigits: 0
  }).format(valor);
}

export function formatearFechaHora(iso: string): string {
  const fecha = new Date(iso);
  if (Number.isNaN(fecha.getTime())) return iso;
  return new Intl.DateTimeFormat("es-CO", {
    day: "2-digit",
    month: "short",
    year: "numeric",
    hour: "2-digit",
    minute: "2-digit"
  }).format(fecha);
}

export function formatearFechaCorta(iso: string): string {
  const fecha = new Date(iso);
  if (Number.isNaN(fecha.getTime())) return iso;
  return new Intl.DateTimeFormat("es-CO", {
    day: "2-digit",
    month: "2-digit",
    year: "numeric"
  }).format(fecha);
}

function escaparCeldaCsv(valor: string | number): string {
  const texto = String(valor ?? "");
  if (/[",\n\r;]/.test(texto)) {
    return `"${texto.replace(/"/g, '""')}"`;
  }
  return texto;
}

export function generarCsv(encabezados: string[], filas: Array<Array<string | number>>): string {
  const lineas = [
    encabezados.map(escaparCeldaCsv).join(","),
    ...filas.map((fila) => fila.map(escaparCeldaCsv).join(","))
  ];
  return `\uFEFF${lineas.join("\r\n")}`;
}

export function descargarCsv(
  nombreArchivo: string,
  encabezados: string[],
  filas: Array<Array<string | number>>
): void {
  const contenido = generarCsv(encabezados, filas);
  const blob = new Blob([contenido], { type: "text/csv;charset=utf-8;" });
  const url = URL.createObjectURL(blob);
  const enlace = document.createElement("a");
  enlace.href = url;
  enlace.download = nombreArchivo.endsWith(".csv") ? nombreArchivo : `${nombreArchivo}.csv`;
  document.body.appendChild(enlace);
  enlace.click();
  enlace.remove();
  window.setTimeout(() => URL.revokeObjectURL(url), 1000);
}
