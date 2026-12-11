import { descargarFacturaPdf } from "./facturaPdf.js";
import { renderizarGraficasFinancieras } from "./graficas.js";

interface CitaPanel {
  paciente: string;
  procedimiento: string;
  valorConsulta: number;
  fecha: string;
  estado: "Programada" | "Confirmada" | "Pagada" | "Cancelada";
}

interface FacturaPanel {
  numero: string;
  fecha: string;
  paciente: string;
  procedimiento: string;
  metodoPago: string;
  total: number;
  estado: "Pagada";
}

const citas: CitaPanel[] = [
  { paciente: "Laura Martinez", procedimiento: "Endodoncia Unirradicular", valorConsulta: 420000, fecha: "12/12 09:00", estado: "Programada" },
  { paciente: "Carlos Mendoza", procedimiento: "Micro-Diseno DSD", valorConsulta: 1250000, fecha: "12/12 10:30", estado: "Confirmada" },
  { paciente: "Sofia Ramirez", procedimiento: "Valoracion Odontologica", valorConsulta: 80000, fecha: "12/12 14:00", estado: "Programada" }
];

const facturas: FacturaPanel[] = [
  { numero: "FAC-1042", fecha: "11/12/2026", paciente: "Carlos Mendoza", procedimiento: "Micro-Diseno DSD", metodoPago: "Tarjeta", total: 1250000, estado: "Pagada" },
  { numero: "FAC-1043", fecha: "11/12/2026", paciente: "Andrea Gomez", procedimiento: "Endodoncia Unirradicular", metodoPago: "Transferencia", total: 420000, estado: "Pagada" }
];

let ingresosMesCop = 18450000;
let proyeccionMesCop = 24000000;

export function inicializarPanelOperativo(): void {
  if (!document.getElementById("vista-resumen")) return;

  configurarNavegacionSidebar();
  actualizarMetricasYTablas();
  configurarModales();
}

function configurarNavegacionSidebar(): void {
  const botones = document.querySelectorAll<HTMLButtonElement>(".nav-lateral-btn");
  const vistas = document.querySelectorAll<HTMLElement>(".vista-panel");

  botones.forEach((btn) => {
    btn.addEventListener("click", () => {
      const destino = btn.dataset.vista;
      if (!destino) return;

      botones.forEach((b) => b.classList.toggle("activo", b === btn));
      vistas.forEach((v) => v.classList.toggle("activa", v.id === destino));

      if (destino === "vista-resumen" || destino === "vista-finanzas") {
        renderizarGraficasFinancieras(ingresosMesCop / 1000000, proyeccionMesCop / 1000000);
      }
    });
  });
}

function actualizarMetricasYTablas(): void {
  const kpiIngresos = document.getElementById("kpi-ingresos");
  const kpiProyeccion = document.getElementById("kpi-proyeccion");
  const anilloMeta = document.getElementById("anillo-meta");

  if (kpiIngresos) kpiIngresos.textContent = `$${ingresosMesCop.toLocaleString("es-CO")}`;
  if (kpiProyeccion) kpiProyeccion.textContent = `$${proyeccionMesCop.toLocaleString("es-CO")}`;

  if (anilloMeta && proyeccionMesCop > 0) {
    const porcentaje = Math.min(100, Math.round((ingresosMesCop / proyeccionMesCop) * 100));
    anilloMeta.setAttribute("data-etiqueta", `${porcentaje}%`);
    anilloMeta.style.setProperty("--progreso-anillo", `${porcentaje}%`);
  }

  renderizarTablaCitas();
  renderizarTablaFacturas();
  renderizarGraficasFinancieras(ingresosMesCop / 1000000, proyeccionMesCop / 1000000);
}

function renderizarTablaCitas(): void {
  const cuerpoCitas = document.getElementById("tabla-citas-body");
  if (!cuerpoCitas) return;

  cuerpoCitas.innerHTML = "";
  citas.forEach((cita, idx) => {
    const tr = document.createElement("tr");
    const claseEstado =
      cita.estado === "Confirmada" || cita.estado === "Pagada" ? "estado-confirmada" :
      cita.estado === "Cancelada" ? "estado-cancelada" : "estado-pendiente";

    tr.innerHTML = `
      <td><strong>${cita.paciente}</strong></td>
      <td>${cita.procedimiento}</td>
      <td>$${cita.valorConsulta.toLocaleString("es-CO")}</td>
      <td>${cita.fecha}</td>
      <td><span class="insignia-estado ${claseEstado}">${cita.estado}</span></td>
      <td class="acciones-celda">
        <button type="button" class="boton-frame" data-wa-accion="Confirmada" data-idx="${idx}">Confirmar</button>
        <button type="button" class="boton-frame" data-cobrar-idx="${idx}">Cobrar + PDF</button>
        <button type="button" class="boton-frame" data-wa-accion="Cancelada" data-idx="${idx}">Rechazar</button>
      </td>
    `;
    cuerpoCitas.appendChild(tr);
  });

  cuerpoCitas.querySelectorAll<HTMLButtonElement>("[data-wa-accion]").forEach((btn) => {
    btn.addEventListener("click", () => {
      const idx = Number(btn.dataset.idx);
      const nuevoEstado = btn.dataset.waAccion as CitaPanel["estado"];
      if (nuevoEstado === "Cancelada" && citas[idx].estado !== "Cancelada") {
        proyeccionMesCop = Math.max(ingresosMesCop, proyeccionMesCop - citas[idx].valorConsulta);
      }
      citas[idx].estado = nuevoEstado;
      actualizarMetricasYTablas();
    });
  });

  cuerpoCitas.querySelectorAll<HTMLButtonElement>("[data-cobrar-idx]").forEach((btn) => {
    btn.addEventListener("click", () => {
      const idx = Number(btn.dataset.cobrarIdx);
      const cita = citas[idx];
      cita.estado = "Pagada";
      registrarFacturaYDescargar(cita.paciente, cita.procedimiento, cita.valorConsulta, "Tarjeta");
    });
  });
}

function renderizarTablaFacturas(): void {
  const cuerpoFacturas = document.getElementById("tabla-facturas-body");
  if (!cuerpoFacturas) return;

  cuerpoFacturas.innerHTML = "";
  facturas.forEach((fac, idx) => {
    const tr = document.createElement("tr");
    tr.innerHTML = `
      <td><strong>${fac.numero}</strong></td>
      <td>${fac.paciente}</td>
      <td>${fac.procedimiento}</td>
      <td>${fac.metodoPago}</td>
      <td>$${fac.total.toLocaleString("es-CO")}</td>
      <td><span class="insignia-estado estado-confirmada">${fac.estado}</span></td>
      <td><button type="button" class="boton-frame activo" data-pdf-idx="${idx}">Descargar PDF</button></td>
    `;
    cuerpoFacturas.appendChild(tr);
  });

  cuerpoFacturas.querySelectorAll<HTMLButtonElement>("[data-pdf-idx]").forEach((btn) => {
    btn.addEventListener("click", () => {
      const fac = facturas[Number(btn.dataset.pdfIdx)];
      descargarFacturaPdf({
        numero: fac.numero,
        fecha: fac.fecha,
        paciente: fac.paciente,
        procedimiento: fac.procedimiento,
        metodoPago: fac.metodoPago,
        montoPagado: fac.total,
        estado: fac.estado
      });
    });
  });
}

function registrarFacturaYDescargar(
  paciente: string,
  procedimiento: string,
  monto: number,
  metodoPago: string
): void {
  const numero = `FAC-${1044 + facturas.length}`;
  const fecha = new Date().toLocaleDateString("es-CO");

  facturas.unshift({
    numero,
    fecha,
    paciente,
    procedimiento,
    metodoPago,
    total: monto,
    estado: "Pagada"
  });

  ingresosMesCop += monto;
  actualizarMetricasYTablas();

  descargarFacturaPdf({
    numero,
    fecha,
    paciente,
    procedimiento,
    metodoPago,
    montoPagado: monto,
    estado: "Pagada"
  });
}

function configurarModales(): void {
  const vincular = (btnId: string, modalId: string): void => {
    const btn = document.getElementById(btnId);
    const modal = document.getElementById(modalId) as HTMLDialogElement | null;
    btn?.addEventListener("click", () => modal?.showModal());
  };

  vincular("btn-abrir-modal-paciente", "modal-paciente");
  vincular("btn-abrir-modal-cita", "modal-cita");
  vincular("btn-abrir-modal-cita-2", "modal-cita");
  vincular("btn-abrir-modal-pago", "modal-pago");

  document.querySelectorAll<HTMLButtonElement>("[data-cerrar-modal]").forEach((btn) => {
    btn.addEventListener("click", () => {
      const id = btn.dataset.cerrarModal;
      if (!id) return;
      (document.getElementById(id) as HTMLDialogElement | null)?.close();
    });
  });

  document.getElementById("form-modal-paciente")?.addEventListener("submit", (e) => {
    e.preventDefault();
    (document.getElementById("modal-paciente") as HTMLDialogElement).close();
  });

  document.getElementById("form-modal-cita")?.addEventListener("submit", (e) => {
    e.preventDefault();
    const paciente = (document.getElementById("cita-paciente") as HTMLInputElement).value;
    const fecha = (document.getElementById("cita-fecha") as HTMLInputElement).value.replace("T", " ");
    const [procedimiento, valorTexto] = (document.getElementById("cita-proc") as HTMLSelectElement).value.split("|");
    const valorConsulta = Number(valorTexto || "0");

    citas.unshift({ paciente, procedimiento, valorConsulta, fecha, estado: "Programada" });
    proyeccionMesCop += valorConsulta;
    actualizarMetricasYTablas();
    (document.getElementById("modal-cita") as HTMLDialogElement).close();
  });

  document.getElementById("form-modal-pago")?.addEventListener("submit", (e) => {
    e.preventDefault();
    const paciente = (document.getElementById("pago-paciente") as HTMLInputElement).value;
    const procedimiento = (document.getElementById("pago-procedimiento") as HTMLInputElement).value;
    const monto = Number((document.getElementById("pago-monto") as HTMLInputElement).value);
    const metodo = (document.getElementById("pago-metodo") as HTMLSelectElement).value;

    registrarFacturaYDescargar(paciente, procedimiento, monto, metodo);
    (document.getElementById("modal-pago") as HTMLDialogElement).close();
  });
}
