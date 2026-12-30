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

  // Banda superior en pizarra y jade clinico mate
  doc.setFillColor(27, 38, 44);
  doc.rect(0, 0, 210, 38, "F");

  doc.setFillColor(47, 93, 80);
  doc.rect(0, 38, 210, 3, "F");

  doc.setTextColor(243, 244, 242);
  doc.setFont("helvetica", "bold");
  doc.setFontSize(19);
  doc.text("CONSULTORIO DE ODONTOLOGIA", 16, 18);

  doc.setFont("helvetica", "normal");
  doc.setFontSize(10);
  doc.text("Atencion Clinica Especializada | Torre Medica Centro Clinico, Cons. 402", 16, 26);
  doc.text("Comprobante Oficial de Pago por Servicios Odontologicos", 16, 32);

  // Folio y estado
  doc.setTextColor(27, 38, 44);
  doc.setFont("helvetica", "bold");
  doc.setFontSize(14);
  doc.text(`FACTURA No. ${datos.numero}`, 16, 54);

  doc.setFillColor(226, 235, 231);
  doc.roundedRect(154, 46, 40, 10, 2, 2, "F");
  doc.setTextColor(47, 93, 80);
  doc.setFontSize(10);
  doc.text(datos.estado.toUpperCase(), 174, 52.5, { align: "center" });

  doc.setTextColor(82, 96, 102);
  doc.setFont("helvetica", "normal");
  doc.setFontSize(10);
  doc.text(`Fecha de emision: ${datos.fecha}`, 16, 62);
  doc.text(`Metodo de pago: ${datos.metodoPago}`, 16, 68);

  // Caja del paciente
  doc.setDrawColor(216, 224, 220);
  doc.setFillColor(243, 244, 242);
  doc.roundedRect(16, 76, 178, 26, 3, 3, "FD");

  doc.setTextColor(27, 38, 44);
  doc.setFont("helvetica", "bold");
  doc.setFontSize(10);
  doc.text("PACIENTE", 22, 84);
  doc.setFont("helvetica", "normal");
  doc.setFontSize(12);
  doc.text(datos.paciente, 22, 92);

  // Tabla de concepto
  doc.setFillColor(27, 38, 44);
  doc.rect(16, 112, 178, 10, "F");
  doc.setTextColor(255, 255, 255);
  doc.setFont("helvetica", "bold");
  doc.setFontSize(10);
  doc.text("PROCEDIMIENTO / CONSULTA", 22, 118.5);
  doc.text("CANT.", 132, 118.5);
  doc.text("VALOR", 188, 118.5, { align: "right" });

  doc.setDrawColor(216, 224, 220);
  doc.rect(16, 122, 178, 14, "S");
  doc.setTextColor(27, 38, 44);
  doc.setFont("helvetica", "normal");
  doc.text(datos.procedimiento, 22, 130.5);
  doc.text("1", 136, 130.5);
  doc.text(montoTexto, 188, 130.5, { align: "right" });

  // Cuadro de totales
  doc.setFillColor(233, 238, 235);
  doc.setDrawColor(47, 93, 80);
  doc.roundedRect(114, 146, 80, 28, 3, 3, "FD");

  doc.setTextColor(82, 96, 102);
  doc.setFontSize(10);
  doc.text("Total Pagado:", 120, 156);
  doc.setTextColor(27, 38, 44);
  doc.setFont("helvetica", "bold");
  doc.setFontSize(13);
  doc.text(montoTexto, 188, 156, { align: "right" });

  doc.setFont("helvetica", "normal");
  doc.setFontSize(9.5);
  doc.setTextColor(46, 111, 94);
  doc.text("Saldo Pendiente: $0 COP", 120, 166);

  // Pie legal
  doc.setDrawColor(216, 224, 220);
  doc.line(16, 265, 194, 265);
  doc.setTextColor(82, 96, 102);
  doc.setFontSize(8.5);
  doc.text("Consultorio de Odontologia -- Proteccion de datos y custodia clinica conforme a la Ley 1581 de 2012.", 16, 272);
  doc.text("Comprobante emitido electronicamente para soporte del paciente.", 16, 278);

  doc.save(`Factura-${datos.numero}.pdf`);
}
