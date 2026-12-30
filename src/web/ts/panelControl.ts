import { descargarFacturaPdf } from "./facturaPdf.js";
import { renderizarGraficasFinancieras } from "./graficas.js";
import { notificarAlerta, notificarExito, notificarInfo } from "./notificaciones.js";

interface CitaPanel {
  paciente: string;
  procedimiento: string;
  valorConsulta: number;
  fecha: string;
  estado: "Programada" | "Confirmada" | "Pagada" | "Cancelada";
}

interface PacientePanel {
  nombre: string;
  documento: string;
  whatsapp: string;
  alertaMedica: string;
  ultimoControl: string;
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

interface CicloEsterilizacionPanel {
  lote: string;
  equipo: string;
  temperatura: string;
  indicador: "Aprobado" | "Revision";
  vencimiento: string;
  vigente: boolean;
}

interface AlertaNotificacion {
  id: number;
  titulo: string;
  detalle: string;
  critica: boolean;
  hora: string;
}

const citas: CitaPanel[] = [
  { paciente: "Laura Martinez", procedimiento: "Endodoncia Unirradicular", valorConsulta: 420000, fecha: "30/12 09:00", estado: "Programada" },
  { paciente: "Carlos Mendoza", procedimiento: "Micro-Diseno Estetico", valorConsulta: 1250000, fecha: "30/12 10:30", estado: "Confirmada" },
  { paciente: "Sofia Ramirez", procedimiento: "Valoracion Odontologica", valorConsulta: 80000, fecha: "30/12 14:00", estado: "Programada" }
];

const pacientes: PacientePanel[] = [
  { nombre: "Laura Martinez", documento: "1018452390", whatsapp: "+57 310 442 1820", alertaMedica: "Alergia a penicilina", ultimoControl: "14/12/2026" },
  { nombre: "Carlos Mendoza", documento: "79854120", whatsapp: "+57 300 715 9034", alertaMedica: "Sin alergias registradas", ultimoControl: "22/12/2026" },
  { nombre: "Sofia Ramirez", documento: "1022983411", whatsapp: "+57 315 802 4412", alertaMedica: "Hipertension controlada", ultimoControl: "05/12/2026" }
];

const facturas: FacturaPanel[] = [
  { numero: "FAC-1042", fecha: "28/12/2026", paciente: "Carlos Mendoza", procedimiento: "Micro-Diseno Estetico", metodoPago: "Tarjeta", total: 1250000, estado: "Pagada" },
  { numero: "FAC-1043", fecha: "29/12/2026", paciente: "Andrea Gomez", procedimiento: "Endodoncia Unirradicular", metodoPago: "Transferencia", total: 420000, estado: "Pagada" }
];

const ciclosEsterilizacion: CicloEsterilizacionPanel[] = [
  { lote: "LOTE-2026-091", equipo: "Autoclave Clase B - Unidad 1", temperatura: "134 C / 210 kPa", indicador: "Aprobado", vencimiento: "2027-01-15", vigente: true },
  { lote: "LOTE-2026-092", equipo: "Autoclave Clase B - Unidad 2", temperatura: "134 C / 212 kPa", indicador: "Aprobado", vencimiento: "2027-01-20", vigente: true },
  { lote: "LOTE-2026-084", equipo: "Autoclave Clase B - Unidad 1", temperatura: "134 C / 208 kPa", indicador: "Aprobado", vencimiento: "2026-12-31", vigente: false }
];

let alertasActivas: AlertaNotificacion[] = [
  { id: 1, titulo: "Cita sin confirmar (24h)", detalle: "Laura Martinez aun no responde el recordatorio WhatsApp para las 09:00.", critica: false, hora: "Hace 18 min" },
  { id: 2, titulo: "Lote proximo a vencer", detalle: "El paquete LOTE-2026-084 requiere re-esterilizacion antes de manana.", critica: true, hora: "Hace 42 min" },
  { id: 3, titulo: "Alerta medica en agenda", detalle: "Laura Martinez registra alergia a penicilina en su historia clinica.", critica: true, hora: "Hoy 08:00" }
];

let ingresosMesCop = 18450000;
let proyeccionMesCop = 24000000;
let filtroEstadoCita = "Todas";
let textoBusquedaCita = "";
let textoBusquedaPaciente = "";

export function inicializarPanelOperativo(): void {
  if (!document.getElementById("vista-resumen")) return;

  configurarNavegacionSidebar();
  configurarCentroNotificaciones();
  configurarFiltros();
  actualizarTodoElPanel();
  configurarModales();

  window.addEventListener("tema-cambiado", () => {
    renderizarGraficasFinancieras(ingresosMesCop / 1000000, proyeccionMesCop / 1000000);
  });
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

function configurarCentroNotificaciones(): void {
  const boton = document.getElementById("boton-campana-alertas");
  const panel = document.getElementById("panel-notificaciones");
  const btnLimpiar = document.getElementById("btn-limpiar-alertas");

  boton?.addEventListener("click", () => {
    const abierto = panel?.classList.toggle("abierto") ?? false;
    boton.setAttribute("aria-expanded", String(abierto));
  });

  btnLimpiar?.addEventListener("click", () => {
    alertasActivas = [];
    renderizarAlertas();
    notificarInfo("Todas las alertas fueron marcadas como atendidas.");
  });
}

function agregarAlertaOperativa(titulo: string, detalle: string, critica = false): void {
  alertasActivas.unshift({
    id: Date.now(),
    titulo,
    detalle,
    critica,
    hora: "Ahora"
  });
  renderizarAlertas();
}

function renderizarAlertas(): void {
  const lista = document.getElementById("lista-alertas-panel");
  const contador = document.getElementById("contador-alertas");
  const kpiAlertas = document.getElementById("kpi-alertas-activas");

  if (contador) {
    contador.textContent = String(alertasActivas.length);
    contador.style.display = alertasActivas.length > 0 ? "grid" : "none";
  }
  if (kpiAlertas) kpiAlertas.textContent = String(alertasActivas.length);
  if (!lista) return;

  if (alertasActivas.length === 0) {
    lista.innerHTML = `<p style="font-size: 0.88rem; color: var(--color-texto-secundario); padding: 0.5rem 0;">Sin alertas pendientes en este momento.</p>`;
    return;
  }

  lista.innerHTML = "";
  alertasActivas.forEach((alerta) => {
    const div = document.createElement("div");
    div.className = `item-alerta${alerta.critica ? " critica" : ""}`;
    div.innerHTML = `
      <strong>${alerta.titulo}</strong>
      <p style="margin-top: 0.2rem; color: var(--color-texto-secundario);">${alerta.detalle}</p>
      <div class="item-alerta-pie">
        <span>${alerta.hora}</span>
        <button type="button" class="boton-frame" data-resolver-alerta="${alerta.id}">Atendida</button>
      </div>
    `;
    lista.appendChild(div);
  });

  lista.querySelectorAll<HTMLButtonElement>("[data-resolver-alerta]").forEach((btn) => {
    btn.addEventListener("click", () => {
      const id = Number(btn.dataset.resolverAlerta);
      alertasActivas = alertasActivas.filter((a) => a.id !== id);
      renderizarAlertas();
      notificarExito("Alerta marcada como atendida.");
    });
  });
}

function configurarFiltros(): void {
  const buscadorCitas = document.getElementById("buscador-citas") as HTMLInputElement | null;
  buscadorCitas?.addEventListener("input", () => {
    textoBusquedaCita = buscadorCitas.value.trim().toLowerCase();
    renderizarTablaCitas();
  });

  document.querySelectorAll<HTMLButtonElement>("[data-filtro-cita]").forEach((btn) => {
    btn.addEventListener("click", () => {
      filtroEstadoCita = btn.dataset.filtroCita ?? "Todas";
      document.querySelectorAll("[data-filtro-cita]").forEach((b) => b.classList.toggle("activo", b === btn));
      renderizarTablaCitas();
    });
  });

  const buscadorPacientes = document.getElementById("buscador-pacientes") as HTMLInputElement | null;
  buscadorPacientes?.addEventListener("input", () => {
    textoBusquedaPaciente = buscadorPacientes.value.trim().toLowerCase();
    renderizarTablaPacientes();
  });
}

function actualizarTodoElPanel(): void {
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

  renderizarAlertas();
  renderizarTablaCitas();
  renderizarTablaPacientes();
  renderizarTablaFacturas();
  renderizarTablaEsterilizacion();
  renderizarGraficasFinancieras(ingresosMesCop / 1000000, proyeccionMesCop / 1000000);
}

function renderizarTablaCitas(): void {
  const cuerpo = document.getElementById("tabla-citas-body");
  if (!cuerpo) return;

  cuerpo.innerHTML = "";
  citas.forEach((cita, idx) => {
    if (filtroEstadoCita !== "Todas" && cita.estado !== filtroEstadoCita) return;
    if (
      textoBusquedaCita &&
      !cita.paciente.toLowerCase().includes(textoBusquedaCita) &&
      !cita.procedimiento.toLowerCase().includes(textoBusquedaCita)
    ) {
      return;
    }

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
        <button type="button" class="boton-frame" data-posponer-idx="${idx}">Posponer</button>
        <button type="button" class="boton-frame activo" data-cobrar-idx="${idx}">Cobrar + PDF</button>
        <button type="button" class="boton-frame" data-wa-accion="Cancelada" data-idx="${idx}">Rechazar</button>
      </td>
    `;
    cuerpo.appendChild(tr);
  });

  cuerpo.querySelectorAll<HTMLButtonElement>("[data-wa-accion]").forEach((btn) => {
    btn.addEventListener("click", () => {
      const idx = Number(btn.dataset.idx);
      const nuevoEstado = btn.dataset.waAccion as CitaPanel["estado"];
      if (nuevoEstado === "Cancelada" && citas[idx].estado !== "Cancelada") {
        proyeccionMesCop = Math.max(ingresosMesCop, proyeccionMesCop - citas[idx].valorConsulta);
        agregarAlertaOperativa("Cita cancelada por WhatsApp", `${citas[idx].paciente} libero el horario de ${citas[idx].fecha}.`, false);
        notificarAlerta(`Cita de ${citas[idx].paciente} cancelada y proyeccion ajustada.`);
      } else if (nuevoEstado === "Confirmada") {
        notificarExito(`Asistencia de ${citas[idx].paciente} confirmada.`);
      }
      citas[idx].estado = nuevoEstado;
      actualizarTodoElPanel();
    });
  });

  cuerpo.querySelectorAll<HTMLButtonElement>("[data-posponer-idx]").forEach((btn) => {
    btn.addEventListener("click", () => {
      const cita = citas[Number(btn.dataset.posponerIdx)];
      agregarAlertaOperativa("Solicitud para posponer cita", `${cita.paciente} solicito nuevo horario para ${cita.procedimiento}.`, true);
      notificarInfo(`Se creo alerta de reprogramacion para ${cita.paciente}.`);
    });
  });

  cuerpo.querySelectorAll<HTMLButtonElement>("[data-cobrar-idx]").forEach((btn) => {
    btn.addEventListener("click", () => {
      const cita = citas[Number(btn.dataset.cobrarIdx)];
      cita.estado = "Pagada";
      registrarFacturaYDescargar(cita.paciente, cita.procedimiento, cita.valorConsulta, "Tarjeta");
    });
  });
}

function renderizarTablaPacientes(): void {
  const cuerpo = document.getElementById("tabla-pacientes-body");
  if (!cuerpo) return;

  cuerpo.innerHTML = "";
  pacientes
    .filter(
      (p) =>
        !textoBusquedaPaciente ||
        p.nombre.toLowerCase().includes(textoBusquedaPaciente) ||
        p.documento.includes(textoBusquedaPaciente)
    )
    .forEach((p) => {
      const tieneAlerta = !p.alertaMedica.toLowerCase().includes("sin alergias");
      const tr = document.createElement("tr");
      tr.innerHTML = `
        <td><strong>${p.nombre}</strong></td>
        <td>${p.documento}</td>
        <td>${p.whatsapp}</td>
        <td><span class="insignia-estado ${tieneAlerta ? "estado-cancelada" : "estado-confirmada"}">${p.alertaMedica}</span></td>
        <td>${p.ultimoControl}</td>
      `;
      cuerpo.appendChild(tr);
    });
}

function renderizarTablaFacturas(): void {
  const cuerpo = document.getElementById("tabla-facturas-body");
  if (!cuerpo) return;

  cuerpo.innerHTML = "";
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
    cuerpo.appendChild(tr);
  });

  cuerpo.querySelectorAll<HTMLButtonElement>("[data-pdf-idx]").forEach((btn) => {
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
      notificarExito(`Factura ${fac.numero} descargada en PDF.`);
    });
  });
}

function renderizarTablaEsterilizacion(): void {
  const cuerpo = document.getElementById("tabla-esterilizacion-body");
  if (!cuerpo) return;

  cuerpo.innerHTML = "";
  ciclosEsterilizacion.forEach((ciclo) => {
    const tr = document.createElement("tr");
    tr.innerHTML = `
      <td><strong>${ciclo.lote}</strong></td>
      <td>${ciclo.equipo}</td>
      <td>${ciclo.temperatura}</td>
      <td>${ciclo.indicador}</td>
      <td>${ciclo.vencimiento}</td>
      <td><span class="insignia-estado ${ciclo.vigente ? "estado-confirmada" : "estado-pendiente"}">${ciclo.vigente ? "Vigente" : "Por vencer"}</span></td>
    `;
    cuerpo.appendChild(tr);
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
  actualizarTodoElPanel();

  descargarFacturaPdf({
    numero,
    fecha,
    paciente,
    procedimiento,
    metodoPago,
    montoPagado: monto,
    estado: "Pagada"
  });

  notificarExito(`Pago registrado y factura ${numero} descargada.`);
}

function configurarModales(): void {
  const vincular = (btnId: string, modalId: string): void => {
    const btn = document.getElementById(btnId);
    const modal = document.getElementById(modalId) as HTMLDialogElement | null;
    btn?.addEventListener("click", () => modal?.showModal());
  };

  vincular("btn-abrir-modal-paciente", "modal-paciente");
  vincular("btn-abrir-modal-paciente-2", "modal-paciente");
  vincular("btn-abrir-modal-cita", "modal-cita");
  vincular("btn-abrir-modal-cita-2", "modal-cita");
  vincular("btn-abrir-modal-pago", "modal-pago");
  vincular("btn-abrir-modal-esterilizacion", "modal-esterilizacion");

  document.querySelectorAll<HTMLButtonElement>("[data-cerrar-modal]").forEach((btn) => {
    btn.addEventListener("click", () => {
      const id = btn.dataset.cerrarModal;
      if (!id) return;
      (document.getElementById(id) as HTMLDialogElement | null)?.close();
    });
  });

  document.getElementById("form-modal-paciente")?.addEventListener("submit", (e) => {
    e.preventDefault();
    const nombre = (document.getElementById("pac-nombre") as HTMLInputElement).value.trim();
    const documento = (document.getElementById("pac-doc") as HTMLInputElement).value.trim();
    const whatsapp = (document.getElementById("pac-wa") as HTMLInputElement).value.trim();
    const alergias = (document.getElementById("pac-alergias") as HTMLInputElement).value.trim() || "Sin alergias registradas";

    pacientes.unshift({
      nombre,
      documento,
      whatsapp,
      alertaMedica: alergias,
      ultimoControl: new Date().toLocaleDateString("es-CO")
    });

    if (!alergias.toLowerCase().includes("sin alergias")) {
      agregarAlertaOperativa("Nueva alerta medica registrada", `${nombre}: ${alergias}.`, true);
    }

    actualizarTodoElPanel();
    notificarExito(`Paciente ${nombre} guardado en el directorio clinico.`);
    (document.getElementById("modal-paciente") as HTMLDialogElement).close();
  });

  document.getElementById("form-modal-cita")?.addEventListener("submit", (e) => {
    e.preventDefault();
    const paciente = (document.getElementById("cita-paciente") as HTMLInputElement).value.trim();
    const fecha = (document.getElementById("cita-fecha") as HTMLInputElement).value.replace("T", " ");
    const [procedimiento, valorTexto] = (document.getElementById("cita-proc") as HTMLSelectElement).value.split("|");
    const valorConsulta = Number(valorTexto || "0");

    citas.unshift({ paciente, procedimiento, valorConsulta, fecha, estado: "Programada" });
    proyeccionMesCop += valorConsulta;
    actualizarTodoElPanel();
    notificarExito(`Cita agendada para ${paciente}. Proyeccion actualizada.`);
    (document.getElementById("modal-cita") as HTMLDialogElement).close();
  });

  document.getElementById("form-modal-pago")?.addEventListener("submit", (e) => {
    e.preventDefault();
    const paciente = (document.getElementById("pago-paciente") as HTMLInputElement).value.trim();
    const procedimiento = (document.getElementById("pago-procedimiento") as HTMLInputElement).value.trim();
    const monto = Number((document.getElementById("pago-monto") as HTMLInputElement).value);
    const metodo = (document.getElementById("pago-metodo") as HTMLSelectElement).value;

    registrarFacturaYDescargar(paciente, procedimiento, monto, metodo);
    (document.getElementById("modal-pago") as HTMLDialogElement).close();
  });

  document.getElementById("form-modal-esterilizacion")?.addEventListener("submit", (e) => {
    e.preventDefault();
    const lote = (document.getElementById("est-lote") as HTMLInputElement).value.trim().toUpperCase();
    const equipo = (document.getElementById("est-equipo") as HTMLInputElement).value.trim();
    const vencimiento = (document.getElementById("est-vence") as HTMLInputElement).value;

    ciclosEsterilizacion.unshift({
      lote,
      equipo,
      temperatura: "134 C / 210 kPa",
      indicador: "Aprobado",
      vencimiento,
      vigente: true
    });

    actualizarTodoElPanel();
    notificarExito(`Ciclo de esterilizacion ${lote} certificado correctamente.`);
    (document.getElementById("modal-esterilizacion") as HTMLDialogElement).close();
  });
}
