export interface DatosFacturaPdf {
  numero: string;
  fecha: string;
  paciente: string;
  procedimiento: string;
  metodoPago: string;
  montoPagado: number;
  estado: string;
}

function escaparTextoPdf(texto: string): string {
  return texto
    .normalize("NFD")
    .replace(/[\u0300-\u036f]/g, "")
    .replace(/\\/g, "\\\\")
    .replace(/\(/g, "\\(")
    .replace(/\)/g, "\\)");
}

export function descargarFacturaPdf(datos: DatosFacturaPdf): void {
  const montoFormateado = `$${datos.montoPagado.toLocaleString("es-CO")} COP`;
  const lineas: Array<{ x: number; y: number; size: number; texto: string }> = [
    { x: 50, y: 760, size: 18, texto: "AURA DENTAL STUDIO" },
    { x: 50, y: 740, size: 10, texto: "Odontologia Estetica y Especializada | Sede Principal - Cons. 402" },
    { x: 50, y: 710, size: 14, texto: `COMPROBANTE DE FACTURA: ${datos.numero}` },
    { x: 50, y: 685, size: 11, texto: `Fecha de emision: ${datos.fecha}` },
    { x: 50, y: 665, size: 11, texto: `Estado de pago: ${datos.estado}` },
    { x: 50, y: 635, size: 12, texto: "DETALLE DEL PACIENTE Y CONSULTA" },
    { x: 50, y: 610, size: 11, texto: `Paciente: ${datos.paciente}` },
    { x: 50, y: 590, size: 11, texto: `Procedimiento / Cita: ${datos.procedimiento}` },
    { x: 50, y: 570, size: 11, texto: `Metodo de pago: ${datos.metodoPago}` },
    { x: 50, y: 535, size: 14, texto: `TOTAL PAGADO: ${montoFormateado}` },
    { x: 50, y: 515, size: 11, texto: "Saldo pendiente: $0 COP" },
    { x: 50, y: 465, size: 9, texto: "Documento generado automaticamente por AURA Dental Studio." },
    { x: 50, y: 450, size: 9, texto: "Proteccion de datos y custodia clinica conforme a Ley 1581 de 2012." }
  ];

  const contenidoStream = [
    "BT",
    ...lineas.map((l) => `/F1 ${l.size} Tf 1 0 0 1 ${l.x} ${l.y} Tm (${escaparTextoPdf(l.texto)}) Tj`),
    "ET"
  ].join("\n");

  const objetos = [
    "1 0 obj << /Type /Catalog /Pages 2 0 R >> endobj",
    "2 0 obj << /Type /Pages /Kids [3 0 R] /Count 1 >> endobj",
    "3 0 obj << /Type /Page /Parent 2 0 R /MediaBox [0 0 612 792] /Contents 4 0 R /Resources << /Font << /F1 5 0 R >> >> >> endobj",
    `4 0 obj << /Length ${contenidoStream.length} >> stream\n${contenidoStream}\nendstream endobj`,
    "5 0 obj << /Type /Font /Subtype /Type1 /BaseFont /Helvetica >> endobj"
  ];

  let pdf = "%PDF-1.4\n";
  const offsets: number[] = [0];

  for (const obj of objetos) {
    offsets.push(pdf.length);
    pdf += `${obj}\n`;
  }

  const inicioXref = pdf.length;
  pdf += `xref\n0 ${objetos.length + 1}\n0000000000 65535 f \n`;
  for (let i = 1; i < offsets.length; i++) {
    pdf += `${String(offsets[i]).padStart(10, "0")} 00000 n \n`;
  }
  pdf += `trailer << /Size ${objetos.length + 1} /Root 1 0 R >>\nstartxref\n${inicioXref}\n%%EOF`;

  const blob = new Blob([pdf], { type: "application/pdf" });
  const url = URL.createObjectURL(blob);
  const enlace = document.createElement("a");
  enlace.href = url;
  enlace.download = `Factura-${datos.numero}.pdf`;
  document.body.appendChild(enlace);
  enlace.click();
  enlace.remove();
  window.setTimeout(() => URL.revokeObjectURL(url), 1000);
}
