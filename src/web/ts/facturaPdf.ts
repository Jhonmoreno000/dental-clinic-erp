import { jsPDF } from "jspdf";

export interface DatosFacturaPdf {
  numero: string;
  fecha: string;
  paciente: string;
  procedimiento: string;
  metodoPago: string;
  montoPagado: number;
  estado: string;
}

export function descargarFacturaPdf(datos: DatosFacturaPdf): void {
  const doc = new jsPDF({ orientation: "portrait", unit: "mm", format: "a4" });
  const montoTexto = `$${datos.montoPagado.toLocaleString("es-CO")} COP`;

  // Banda superior corporativa AURA Dental Studio
  doc.setFillColor(11, 31, 58);
  doc.rect(0, 0, 210, 38, "F");

  doc.setFillColor(13, 148, 136);
  doc.rect(0, 38, 210, 3, "F");

  doc.setTextColor(255, 255, 255);
  doc.setFont("helvetica", "bold");
  doc.setFontSize(20);
  doc.text("AURA DENTAL STUDIO", 16, 18);

  doc.setFont("helvetica", "normal");
  doc.setFontSize(10);
  doc.text("Odontologia Estetica y Especializada | Torre Medica Centro Clinico, Cons. 402", 16, 26);
  doc.text("Comprobante Oficial de Pago y Servicios Odontologicos", 16, 32);

  // Folio y estado
  doc.setTextColor(11, 31, 58);
  doc.setFont("helvetica", "bold");
  doc.setFontSize(14);
  doc.text(`FACTURA No. ${datos.numero}`, 16, 54);

  doc.setFillColor(204, 251, 241);
  doc.roundedRect(154, 46, 40, 10, 2, 2, "F");
  doc.setTextColor(15, 118, 110);
  doc.setFontSize(10);
  doc.text(datos.estado.toUpperCase(), 174, 52.5, { align: "center" });

  doc.setTextColor(71, 85, 105);
  doc.setFont("helvetica", "normal");
  doc.setFontSize(10);
  doc.text(`Fecha de emision: ${datos.fecha}`, 16, 62);
  doc.text(`Metodo de pago: ${datos.metodoPago}`, 16, 68);

  // Caja de datos del paciente
  doc.setDrawColor(226, 232, 240);
  doc.setFillColor(248, 250, 252);
  doc.roundedRect(16, 76, 178, 26, 3, 3, "FD");

  doc.setTextColor(11, 31, 58);
  doc.setFont("helvetica", "bold");
  doc.setFontSize(10);
  doc.text("PACIENTE", 22, 84);
  doc.setFont("helvetica", "normal");
  doc.setFontSize(12);
  doc.text(datos.paciente, 22, 92);

  // Tabla de detalle
  doc.setFillColor(11, 31, 58);
  doc.rect(16, 112, 178, 10, "F");
  doc.setTextColor(255, 255, 255);
  doc.setFont("helvetica", "bold");
  doc.setFontSize(10);
  doc.text("CONCEPTO / PROCEDIMIENTO", 22, 118.5);
  doc.text("CANT.", 132, 118.5);
  doc.text("VALOR", 188, 118.5, { align: "right" });

  doc.setDrawColor(226, 232, 240);
  doc.rect(16, 122, 178, 14, "S");
  doc.setTextColor(11, 31, 58);
  doc.setFont("helvetica", "normal");
  doc.text(datos.procedimiento, 22, 130.5);
  doc.text("1", 136, 130.5);
  doc.text(montoTexto, 188, 130.5, { align: "right" });

  // Resumen de totales
  doc.setFillColor(240, 253, 250);
  doc.setDrawColor(13, 148, 136);
  doc.roundedRect(114, 146, 80, 28, 3, 3, "FD");

  doc.setTextColor(71, 85, 105);
  doc.setFontSize(10);
  doc.text("Total Pagado:", 120, 156);
  doc.setTextColor(11, 31, 58);
  doc.setFont("helvetica", "bold");
  doc.setFontSize(13);
  doc.text(montoTexto, 188, 156, { align: "right" });

  doc.setFont("helvetica", "normal");
  doc.setFontSize(9.5);
  doc.setTextColor(5, 150, 105);
  doc.text("Saldo Pendiente: $0 COP", 120, 166);

  // Pie de pagina legal
  doc.setDrawColor(226, 232, 240);
  doc.line(16, 265, 194, 265);
  doc.setTextColor(100, 116, 139);
  doc.setFontSize(8.5);
  doc.text("AURA Dental Studio -- Proteccion de datos y custodia de Historia Clinica conforme a Ley 1581 de 2012.", 16, 272);
  doc.text("Gracias por confiar tu sonrisa a nuestro equipo de especialistas.", 16, 278);

  doc.save(`Factura-${datos.numero}.pdf`);
}
