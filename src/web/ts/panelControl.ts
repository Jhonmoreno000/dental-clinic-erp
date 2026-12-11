import { renderizarGraficasFinancieras } from "./graficas.js";

interface CitaPanel {
  paciente: string;
  fecha: string;
  estado: "Programada" | "Confirmada" | "Cancelada";
}

interface FacturaPanel {
  numero: string;
  paciente: string;
  total: number;
  estado: "Emitida" | "Pagada";
}

const citas: CitaPanel[] = [
  { paciente: "Laura Martinez", fecha: "12/12 09:00", estado: "Programada" },
  { paciente: "Carlos Mendoza", fecha: "12/12 10:30", estado: "Confirmada" },
  { paciente: "Sofia Ramirez", fecha: "12/12 14:00", estado: "Programada" }
];

const facturas: FacturaPanel[] = [
  { numero: "FAC-1042", paciente: "Carlos Mendoza", total: 1250000, estado: "Pagada" },
  { numero: "FAC-1043", paciente: "Laura Martinez", total: 420000, estado: "Emitida" }
];

let ingresosMesCop = 18450000;

export function inicializarPanelOperativo(): void {
  if (!document.getElementById("grafica-proyeccion")) return;

  renderizarTablas();
  renderizarGraficasFinancieras(ingresosMesCop / 1000000);
  configurarModales();
}

function renderizarTablas(): void {
  const cuerpoCitas = document.getElementById("tabla-citas-body");
  if (cuerpoCitas) {
    cuerpoCitas.innerHTML = "";
    citas.forEach((cita, idx) => {
      const tr = document.createElement("tr");
      const claseEstado =
        cita.estado === "Confirmada" ? "estado-confirmada" :
        cita.estado === "Cancelada" ? "estado-cancelada" : "estado-pendiente";

      tr.innerHTML = `
        <td>${cita.paciente}</td>
        <td>${cita.fecha}</td>
        <td><span class="insignia-estado ${claseEstado}">${cita.estado}</span></td>
        <td>
          <button type="button" class="boton-frame" data-wa-accion="Confirmada" data-idx="${idx}">Confirmar</button>
          <button type="button" class="boton-frame" data-wa-accion="Cancelada" data-idx="${idx}">Rechazar</button>
        </td>
      `;
      cuerpoCitas.appendChild(tr);
    });

    cuerpoCitas.querySelectorAll<HTMLButtonElement>("[data-wa-accion]").forEach((btn) => {
      btn.addEventListener("click", () => {
        const idx = Number(btn.dataset.idx);
        const nuevoEstado = btn.dataset.waAccion as CitaPanel["estado"];
        citas[idx].estado = nuevoEstado;
        renderizarTablas();
      });
    });
  }

  const cuerpoFacturas = document.getElementById("tabla-facturas-body");
  if (cuerpoFacturas) {
    cuerpoFacturas.innerHTML = "";
    facturas.forEach((fac) => {
      const tr = document.createElement("tr");
      const clase = fac.estado === "Pagada" ? "estado-confirmada" : "estado-pendiente";
      tr.innerHTML = `
        <td>${fac.numero}</td>
        <td>${fac.paciente}</td>
        <td>$${fac.total.toLocaleString("es-CO")}</td>
        <td><span class="insignia-estado ${clase}">${fac.estado}</span></td>
      `;
      cuerpoFacturas.appendChild(tr);
    });
  }
}

function configurarModales(): void {
  const vincular = (btnId: string, modalId: string): void => {
    const btn = document.getElementById(btnId);
    const modal = document.getElementById(modalId) as HTMLDialogElement | null;
    btn?.addEventListener("click", () => modal?.showModal());
  };

  vincular("btn-abrir-modal-paciente", "modal-paciente");
  vincular("btn-abrir-modal-cita", "modal-cita");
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
    citas.unshift({ paciente, fecha, estado: "Programada" });
    renderizarTablas();
    (document.getElementById("modal-cita") as HTMLDialogElement).close();
  });

  document.getElementById("form-modal-pago")?.addEventListener("submit", (e) => {
    e.preventDefault();
    const paciente = (document.getElementById("pago-paciente") as HTMLInputElement).value;
    const monto = Number((document.getElementById("pago-monto") as HTMLInputElement).value);
    facturas.unshift({
      numero: `FAC-${1044 + facturas.length}`,
      paciente,
      total: monto,
      estado: "Pagada"
    });
    ingresosMesCop += monto;
    const kpiIngresos = document.getElementById("kpi-ingresos");
    if (kpiIngresos) kpiIngresos.textContent = `$${ingresosMesCop.toLocaleString("es-CO")}`;

    renderizarTablas();
    renderizarGraficasFinancieras(ingresosMesCop / 1000000);
    (document.getElementById("modal-pago") as HTMLDialogElement).close();
  });
}
