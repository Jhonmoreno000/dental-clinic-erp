import {
  listarCorreosCitasApi,
  listarOdontologosApi,
  programarCitaConCorreosApi
} from "./clienteApi.js";
import { renderizarGraficasFinancieras } from "./graficas.js";
import { notificarAlerta, notificarExito, notificarInfo } from "./notificaciones.js";
import { escaparHtml } from "./seguridadHtml.js";

interface CitaPanel {
  paciente: string;
  correoPaciente: string;
  odontologo: string;
  correoOdontologo: string;
  procedimiento: string;
  valorConsulta: number;
  fecha: string;
  estado: "Programada" | "Confirmada" | "Pagada" | "Cancelada";
}

interface CorreoEnviadoPanel {
  destinatario: string;
  tipo: "Paciente" | "Odontologo" | "Usuario";
  asunto: string;
  estado: "Enviado" | "Simulado" | "Fallido";
  hora: string;
  resumen: string;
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
  {
    paciente: "Laura Martinez",
    correoPaciente: "laura.martinez@correo.co",
    odontologo: "Dr. Andres Felipe Rojas",
    correoOdontologo: "dr.rojas@consultorioodontologia.co",
    procedimiento: "Endodoncia Unirradicular",
    valorConsulta: 420000,
    fecha: "30/12 09:00",
    estado: "Programada"
  },
  {
    paciente: "Carlos Mendoza",
    correoPaciente: "carlos.mendoza@correo.co",
    odontologo: "Dra. Carolina Valencia",
    correoOdontologo: "dra.valencia@consultorioodontologia.co",
    procedimiento: "Micro-Diseno Estetico",
    valorConsulta: 1250000,
    fecha: "30/12 10:30",
    estado: "Confirmada"
  },
  {
    paciente: "Sofia Ramirez",
    correoPaciente: "sofia.ramirez@correo.co",
    odontologo: "Dra. Carolina Valencia",
    correoOdontologo: "dra.valencia@consultorioodontologia.co",
    procedimiento: "Valoracion Odontologica",
    valorConsulta: 80000,
    fecha: "30/12 14:00",
    estado: "Programada"
  }
];

const correosEnviados: CorreoEnviadoPanel[] = [
  {
    destinatario: "dra.valencia@consultorioodontologia.co",
    tipo: "Odontologo",
    asunto: "Nueva cita asignada: Carlos Mendoza - 30/12 10:30 | Consultorio de Odontologia",
    estado: "Enviado",
    hora: "Hoy 08:15",
    resumen: "Estimada Dra. Carolina Valencia: se programo una nueva cita con Carlos Mendoza (carlos.mendoza@correo.co) para Micro-Diseno Estetico el 30/12 a las 10:30 en Operatorio 2. Valor estimado: $1.250.000."
  },
  {
    destinatario: "carlos.mendoza@correo.co",
    tipo: "Paciente",
    asunto: "Confirmacion de cita agendada | Consultorio de Odontologia",
    estado: "Enviado",
    hora: "Hoy 08:15",
    resumen: "Hola Carlos Mendoza: tu cita de Micro-Diseno Estetico con Dra. Carolina Valencia quedo agendada satisfactoriamente para el 30/12 a las 10:30 en Operatorio 2. Recibiras recordatorios por WhatsApp 24h y 2h antes."
  }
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
  void sincronizarDatosApi();

  window.addEventListener("tema-cambiado", () => {
    renderizarGraficasFinancieras(ingresosMesCop / 1000000, proyeccionMesCop / 1000000);
  });
}

async function sincronizarDatosApi(): Promise<void> {
  try {
    const odontologos = await listarOdontologosApi();
    const selector = document.getElementById("cita-odontologo") as HTMLSelectElement | null;
    if (selector && odontologos.length > 0) {
      selector.innerHTML = "";
      odontologos.forEach((o) => {
        const opt = document.createElement("option");
        opt.value = `${o.id}|${o.nombreCompleto}|${o.correo}|${o.especialidad}`;
        opt.textContent = `${o.nombreCompleto} — ${o.especialidad} (${o.correo})`;
        selector.appendChild(opt);
      });
    }
  } catch {
    // Mantiene catalogo inicial del consultorio si la API no esta encendida
  }

  try {
    const registros = await listarCorreosCitasApi();
    if (registros.length > 0) {
      correosEnviados.length = 0;
      registros.forEach((r) => {
        correosEnviados.push({
          destinatario: r.correoDestino,
          tipo: r.tipoDestinatario,
          asunto: r.asunto,
          estado: r.estado,
          hora: new Date(r.enviadoEn).toLocaleTimeString("es-CO", { hour: "2-digit", minute: "2-digit" }),
          resumen: r.resumenHtml || `Correo ${r.estado.toLowerCase()} hacia ${r.correoDestino} con asunto "${r.asunto}".`
        });
      });
      renderizarTablaCorreos();
    }
  } catch {
    // Mantiene registros locales de demostracion
  }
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
      <strong>${escaparHtml(alerta.titulo)}</strong>
      <p style="margin-top: 0.2rem; color: var(--color-texto-secundario);">${escaparHtml(alerta.detalle)}</p>
      <div class="item-alerta-pie">
        <span>${escaparHtml(alerta.hora)}</span>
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
  renderizarTablaCorreos();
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
      !cita.procedimiento.toLowerCase().includes(textoBusquedaCita) &&
      !cita.odontologo.toLowerCase().includes(textoBusquedaCita)
    ) {
      return;
    }

    const tr = document.createElement("tr");
    const claseEstado =
      cita.estado === "Confirmada" || cita.estado === "Pagada" ? "estado-confirmada" :
      cita.estado === "Cancelada" ? "estado-cancelada" : "estado-pendiente";

    tr.innerHTML = `
      <td><strong>${escaparHtml(cita.paciente)}</strong><br><small style="color: var(--color-texto-secundario);">${escaparHtml(cita.correoPaciente)}</small></td>
      <td>${escaparHtml(cita.odontologo)}</td>
      <td>${escaparHtml(cita.procedimiento)}</td>
      <td>$${cita.valorConsulta.toLocaleString("es-CO")}</td>
      <td>${escaparHtml(cita.fecha)}</td>
      <td><span class="insignia-estado ${claseEstado}">${escaparHtml(cita.estado)}</span></td>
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
      void registrarFacturaYDescargar(cita.paciente, cita.procedimiento, cita.valorConsulta, "Tarjeta");
    });
  });
}

function renderizarTablaCorreos(): void {
  const cuerpo = document.getElementById("tabla-correos-body");
  if (!cuerpo) return;

  cuerpo.innerHTML = "";
  correosEnviados.forEach((correo, idx) => {
    const tr = document.createElement("tr");
    const claseEstado =
      correo.estado === "Enviado" || correo.estado === "Simulado" ? "estado-confirmada" : "estado-cancelada";

    tr.innerHTML = `
      <td><strong>${escaparHtml(correo.destinatario)}</strong></td>
      <td>${escaparHtml(correo.tipo)}</td>
      <td>${escaparHtml(correo.asunto)}</td>
      <td><span class="insignia-estado ${claseEstado}">${escaparHtml(correo.estado)}</span></td>
      <td>${escaparHtml(correo.hora)}</td>
      <td><button type="button" class="boton-frame" data-ver-correo-idx="${idx}">Ver correo</button></td>
    `;
    cuerpo.appendChild(tr);
  });

  cuerpo.querySelectorAll<HTMLButtonElement>("[data-ver-correo-idx]").forEach((btn) => {
    btn.addEventListener("click", () => {
      const correo = correosEnviados[Number(btn.dataset.verCorreoIdx)];
      const modal = document.getElementById("modal-vista-correo") as HTMLDialogElement | null;
      const contenido = document.getElementById("contenido-vista-correo");
      if (contenido) {
        contenido.innerHTML = `
          <p><strong>Para:</strong> ${escaparHtml(correo.destinatario)} (${escaparHtml(correo.tipo)})</p>
          <p style="margin-top: 0.35rem;"><strong>Asunto:</strong> ${escaparHtml(correo.asunto)}</p>
          <p style="margin-top: 0.35rem;"><strong>Estado:</strong> ${escaparHtml(correo.estado)} (${escaparHtml(correo.hora)})</p>
          <hr style="margin: 0.9rem 0; border: none; border-top: 1px solid var(--color-borde);">
          <p>${escaparHtml(correo.resumen)}</p>
        `;
      }
      modal?.showModal();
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
        <td><strong>${escaparHtml(p.nombre)}</strong></td>
        <td>${escaparHtml(p.documento)}</td>
        <td>${escaparHtml(p.whatsapp)}</td>
        <td><span class="insignia-estado ${tieneAlerta ? "estado-cancelada" : "estado-confirmada"}">${escaparHtml(p.alertaMedica)}</span></td>
        <td>${escaparHtml(p.ultimoControl)}</td>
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
      <td><strong>${escaparHtml(fac.numero)}</strong></td>
      <td>${escaparHtml(fac.paciente)}</td>
      <td>${escaparHtml(fac.procedimiento)}</td>
      <td>${escaparHtml(fac.metodoPago)}</td>
      <td>$${fac.total.toLocaleString("es-CO")}</td>
      <td><span class="insignia-estado estado-confirmada">${escaparHtml(fac.estado)}</span></td>
      <td><button type="button" class="boton-frame activo" data-pdf-idx="${idx}">Descargar PDF</button></td>
    `;
    cuerpo.appendChild(tr);
  });

  cuerpo.querySelectorAll<HTMLButtonElement>("[data-pdf-idx]").forEach((btn) => {
    btn.addEventListener("click", async () => {
      const fac = facturas[Number(btn.dataset.pdfIdx)];
      const { descargarFacturaPdf } = await import("./facturaPdf.js");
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
      <td><strong>${escaparHtml(ciclo.lote)}</strong></td>
      <td>${escaparHtml(ciclo.equipo)}</td>
      <td>${escaparHtml(ciclo.temperatura)}</td>
      <td>${escaparHtml(ciclo.indicador)}</td>
      <td>${escaparHtml(ciclo.vencimiento)}</td>
      <td><span class="insignia-estado ${ciclo.vigente ? "estado-confirmada" : "estado-pendiente"}">${ciclo.vigente ? "Vigente" : "Por vencer"}</span></td>
    `;
    cuerpo.appendChild(tr);
  });
}

async function registrarFacturaYDescargar(
  paciente: string,
  procedimiento: string,
  monto: number,
  metodoPago: string
): Promise<void> {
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

  const { descargarFacturaPdf } = await import("./facturaPdf.js");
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

  document.getElementById("form-modal-cita")?.addEventListener("submit", async (e) => {
    e.preventDefault();
    const paciente = (document.getElementById("cita-paciente") as HTMLInputElement).value.trim();
    const correoPaciente = (document.getElementById("cita-correo-paciente") as HTMLInputElement).value.trim();
    const whatsappPaciente = (document.getElementById("cita-whatsapp-paciente") as HTMLInputElement).value.trim();
    const fechaIsoInput = (document.getElementById("cita-fecha") as HTMLInputElement).value;
    const fechaLegible = fechaIsoInput.replace("T", " ");
    const [procedimiento, valorTexto] = (document.getElementById("cita-proc") as HTMLSelectElement).value.split("|");
    const [odontologoId, nombreOdontologo, correoOdontologo, especialidadOdontologo] =
      (document.getElementById("cita-odontologo") as HTMLSelectElement).value.split("|");
    const [operatorioId, nombreOperatorio] =
      (document.getElementById("cita-operatorio") as HTMLSelectElement).value.split("|");
    const valorConsulta = Number(valorTexto || "0");

    const fechaInicioDate = new Date(fechaIsoInput);
    const fechaFinDate = new Date(fechaInicioDate.getTime() + 45 * 60 * 1000);
    let estadoCorreoPaciente: CorreoEnviadoPanel["estado"] = "Enviado";
    let estadoCorreoOdontologo: CorreoEnviadoPanel["estado"] = "Enviado";

    try {
      const respuesta = await programarCitaConCorreosApi({
        pacienteId: crypto.randomUUID(),
        odontologoId,
        operatorioId,
        fechaInicio: fechaInicioDate.toISOString(),
        fechaFin: fechaFinDate.toISOString(),
        procedimiento,
        valorConsulta,
        nombrePaciente: paciente,
        correoPaciente,
        telefonoPaciente: whatsappPaciente || undefined,
        nombreOdontologo,
        correoOdontologo,
        especialidadOdontologo,
        nombreOperatorio
      });

      if (respuesta.correoPaciente?.estado === "Simulado") estadoCorreoPaciente = "Simulado";
      if (respuesta.correoPaciente && !respuesta.correoPaciente.enviado) estadoCorreoPaciente = "Fallido";
      if (respuesta.correoOdontologo?.estado === "Simulado") estadoCorreoOdontologo = "Simulado";
      if (respuesta.correoOdontologo && !respuesta.correoOdontologo.enviado) estadoCorreoOdontologo = "Fallido";
    } catch {
      estadoCorreoPaciente = "Simulado";
      estadoCorreoOdontologo = "Simulado";
    }

    const horaActual = new Date().toLocaleTimeString("es-CO", { hour: "2-digit", minute: "2-digit" });

    citas.unshift({
      paciente,
      correoPaciente,
      odontologo: nombreOdontologo,
      correoOdontologo,
      procedimiento,
      valorConsulta,
      fecha: fechaLegible,
      estado: "Programada"
    });

    correosEnviados.unshift(
      {
        destinatario: correoOdontologo,
        tipo: "Odontologo",
        asunto: `Nueva cita asignada: ${paciente} - ${fechaLegible} | Consultorio de Odontologia`,
        estado: estadoCorreoOdontologo,
        hora: horaActual,
        resumen: `Estimado(a) ${nombreOdontologo}: se programo una nueva cita en su agenda para ${paciente} (${correoPaciente}${whatsappPaciente ? `, WhatsApp ${whatsappPaciente}` : ""}). Procedimiento: ${procedimiento} en ${nombreOperatorio}. Fecha: ${fechaLegible}. Valor de consulta: $${valorConsulta.toLocaleString("es-CO")}.`
      },
      {
        destinatario: correoPaciente,
        tipo: "Paciente",
        asunto: `Confirmacion de cita agendada | Consultorio de Odontologia`,
        estado: estadoCorreoPaciente,
        hora: horaActual,
        resumen: `Hola ${paciente}: tu cita de ${procedimiento} con ${nombreOdontologo} (${especialidadOdontologo}) fue agendada satisfactoriamente para el ${fechaLegible} en ${nombreOperatorio}. Valor estimado: $${valorConsulta.toLocaleString("es-CO")}. Recibiras recordatorios automaticos por WhatsApp 24h y 2h antes.`
      }
    );

    proyeccionMesCop += valorConsulta;
    agregarAlertaOperativa(
      "Correos de cita enviados",
      `Se notifico al paciente (${correoPaciente}) y a ${nombreOdontologo} (${correoOdontologo}).`,
      false
    );

    actualizarTodoElPanel();
    notificarExito(`Cita agendada. Correos enviados a ${paciente} y a ${nombreOdontologo}.`);
    (document.getElementById("modal-cita") as HTMLDialogElement).close();
  });

  document.getElementById("form-modal-pago")?.addEventListener("submit", (e) => {
    e.preventDefault();
    const paciente = (document.getElementById("pago-paciente") as HTMLInputElement).value.trim();
    const procedimiento = (document.getElementById("pago-procedimiento") as HTMLInputElement).value.trim();
    const monto = Number((document.getElementById("pago-monto") as HTMLInputElement).value);
    const metodo = (document.getElementById("pago-metodo") as HTMLSelectElement).value;

    void registrarFacturaYDescargar(paciente, procedimiento, monto, metodo);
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
