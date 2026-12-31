import {
  cancelarCitaApi,
  cerrarSesionJwt,
  type CicloEsterilizacionApi,
  type CitaApiResumen,
  confirmarCitaApi,
  crearFacturaApi,
  type DesafioHumanoApi,
  type FacturaApiResumen,
  type InfoOdontologoApi,
  listarCitasApi,
  listarCorreosCitasApi,
  listarEsterilizacionApi,
  listarFacturasApi,
  listarOdontologosApi,
  listarOperatoriosApi,
  listarPacientesApi,
  listarProcedimientosApi,
  obtenerAlertasSeguimiento,
  obtenerDesafioHumanoApi,
  obtenerPerfilApi,
  obtenerResumenPanelApi,
  obtenerSesionJwt,
  type OperatorioCatalogoApi,
  type PacienteApiResumen,
  type PerfilUsuarioApi,
  type ProcedimientoCatalogoApi,
  programarCitaConCorreosApi,
  type RegistroCorreoApi,
  registrarEsterilizacionApi,
  registrarInasistenciaCitaApi,
  registrarPacienteApi,
  renovarCicloEsterilizacionApi,
  reprogramarCitaApi,
  reservarCitaPacienteApi,
  resolverAlertaApi,
  resolverTodasAlertasApi,
  type RespuestaAlertas,
  type ResumenPanelApi,
  solicitarVerificacionCitaApi
} from "./clienteApi.js";
import { renderizarGraficasFinancieras } from "./graficas.js";
import { renderizarIconos } from "./iconos.js";
import { notificarAlerta, notificarExito, notificarInfo } from "./notificaciones.js";
import { actualizarPacientesOdontograma, cargarOdontogramaPaciente } from "./odontograma.js";
import { escaparHtml } from "./seguridadHtml.js";
import {
  descargarCsv,
  formatearFechaCorta,
  formatearFechaHora,
  formatearMonedaCop
} from "./utilidades.js";

interface SolicitudConfirmacion {
  titulo: string;
  mensaje: string;
  textoConfirmar: string;
  alConfirmar: () => void | Promise<void>;
}

interface ComandoPaleta {
  titulo: string;
  grupo: string;
  icono: string;
  ejecutar: () => void;
}

const VISTAS_VALIDAS = new Set([
  "vista-resumen",
  "vista-citas",
  "vista-pacientes",
  "vista-finanzas",
  "vista-inventario",
  "vista-odontograma"
]);

let perfilActual: PerfilUsuarioApi | null = null;
let resumenActual: ResumenPanelApi | null = null;
let citas: CitaApiResumen[] = [];
let correos: RegistroCorreoApi[] = [];
let pacientes: PacienteApiResumen[] = [];
let facturas: FacturaApiResumen[] = [];
let ciclos: CicloEsterilizacionApi[] = [];
let odontologos: InfoOdontologoApi[] = [];
let operatorios: OperatorioCatalogoApi[] = [];
let procedimientos: ProcedimientoCatalogoApi[] = [];
let alertas: RespuestaAlertas = { citasSinConfirmar: [], alertasActivas: [], notificacionesPendientes: 0 };

let filtroEstadoCita = "Todas";
let filtroOdontologoCita = "Todos";
let textoBusquedaCita = "";
let textoBusquedaPaciente = "";
let soloAlertasMedicas = false;
let filtroMetodoPago = "Todos";
let textoBusquedaFactura = "";
let citaReprogramarId = "";
let desafioCitaActual: DesafioHumanoApi | null = null;
let verificacionCitaPendiente: {
  verificacionId: string;
  documentoIdentidad: string;
  telefonoWhatsapp: string;
  odontologoId: string;
  operatorioId: string;
  fechaInicio: string;
  fechaFin: string;
  procedimiento: string;
  valorConsulta: number;
} | null = null;
let accionConfirmarPendiente: (() => void | Promise<void>) | null = null;
let comandosFiltrados: ComandoPaleta[] = [];
let indiceComandoActivo = 0;

function esRolPaciente(): boolean {
  return (perfilActual?.rol ?? "").toUpperCase() === "PACIENTE";
}

function abrirModal(id: string): void {
  (document.getElementById(id) as HTMLDialogElement | null)?.showModal();
}

function cerrarModal(id: string): void {
  (document.getElementById(id) as HTMLDialogElement | null)?.close();
}

function solicitarConfirmacion(opts: SolicitudConfirmacion): void {
  const titulo = document.getElementById("titulo-modal-confirmar");
  const mensaje = document.getElementById("mensaje-modal-confirmar");
  const btn = document.getElementById("btn-confirmar-accion");
  if (titulo) titulo.textContent = opts.titulo;
  if (mensaje) mensaje.textContent = opts.mensaje;
  if (btn) btn.textContent = opts.textoConfirmar;
  accionConfirmarPendiente = opts.alConfirmar;
  abrirModal("modal-confirmar");
}

function cerrarSidebarMovil(): void {
  document.getElementById("barra-lateral-panel")?.classList.remove("abierta");
  document.getElementById("overlay-sidebar")?.classList.remove("abierto");
  document.getElementById("boton-sidebar-movil")?.setAttribute("aria-expanded", "false");
}

function activarVista(destino: string, actualizarHash = true): void {
  if (!VISTAS_VALIDAS.has(destino)) return;

  document.querySelectorAll<HTMLButtonElement>(".nav-lateral-btn, .nav-inferior-btn").forEach((b) => {
    const activo = b.dataset.vista === destino;
    b.classList.toggle("activo", activo);
    b.setAttribute("aria-current", activo ? "page" : "false");
  });

  document.querySelectorAll<HTMLElement>(".vista-panel").forEach((v) => {
    v.classList.toggle("activa", v.id === destino);
  });

  cerrarSidebarMovil();
  if (actualizarHash) window.history.replaceState(null, "", `#${destino}`);

  if ((destino === "vista-resumen" || destino === "vista-finanzas") && resumenActual) {
    renderizarGraficasDesdeResumen(resumenActual);
  }
}

function actualizarPildoraConexion(estado: "conectada" | "desconectada" | "cargando", texto: string): void {
  const pill = document.getElementById("estado-conexion-api");
  if (!pill) return;
  pill.classList.toggle("conectada", estado === "conectada");
  pill.classList.toggle("desconectada", estado === "desconectada");
  const icono = estado === "conectada" ? "wifi" : "wifi-off";
  pill.innerHTML = `<i data-lucide="${icono}" class="icono-sm" aria-hidden="true"></i><span>${escaparHtml(texto)}</span>`;
  renderizarIconos();
}

function renderizarGraficasDesdeResumen(r: ResumenPanelApi): void {
  renderizarGraficasFinancieras({
    serieEtiquetas: r.serie.etiquetas,
    serieIngresos: r.serie.ingresos,
    serieProyeccion: r.serie.proyeccion,
    distribucionLabels: r.distribucionEspecialidades.labels,
    distribucionValores: r.distribucionEspecialidades.valores
  });
}

function aplicarPermisosRol(): void {
  const paciente = esRolPaciente();
  document.querySelectorAll<HTMLElement>("[data-solo-staff]").forEach((el) => {
    el.style.display = paciente ? "none" : "";
  });
  document.querySelectorAll<HTMLElement>("[data-solo-paciente]").forEach((el) => {
    el.style.display = paciente ? "" : "none";
  });
}

export async function inicializarPanelOperativo(): Promise<void> {
  if (!document.getElementById("vista-resumen")) return;

  // Guardia estricta de autenticación real: sin JWT válido se redirige a login.
  const sesion = obtenerSesionJwt();
  if (!sesion?.tokenJwt) {
    window.location.replace("login.html?siguiente=panel.html");
    return;
  }

  configurarNavegacion();
  configurarCentroNotificaciones();
  configurarFiltros();
  configurarModales();
  configurarExportacionesCsv();
  configurarPaletaComandos();

  try {
    perfilActual = await obtenerPerfilApi();
    const etiquetaRol = document.getElementById("etiqueta-rol-activo");
    if (etiquetaRol) {
      etiquetaRol.textContent = `${perfilActual.nombreCompleto} · ${perfilActual.rol}`;
    }
    aplicarPermisosRol();
    actualizarPildoraConexion("conectada", "API conectada");
  } catch (error) {
    const status = (error as Error & { status?: number }).status;
    if (status === 401 || status === 403) {
      cerrarSesionJwt();
      window.location.replace("login.html?expirada=1");
      return;
    }
    actualizarPildoraConexion("desconectada", "API sin conexión");
    const msg = error instanceof Error ? error.message : "No fue posible conectar con el servidor.";
    notificarAlerta(msg);
    const salida = document.getElementById("resultado-alertas");
    if (salida) {
      salida.textContent = `${msg} No fue posible sincronizar con el servicio clínico en este momento.`;
      salida.classList.add("error");
    }
    return;
  }

  await recargarTodoDesdeApi();

  const vistaInicial = window.location.hash.replace("#", "");
  if (VISTAS_VALIDAS.has(vistaInicial)) activarVista(vistaInicial, false);

  window.addEventListener("tema-cambiado", () => {
    if (resumenActual) renderizarGraficasDesdeResumen(resumenActual);
  });

  window.addEventListener("solicitar-confirmacion", (ev) => {
    const detalle = (ev as CustomEvent<SolicitudConfirmacion>).detail;
    if (typeof detalle?.alConfirmar === "function") solicitarConfirmacion(detalle);
  });
}

async function recargarTodoDesdeApi(): Promise<void> {
  const tareas: Promise<unknown>[] = [
    listarOdontologosApi().then((d) => { odontologos = d; }),
    listarOperatoriosApi().then((d) => { operatorios = d; }),
    listarProcedimientosApi().then((d) => { procedimientos = d; }),
    obtenerResumenPanelApi().then((d) => { resumenActual = d; }),
    listarCitasApi().then((d) => { citas = d; }),
    listarFacturasApi().then((d) => { facturas = d; }),
    listarCorreosCitasApi().then((d) => { correos = d; }),
    obtenerAlertasSeguimiento().then((d) => { alertas = d; })
  ];

  if (!esRolPaciente()) {
    tareas.push(
      listarPacientesApi().then((d) => { pacientes = d; }),
      listarEsterilizacionApi().then((d) => { ciclos = d; })
    );
  }

  const resultados = await Promise.allSettled(tareas);
  const fallos = resultados.filter((r) => r.status === "rejected");
  if (fallos.length > 0) {
    notificarInfo(`Algunos módulos no respondieron (${fallos.length}).`);
  }

  poblarSelectoresCatalogos();
  renderizarTodo();
}

function poblarSelectoresCatalogos(): void {
  const selOdo = ["cita-odontologo", "reprog-odontologo", "cpac-odontologo"];
  selOdo.forEach((id) => {
    const el = document.getElementById(id) as HTMLSelectElement | null;
    if (!el) return;
    el.innerHTML = "";
    odontologos.forEach((o) => {
      const opt = document.createElement("option");
      opt.value = `${o.id}|${o.nombreCompleto}|${o.correo}|${o.especialidad}`;
      opt.textContent = `${o.nombreCompleto} — ${o.especialidad}`;
      el.appendChild(opt);
    });
  });

  ["cita-operatorio", "cpac-operatorio"].forEach((id) => {
    const selOp = document.getElementById(id) as HTMLSelectElement | null;
    if (!selOp) return;
    selOp.innerHTML = "";
    operatorios.forEach((op) => {
      const opt = document.createElement("option");
      opt.value = `${op.id}|${op.nombre}`;
      opt.textContent = `${op.codigo} — ${op.nombre}`;
      selOp.appendChild(opt);
    });
  });

  ["cita-proc", "cpac-proc"].forEach((id) => {
    const selProc = document.getElementById(id) as HTMLSelectElement | null;
    if (!selProc) return;
    selProc.innerHTML = "";
    procedimientos.forEach((p) => {
      const opt = document.createElement("option");
      opt.value = `${p.nombre}|${p.tarifaBase}|${p.duracionBaseMin}`;
      opt.textContent = `${p.nombre} (${formatearMonedaCop(p.tarifaBase)})`;
      selProc.appendChild(opt);
    });
  });

  const selPacientes = ["cita-paciente-id", "pago-paciente-id"];
  selPacientes.forEach((id) => {
    const el = document.getElementById(id) as HTMLSelectElement | null;
    if (!el) return;
    el.innerHTML = "";
    if (pacientes.length === 0) {
      const opt = document.createElement("option");
      opt.value = "";
      opt.textContent = "Registra un paciente primero";
      el.appendChild(opt);
      return;
    }
    pacientes.forEach((p) => {
      const opt = document.createElement("option");
      opt.value = p.id;
      opt.textContent = `${p.nombreCompleto} (${p.documentoIdentidad})`;
      el.appendChild(opt);
    });
  });

  const filtroOdo = document.getElementById("filtro-odontologo-citas") as HTMLSelectElement | null;
  if (filtroOdo) {
    const prev = filtroOdo.value || "Todos";
    filtroOdo.innerHTML = `<option value="Todos">Todos los odontólogos</option>`;
    odontologos.forEach((o) => {
      const opt = document.createElement("option");
      opt.value = o.nombreCompleto;
      opt.textContent = o.nombreCompleto;
      if (o.nombreCompleto === prev) opt.selected = true;
      filtroOdo.appendChild(opt);
    });
  }

  actualizarPacientesOdontograma(pacientes);
}

function renderizarTodo(): void {
  if (resumenActual) {
    const r = resumenActual;
    const set = (id: string, val: string): void => {
      const el = document.getElementById(id);
      if (el) el.textContent = val;
    };
    set("kpi-ingresos", formatearMonedaCop(r.ingresosMesCop));
    set("kpi-proyeccion", formatearMonedaCop(r.proyeccionMesCop));
    set("kpi-confirmacion", `${r.tasaConfirmacion}%`);
    set("kpi-alertas-activas", String(r.alertasActivas));
    set("finanzas-total-mes", formatearMonedaCop(r.ingresosMesCop));
    set("finanzas-count-facturas", String(r.facturasEmitidas));
    set("finanzas-ticket-promedio", formatearMonedaCop(r.ticketPromedioCop));
    set("badge-nav-citas", String(r.totalCitasPendientes));
    set("badge-nav-pacientes", String(r.totalPacientes));
    set("badge-nav-facturas", String(r.facturasEmitidas));
    set("badge-nav-esterilizacion", String(r.lotesPorVencer));

    const anilloMeta = document.getElementById("anillo-meta");
    if (anilloMeta) {
      anilloMeta.setAttribute("data-etiqueta", `${r.porcentajeMeta}%`);
      anilloMeta.style.setProperty("--progreso-anillo", `${r.porcentajeMeta}%`);
    }
    const anilloWa = document.getElementById("anillo-whatsapp");
    if (anilloWa) {
      anilloWa.setAttribute("data-etiqueta", `${r.tasaConfirmacion}%`);
      anilloWa.style.setProperty("--progreso-anillo", `${r.tasaConfirmacion}%`);
    }

    renderizarProximasCitas(r.proximasCitas);
    renderizarGraficasDesdeResumen(r);
  }

  const vigentes = ciclos.filter((c) => c.vigente).length;
  const estVig = document.getElementById("est-count-vigentes");
  const estVen = document.getElementById("est-count-vencer");
  if (estVig) estVig.textContent = String(vigentes);
  if (estVen) estVen.textContent = String(ciclos.length - vigentes);

  renderizarAlertas();
  renderizarTablaCitas();
  renderizarTablaCorreos();
  renderizarTablaPacientes();
  renderizarTablaFacturas();
  renderizarTablaEsterilizacion();
  renderizarIconos();
}

function renderizarProximasCitas(lista: ResumenPanelApi["proximasCitas"]): void {
  const cont = document.getElementById("lista-proximas-citas");
  if (!cont) return;
  if (lista.length === 0) {
    cont.innerHTML = `<p class="celda-subtexto">No hay citas pendientes programadas.</p>`;
    return;
  }
  cont.innerHTML = "";
  lista.forEach((c) => {
    const div = document.createElement("div");
    div.className = "item-agenda-rapida";
    const clase = c.estado === "Confirmada" ? "estado-confirmada" : "estado-pendiente";
    div.innerHTML = `
      <div class="item-agenda-rapida-sup">
        <strong>${escaparHtml(c.nombrePaciente ?? "Paciente")}</strong>
        <span class="insignia-estado ${clase}">${escaparHtml(c.estado)}</span>
      </div>
      <span class="celda-subtexto">${escaparHtml(c.procedimiento)}</span>
      <div class="item-agenda-rapida-sup">
        <span class="celda-subtexto">${escaparHtml(formatearFechaHora(c.fechaInicio))}</span>
        <strong class="valor-moneda" style="font-size: 0.85rem;">${formatearMonedaCop(c.valorConsulta)}</strong>
      </div>
    `;
    cont.appendChild(div);
  });
}

function renderizarAlertas(): void {
  const lista = document.getElementById("lista-alertas-panel");
  const contador = document.getElementById("contador-alertas");
  const activas = alertas.alertasActivas ?? [];

  if (contador) {
    contador.textContent = String(activas.length);
    contador.style.display = activas.length > 0 ? "grid" : "none";
  }
  if (!lista) return;

  if (activas.length === 0) {
    lista.innerHTML = `<p class="celda-subtexto" style="padding: 0.6rem 0;">Sin alertas activas en este momento.</p>`;
    return;
  }

  lista.innerHTML = "";
  activas.forEach((a) => {
    const critica = a.severidad === "Alta" || a.severidad === "Critica";
    const div = document.createElement("div");
    div.className = `item-alerta${critica ? " critica" : ""}`;
    div.innerHTML = `
      <strong>${escaparHtml(a.titulo)}</strong>
      <p style="margin-top: 0.2rem; color: var(--color-texto-secundario);">${escaparHtml(a.descripcion)}</p>
      <div class="item-alerta-pie">
        <span>${escaparHtml(formatearFechaHora(a.creadaEn))}</span>
        <button type="button" class="boton-frame" data-resolver-alerta="${escaparHtml(a.id)}">Atendida</button>
      </div>
    `;
    lista.appendChild(div);
  });

  lista.querySelectorAll<HTMLButtonElement>("[data-resolver-alerta]").forEach((btn) => {
    btn.addEventListener("click", async () => {
      const id = btn.dataset.resolverAlerta;
      if (!id) return;
      try {
        await resolverAlertaApi(id);
        await recargarTodoDesdeApi();
        notificarExito("Alerta marcada como atendida.");
      } catch (error) {
        notificarAlerta(error instanceof Error ? error.message : "Error al resolver la alerta.");
      }
    });
  });
}

function obtenerCitasFiltradas(): CitaApiResumen[] {
  return citas.filter((c) => {
    if (filtroEstadoCita !== "Todas" && c.estado !== filtroEstadoCita) return false;
    if (filtroOdontologoCita !== "Todos" && c.nombreOdontologo !== filtroOdontologoCita) return false;
    if (
      textoBusquedaCita &&
      !(c.nombrePaciente ?? "").toLowerCase().includes(textoBusquedaCita) &&
      !c.procedimiento.toLowerCase().includes(textoBusquedaCita) &&
      !(c.nombreOdontologo ?? "").toLowerCase().includes(textoBusquedaCita)
    ) {
      return false;
    }
    return true;
  });
}

function renderizarTablaCitas(): void {
  const cuerpo = document.getElementById("tabla-citas-body");
  if (!cuerpo) return;

  const filtradas = obtenerCitasFiltradas();
  cuerpo.innerHTML = "";

  if (filtradas.length === 0) {
    cuerpo.innerHTML = `<tr><td colspan="7" class="estado-vacio"><p>No hay citas registradas que coincidan con el filtro.</p></td></tr>`;
    return;
  }

  filtradas.forEach((c) => {
    const tr = document.createElement("tr");
    const clase =
      c.estado === "Confirmada" || c.estado === "Completada"
        ? "estado-confirmada"
        : c.estado === "Cancelada" || c.estado === "Inasistencia"
          ? "estado-cancelada"
          : "estado-pendiente";

    const insigniaVerificada = c.verificadaHumano
      ? `<span class="etiqueta-verificada"><i data-lucide="shield-check" class="icono-sm" aria-hidden="true"></i>Identidad verificada</span>`
      : "";
    const notaPlazo = c.estado === "Programada" && c.confirmarAntesDe
      ? `<span class="celda-subtexto">Confirmar antes de: ${escaparHtml(formatearFechaHora(c.confirmarAntesDe))}</span>`
      : "";
    const puedeInasistencia = !esRolPaciente() && (c.estado === "Programada" || c.estado === "Confirmada" || c.estado === "EnSala");

    tr.innerHTML = `
      <td data-label="Paciente"><strong>${escaparHtml(c.nombrePaciente ?? "Paciente")}</strong><span class="celda-subtexto">${escaparHtml(c.correoPaciente ?? "")}</span>${insigniaVerificada}</td>
      <td data-label="Odontólogo">${escaparHtml(c.nombreOdontologo ?? "")}</td>
      <td data-label="Procedimiento">${escaparHtml(c.procedimiento)}<span class="celda-subtexto">${escaparHtml(c.operatorio)}</span></td>
      <td data-label="Valor" class="valor-moneda">${formatearMonedaCop(c.valorConsulta)}</td>
      <td data-label="Fecha / Hora" class="valor-moneda">${escaparHtml(formatearFechaHora(c.fechaInicio))}${notaPlazo}</td>
      <td data-label="Estado"><span class="insignia-estado ${clase}">${escaparHtml(c.estado)}</span></td>
      <td data-label="Acciones" class="acciones-celda">
        <div class="acciones-celda-grupo">
          ${
            !esRolPaciente()
              ? `<button type="button" class="boton boton-primario boton-sm" data-cobrar-id="${escaparHtml(c.id)}">Cobrar</button>`
              : ""
          }
          <button type="button" class="boton boton-secundario boton-icono-sm" data-confirmar-id="${escaparHtml(c.id)}" title="Confirmar" aria-label="Confirmar cita">
            <i data-lucide="check" class="icono-sm" aria-hidden="true"></i>
          </button>
          <button type="button" class="boton boton-secundario boton-icono-sm" data-reprogramar-id="${escaparHtml(c.id)}" title="Reprogramar" aria-label="Reprogramar cita">
            <i data-lucide="calendar-clock" class="icono-sm" aria-hidden="true"></i>
          </button>
          ${
            puedeInasistencia
              ? `<button type="button" class="boton boton-secundario boton-icono-sm" data-inasistencia-id="${escaparHtml(c.id)}" title="Marcar inasistencia" aria-label="Marcar inasistencia">
                  <i data-lucide="user-x" class="icono-sm" aria-hidden="true"></i>
                </button>`
              : ""
          }
          <button type="button" class="boton boton-secundario boton-icono-sm" data-cancelar-id="${escaparHtml(c.id)}" title="Cancelar" aria-label="Cancelar cita">
            <i data-lucide="ban" class="icono-sm" aria-hidden="true"></i>
          </button>
        </div>
      </td>
    `;
    cuerpo.appendChild(tr);
  });

  cuerpo.querySelectorAll<HTMLButtonElement>("[data-confirmar-id]").forEach((btn) => {
    btn.addEventListener("click", async () => {
      try {
        await confirmarCitaApi(btn.dataset.confirmarId!);
        await recargarTodoDesdeApi();
        notificarExito("Asistencia confirmada.");
      } catch (e) {
        notificarAlerta(e instanceof Error ? e.message : "No fue posible confirmar la cita.");
      }
    });
  });

  cuerpo.querySelectorAll<HTMLButtonElement>("[data-reprogramar-id]").forEach((btn) => {
    btn.addEventListener("click", () => {
      const cita = citas.find((x) => x.id === btn.dataset.reprogramarId);
      if (!cita) return;
      citaReprogramarId = cita.id;
      const lbl = document.getElementById("reprog-paciente-label");
      const input = document.getElementById("reprog-fecha") as HTMLInputElement | null;
      if (lbl) lbl.textContent = `${cita.nombrePaciente ?? "Paciente"} — ${cita.procedimiento}`;
      if (input) input.value = new Date(cita.fechaInicio).toISOString().slice(0, 16);
      abrirModal("modal-reprogramar");
    });
  });

  cuerpo.querySelectorAll<HTMLButtonElement>("[data-cobrar-id]").forEach((btn) => {
    btn.addEventListener("click", () => {
      const cita = citas.find((x) => x.id === btn.dataset.cobrarId);
      if (!cita) return;
      const selPac = document.getElementById("pago-paciente-id") as HTMLSelectElement | null;
      const procInput = document.getElementById("pago-procedimiento") as HTMLInputElement | null;
      const montoInput = document.getElementById("pago-monto") as HTMLInputElement | null;
      if (selPac) selPac.value = cita.pacienteId;
      if (procInput) procInput.value = cita.procedimiento;
      if (montoInput) montoInput.value = String(cita.valorConsulta);
      abrirModal("modal-pago");
    });
  });

  cuerpo.querySelectorAll<HTMLButtonElement>("[data-inasistencia-id]").forEach((btn) => {
    btn.addEventListener("click", () => {
      const cita = citas.find((x) => x.id === btn.dataset.inasistenciaId);
      if (!cita) return;
      solicitarConfirmacion({
        titulo: "Registrar inasistencia",
        mensaje: `¿Confirmas que ${cita.nombrePaciente ?? "el paciente"} no asistió a la cita del ${formatearFechaHora(cita.fechaInicio)}? Al acumular 2 inasistencias se aplicará bloqueo preventivo.`,
        textoConfirmar: "Marcar inasistencia",
        alConfirmar: async () => {
          try {
            await registrarInasistenciaCitaApi(cita.id, "Inasistencia registrada desde el panel clínico");
            await recargarTodoDesdeApi();
            notificarInfo("Inasistencia registrada en el historial del paciente.");
          } catch (e) {
            notificarAlerta(e instanceof Error ? e.message : "No fue posible registrar la inasistencia.");
          }
        }
      });
    });
  });

  cuerpo.querySelectorAll<HTMLButtonElement>("[data-cancelar-id]").forEach((btn) => {
    btn.addEventListener("click", () => {
      const cita = citas.find((x) => x.id === btn.dataset.cancelarId);
      if (!cita) return;
      solicitarConfirmacion({
        titulo: "Cancelar cita",
        mensaje: `¿Confirmas cancelar la cita de ${cita.nombrePaciente ?? "paciente"} (${formatearFechaHora(cita.fechaInicio)})?`,
        textoConfirmar: "Cancelar cita",
        alConfirmar: async () => {
          try {
            await cancelarCitaApi(cita.id, "Cancelada desde el panel clínico");
            await recargarTodoDesdeApi();
            notificarInfo("Cita cancelada y registrada en auditoría.");
          } catch (e) {
            notificarAlerta(e instanceof Error ? e.message : "No fue posible cancelar la cita.");
          }
        }
      });
    });
  });

  renderizarIconos();
}

function renderizarTablaCorreos(): void {
  const cuerpo = document.getElementById("tabla-correos-body");
  if (!cuerpo) return;
  cuerpo.innerHTML = "";
  if (correos.length === 0) {
    cuerpo.innerHTML = `<tr><td colspan="6" class="estado-vacio"><p>Sin registros de correo todavía.</p></td></tr>`;
    return;
  }

  correos.forEach((r, idx) => {
    const tr = document.createElement("tr");
    const clase = r.estado === "Enviado" ? "estado-confirmada" : r.estado === "Simulado" ? "estado-info" : "estado-cancelada";
    tr.innerHTML = `
      <td data-label="Destinatario"><strong>${escaparHtml(r.correoDestino)}</strong></td>
      <td data-label="Rol">${escaparHtml(r.tipoDestinatario)}</td>
      <td data-label="Asunto">${escaparHtml(r.asunto)}</td>
      <td data-label="Estado"><span class="insignia-estado ${clase}">${escaparHtml(r.estado)}</span></td>
      <td data-label="Enviado" class="valor-moneda">${escaparHtml(formatearFechaHora(r.enviadoEn))}</td>
      <td data-label="Detalle"><button type="button" class="boton-frame" data-ver-correo-idx="${idx}">Ver</button></td>
    `;
    cuerpo.appendChild(tr);
  });

  cuerpo.querySelectorAll<HTMLButtonElement>("[data-ver-correo-idx]").forEach((btn) => {
    btn.addEventListener("click", () => {
      const r = correos[Number(btn.dataset.verCorreoIdx)];
      const cont = document.getElementById("contenido-vista-correo");
      if (cont && r) {
        cont.innerHTML = `
          <p><strong>Para:</strong> ${escaparHtml(r.correoDestino)} (${escaparHtml(r.tipoDestinatario)})</p>
          <p style="margin-top: 0.4rem;"><strong>Asunto:</strong> ${escaparHtml(r.asunto)}</p>
          <p style="margin-top: 0.4rem;"><strong>Estado:</strong> ${escaparHtml(r.estado)} · ${escaparHtml(formatearFechaHora(r.enviadoEn))}</p>
          ${r.detalleError ? `<p style="margin-top: 0.6rem; color: var(--color-estado-peligro);"><strong>Error SMTP:</strong> ${escaparHtml(r.detalleError)}</p>` : ""}
        `;
      }
      abrirModal("modal-vista-correo");
    });
  });
}

function obtenerPacientesFiltrados(): PacienteApiResumen[] {
  return pacientes.filter((p) => {
    if (soloAlertasMedicas && !p.tieneAlertaRiesgo) return false;
    if (
      textoBusquedaPaciente &&
      !p.nombreCompleto.toLowerCase().includes(textoBusquedaPaciente) &&
      !p.documentoIdentidad.toLowerCase().includes(textoBusquedaPaciente)
    ) {
      return false;
    }
    return true;
  });
}

function abrirDrawerPaciente(id: string): void {
  const p = pacientes.find((x) => x.id === id);
  const cont = document.getElementById("drawer-paciente-contenido");
  if (!p || !cont) return;

  const citasPac = citas.filter((c) => c.pacienteId === p.id);
  const facsPac = facturas.filter((f) => f.pacienteId === p.id);
  const iniciales = p.nombreCompleto.split(/\s+/).map((s) => s[0]).slice(0, 2).join("").toUpperCase();
  const numWa = p.telefono.replace(/[^\d]/g, "");

  cont.innerHTML = `
    <div class="drawer-perfil-header">
      <div class="avatar-iniciales">${escaparHtml(iniciales)}</div>
      <div>
        <h3>${escaparHtml(p.nombreCompleto)}</h3>
        <span class="celda-subtexto mono">DOC ${escaparHtml(p.documentoIdentidad)}</span>
      </div>
    </div>
    <div class="drawer-item" style="border-left: 2px solid ${p.tieneAlertaRiesgo ? "var(--color-estado-peligro)" : "var(--color-estado-exito)"};">
      <strong>Alerta médica:</strong> ${escaparHtml(p.alertaMedica)}
    </div>
    <div class="drawer-acciones-grid">
      <button type="button" class="boton boton-primario boton-sm" id="drawer-btn-agendar">Agendar cita</button>
      <button type="button" class="boton boton-secundario boton-sm" id="drawer-btn-odontograma">Abrir odontograma</button>
      ${numWa ? `<a href="https://wa.me/${numWa}" target="_blank" rel="noopener noreferrer" class="boton boton-secundario boton-sm" style="grid-column: 1 / -1;">WhatsApp ${escaparHtml(p.telefono)}</a>` : ""}
    </div>
    <div class="drawer-seccion">
      <h3>Citas (${citasPac.length})</h3>
      <div class="drawer-lista">
        ${citasPac.length === 0 ? `<p class="celda-subtexto">Sin citas registradas.</p>` : citasPac.map((c) => `<div class="drawer-item"><strong>${escaparHtml(c.procedimiento)}</strong><span class="celda-subtexto">${escaparHtml(formatearFechaHora(c.fechaInicio))} · ${escaparHtml(c.estado)}</span></div>`).join("")}
      </div>
    </div>
    <div class="drawer-seccion">
      <h3>Facturas (${facsPac.length})</h3>
      <div class="drawer-lista">
        ${facsPac.length === 0 ? `<p class="celda-subtexto">Sin facturas emitidas.</p>` : facsPac.map((f) => `<div class="drawer-item" style="display:flex;justify-content:space-between;"><span><strong>${escaparHtml(f.numeroFactura)}</strong> · ${escaparHtml(f.procedimiento)}</span><span class="mono">${formatearMonedaCop(f.total)}</span></div>`).join("")}
      </div>
    </div>
  `;

  document.getElementById("drawer-btn-agendar")?.addEventListener("click", () => {
    cerrarModal("drawer-paciente");
    const sel = document.getElementById("cita-paciente-id") as HTMLSelectElement | null;
    if (sel) sel.value = p.id;
    abrirModal("modal-cita");
  });

  document.getElementById("drawer-btn-odontograma")?.addEventListener("click", () => {
    cerrarModal("drawer-paciente");
    const sel = document.getElementById("odontograma-paciente") as HTMLSelectElement | null;
    if (sel) sel.value = p.id;
    void cargarOdontogramaPaciente(p.id);
    activarVista("vista-odontograma");
  });

  abrirModal("drawer-paciente");
}

function renderizarTablaPacientes(): void {
  const cuerpo = document.getElementById("tabla-pacientes-body");
  if (!cuerpo) return;

  const filtrados = obtenerPacientesFiltrados();
  cuerpo.innerHTML = "";
  if (filtrados.length === 0) {
    cuerpo.innerHTML = `<tr><td colspan="6" class="estado-vacio"><p>No hay pacientes registrados todavía.</p></td></tr>`;
    return;
  }

  filtrados.forEach((p) => {
    const tr = document.createElement("tr");
    tr.innerHTML = `
      <td data-label="Paciente"><strong>${escaparHtml(p.nombreCompleto)}</strong><span class="celda-subtexto">${escaparHtml(p.correo)}</span></td>
      <td data-label="Documento" class="valor-moneda">${escaparHtml(p.documentoIdentidad)}</td>
      <td data-label="WhatsApp" class="valor-moneda">${escaparHtml(p.telefono)}</td>
      <td data-label="Alerta"><span class="insignia-estado ${p.tieneAlertaRiesgo ? "estado-cancelada" : "estado-confirmada"}">${escaparHtml(p.alertaMedica)}</span></td>
      <td data-label="Alta" class="valor-moneda">${escaparHtml(formatearFechaCorta(p.creadoEn))}</td>
      <td data-label="Expediente"><button type="button" class="boton boton-secundario boton-sm" data-ver-paciente="${escaparHtml(p.id)}">Ver ficha</button></td>
    `;
    cuerpo.appendChild(tr);
  });

  cuerpo.querySelectorAll<HTMLButtonElement>("[data-ver-paciente]").forEach((btn) => {
    btn.addEventListener("click", () => abrirDrawerPaciente(btn.dataset.verPaciente!));
  });
}

function obtenerFacturasFiltradas(): FacturaApiResumen[] {
  return facturas.filter((f) => {
    if (filtroMetodoPago !== "Todos" && f.metodoPago !== filtroMetodoPago) return false;
    if (
      textoBusquedaFactura &&
      !f.numeroFactura.toLowerCase().includes(textoBusquedaFactura) &&
      !f.paciente.toLowerCase().includes(textoBusquedaFactura) &&
      !f.procedimiento.toLowerCase().includes(textoBusquedaFactura)
    ) {
      return false;
    }
    return true;
  });
}

function renderizarTablaFacturas(): void {
  const cuerpo = document.getElementById("tabla-facturas-body");
  if (!cuerpo) return;

  const filtradas = obtenerFacturasFiltradas();
  cuerpo.innerHTML = "";
  if (filtradas.length === 0) {
    cuerpo.innerHTML = `<tr><td colspan="7" class="estado-vacio"><p>No hay facturas emitidas todavía.</p></td></tr>`;
    return;
  }

  filtradas.forEach((f) => {
    const tr = document.createElement("tr");
    tr.innerHTML = `
      <td data-label="Factura" class="mono"><strong>${escaparHtml(f.numeroFactura)}</strong></td>
      <td data-label="Paciente">${escaparHtml(f.paciente)}</td>
      <td data-label="Procedimiento">${escaparHtml(f.procedimiento)}</td>
      <td data-label="Método">${escaparHtml(f.metodoPago)}</td>
      <td data-label="Total" class="valor-moneda">${formatearMonedaCop(f.total)}</td>
      <td data-label="Estado"><span class="insignia-estado estado-confirmada">${escaparHtml(f.estado)}</span></td>
      <td data-label="PDF"><button type="button" class="boton-frame activo" data-pdf-id="${escaparHtml(f.id)}">Descargar PDF</button></td>
    `;
    cuerpo.appendChild(tr);
  });

  cuerpo.querySelectorAll<HTMLButtonElement>("[data-pdf-id]").forEach((btn) => {
    btn.addEventListener("click", async () => {
      const f = facturas.find((x) => x.id === btn.dataset.pdfId);
      if (!f) return;
      const { descargarFacturaPdf } = await import("./facturaPdf.js");
      descargarFacturaPdf({
        numero: f.numeroFactura,
        fecha: f.emitidaEn ? formatearFechaCorta(f.emitidaEn) : formatearFechaCorta(new Date().toISOString()),
        paciente: f.paciente,
        procedimiento: f.procedimiento,
        metodoPago: f.metodoPago,
        montoPagado: f.total,
        estado: f.estado
      });
      notificarExito(`Comprobante ${f.numeroFactura} descargado.`);
    });
  });
}

function renderizarTablaEsterilizacion(): void {
  const cuerpo = document.getElementById("tabla-esterilizacion-body");
  if (!cuerpo) return;

  cuerpo.innerHTML = "";
  if (ciclos.length === 0) {
    cuerpo.innerHTML = `<tr><td colspan="7" class="estado-vacio"><p>No hay ciclos de esterilización registrados.</p></td></tr>`;
    return;
  }

  ciclos.forEach((c) => {
    const tr = document.createElement("tr");
    tr.innerHTML = `
      <td data-label="Lote" class="mono"><strong>${escaparHtml(c.codigoLote)}</strong></td>
      <td data-label="Autoclave">${escaparHtml(c.codigoAutoclave)}</td>
      <td data-label="Parámetros" class="valor-moneda">${c.temperaturaC} °C / ${c.presionKpa} kPa</td>
      <td data-label="Biológico">${c.indicadorBiologicoOk ? "Aprobado" : "Fallido"}</td>
      <td data-label="Vence" class="valor-moneda">${escaparHtml(c.fechaExpiracion)}</td>
      <td data-label="Estado"><span class="insignia-estado ${c.vigente ? "estado-confirmada" : "estado-pendiente"}">${c.vigente ? "Vigente" : "Vencido"}</span></td>
      <td data-label="Acción">
        ${c.vigente ? `<span class="celda-subtexto">Certificado</span>` : `<button type="button" class="boton boton-primario boton-sm" data-renovar-id="${escaparHtml(c.id)}">Renovar</button>`}
      </td>
    `;
    cuerpo.appendChild(tr);
  });

  cuerpo.querySelectorAll<HTMLButtonElement>("[data-renovar-id]").forEach((btn) => {
    btn.addEventListener("click", async () => {
      try {
        await renovarCicloEsterilizacionApi(btn.dataset.renovarId!);
        await recargarTodoDesdeApi();
        notificarExito("Nuevo ciclo de re-esterilización certificado.");
      } catch (e) {
        notificarAlerta(e instanceof Error ? e.message : "No fue posible renovar el ciclo.");
      }
    });
  });
}

function configurarNavegacion(): void {
  const sidebar = document.getElementById("barra-lateral-panel");
  const overlay = document.getElementById("overlay-sidebar");
  const btnAbrir = document.getElementById("boton-sidebar-movil");

  document.querySelectorAll<HTMLButtonElement>("[data-vista]").forEach((btn) => {
    btn.addEventListener("click", () => {
      if (btn.dataset.vista) activarVista(btn.dataset.vista);
    });
  });

  btnAbrir?.addEventListener("click", () => {
    const abierta = sidebar?.classList.toggle("abierta") ?? false;
    overlay?.classList.toggle("abierto", abierta);
    btnAbrir.setAttribute("aria-expanded", String(abierta));
  });

  document.getElementById("btn-cerrar-sidebar")?.addEventListener("click", cerrarSidebarMovil);
  overlay?.addEventListener("click", cerrarSidebarMovil);

  document.getElementById("boton-cargar-alertas")?.addEventListener("click", async () => {
    await recargarTodoDesdeApi();
    notificarExito("Información clínica actualizada.");
  });

  document.getElementById("boton-cerrar-sesion")?.addEventListener("click", () => cerrarSesionJwt());
}

function configurarCentroNotificaciones(): void {
  const boton = document.getElementById("boton-campana-alertas");
  const panel = document.getElementById("panel-notificaciones");
  const cerrar = (): void => {
    panel?.classList.remove("abierto");
    boton?.setAttribute("aria-expanded", "false");
  };

  boton?.addEventListener("click", (ev) => {
    ev.stopPropagation();
    const abierto = panel?.classList.toggle("abierto") ?? false;
    boton.setAttribute("aria-expanded", String(abierto));
  });

  document.getElementById("btn-limpiar-alertas")?.addEventListener("click", async () => {
    try {
      await resolverTodasAlertasApi();
      await recargarTodoDesdeApi();
      notificarInfo("Todas las alertas marcadas como atendidas.");
    } catch (e) {
      notificarAlerta(e instanceof Error ? e.message : "Error al resolver alertas.");
    }
  });

  document.addEventListener("click", (ev) => {
    const objetivo = ev.target as Node;
    if (panel?.classList.contains("abierto") && !panel.contains(objetivo) && !boton?.contains(objetivo)) cerrar();
  });
}

function configurarFiltros(): void {
  document.getElementById("buscador-citas")?.addEventListener("input", (e) => {
    textoBusquedaCita = (e.target as HTMLInputElement).value.trim().toLowerCase();
    renderizarTablaCitas();
  });
  document.getElementById("filtro-odontologo-citas")?.addEventListener("change", (e) => {
    filtroOdontologoCita = (e.target as HTMLSelectElement).value;
    renderizarTablaCitas();
  });
  document.querySelectorAll<HTMLButtonElement>("[data-filtro-cita]").forEach((btn) => {
    btn.addEventListener("click", () => {
      filtroEstadoCita = btn.dataset.filtroCita ?? "Todas";
      document.querySelectorAll("[data-filtro-cita]").forEach((b) => b.classList.toggle("activo", b === btn));
      renderizarTablaCitas();
    });
  });
  document.getElementById("buscador-pacientes")?.addEventListener("input", (e) => {
    textoBusquedaPaciente = (e.target as HTMLInputElement).value.trim().toLowerCase();
    renderizarTablaPacientes();
  });
  document.getElementById("filtro-solo-alertas")?.addEventListener("change", (e) => {
    soloAlertasMedicas = (e.target as HTMLInputElement).checked;
    renderizarTablaPacientes();
  });
  document.getElementById("buscador-facturas")?.addEventListener("input", (e) => {
    textoBusquedaFactura = (e.target as HTMLInputElement).value.trim().toLowerCase();
    renderizarTablaFacturas();
  });
  document.getElementById("filtro-metodo-pago")?.addEventListener("change", (e) => {
    filtroMetodoPago = (e.target as HTMLSelectElement).value;
    renderizarTablaFacturas();
  });
}

function configurarExportacionesCsv(): void {
  document.getElementById("btn-exportar-citas-csv")?.addEventListener("click", () => {
    descargarCsv(
      "agenda-citas.csv",
      ["Paciente", "Correo", "Odontólogo", "Procedimiento", "Valor COP", "Fecha", "Estado"],
      obtenerCitasFiltradas().map((c) => [c.nombrePaciente ?? "", c.correoPaciente ?? "", c.nombreOdontologo ?? "", c.procedimiento, c.valorConsulta, c.fechaInicio, c.estado])
    );
  });
  document.getElementById("btn-exportar-pacientes-csv")?.addEventListener("click", () => {
    descargarCsv(
      "pacientes.csv",
      ["Paciente", "Documento", "Correo", "Teléfono", "Alerta", "Alta"],
      obtenerPacientesFiltrados().map((p) => [p.nombreCompleto, p.documentoIdentidad, p.correo, p.telefono, p.alertaMedica, p.creadoEn])
    );
  });
  document.getElementById("btn-exportar-facturas-csv")?.addEventListener("click", () => {
    descargarCsv(
      "facturas.csv",
      ["Factura", "Paciente", "Procedimiento", "Método", "Total COP", "Estado", "Fecha"],
      obtenerFacturasFiltradas().map((f) => [f.numeroFactura, f.paciente, f.procedimiento, f.metodoPago, f.total, f.estado, f.emitidaEn ?? ""])
    );
  });
}

function configurarPaletaComandos(): void {
  const input = document.getElementById("input-comandos") as HTMLInputElement | null;

  const construir = (): ComandoPaleta[] => [
    { titulo: "Resumen Ejecutivo", grupo: "Vista", icono: "layout-dashboard", ejecutar: () => activarVista("vista-resumen") },
    { titulo: "Agenda y WhatsApp", grupo: "Vista", icono: "calendar-clock", ejecutar: () => activarVista("vista-citas") },
    { titulo: "Pacientes e Historias", grupo: "Vista", icono: "users", ejecutar: () => activarVista("vista-pacientes") },
    { titulo: "Odontograma FDI", grupo: "Vista", icono: "smile", ejecutar: () => activarVista("vista-odontograma") },
    { titulo: "Finanzas y Facturas", grupo: "Vista", icono: "wallet", ejecutar: () => activarVista("vista-finanzas") },
    { titulo: "Esterilización", grupo: "Vista", icono: "shield-check", ejecutar: () => activarVista("vista-inventario") },
    { titulo: "Agendar cita", grupo: "Acción", icono: "calendar-plus", ejecutar: () => abrirModal("modal-cita") },
    ...pacientes.map((p) => ({
      titulo: `${p.nombreCompleto} — ${p.documentoIdentidad}`,
      grupo: "Paciente",
      icono: "user",
      ejecutar: () => {
        activarVista("vista-pacientes");
        abrirDrawerPaciente(p.id);
      }
    }))
  ];

  const renderizar = (q: string): void => {
    const lista = document.getElementById("lista-comandos");
    if (!lista) return;
    const term = q.trim().toLowerCase();
    comandosFiltrados = construir().filter((c) => !term || c.titulo.toLowerCase().includes(term) || c.grupo.toLowerCase().includes(term));
    if (indiceComandoActivo >= comandosFiltrados.length) indiceComandoActivo = 0;
    lista.innerHTML = "";
    comandosFiltrados.forEach((cmd, i) => {
      const btn = document.createElement("button");
      btn.type = "button";
      btn.className = `comando-item${i === indiceComandoActivo ? " seleccionado" : ""}`;
      btn.innerHTML = `<span class="comando-item-izq"><i data-lucide="${cmd.icono}" class="icono-lucide" aria-hidden="true"></i><span class="comando-item-texto">${escaparHtml(cmd.titulo)}</span></span><span class="comando-grupo">${escaparHtml(cmd.grupo)}</span>`;
      btn.addEventListener("click", () => {
        cerrarModal("modal-comandos");
        cmd.ejecutar();
      });
      lista.appendChild(btn);
    });
    renderizarIconos();
  };

  const abrir = (): void => {
    if (input) input.value = "";
    indiceComandoActivo = 0;
    renderizar("");
    abrirModal("modal-comandos");
    window.setTimeout(() => input?.focus(), 30);
  };

  document.getElementById("btn-abrir-paleta")?.addEventListener("click", abrir);
  document.addEventListener("keydown", (e) => {
    if ((e.ctrlKey || e.metaKey) && e.key.toLowerCase() === "k") {
      e.preventDefault();
      abrir();
    }
  });
  input?.addEventListener("input", () => {
    indiceComandoActivo = 0;
    renderizar(input.value);
  });
  input?.addEventListener("keydown", (e) => {
    if (comandosFiltrados.length === 0) return;
    if (e.key === "ArrowDown") {
      e.preventDefault();
      indiceComandoActivo = (indiceComandoActivo + 1) % comandosFiltrados.length;
      renderizar(input.value);
    } else if (e.key === "ArrowUp") {
      e.preventDefault();
      indiceComandoActivo = (indiceComandoActivo - 1 + comandosFiltrados.length) % comandosFiltrados.length;
      renderizar(input.value);
    } else if (e.key === "Enter") {
      e.preventDefault();
      cerrarModal("modal-comandos");
      comandosFiltrados[indiceComandoActivo]?.ejecutar();
    }
  });
}

function configurarModales(): void {
  const vincular = (btnId: string, modalId: string): void => {
    document.getElementById(btnId)?.addEventListener("click", () => abrirModal(modalId));
  };
  vincular("btn-abrir-modal-paciente", "modal-paciente");
  vincular("btn-abrir-modal-paciente-2", "modal-paciente");
  vincular("btn-abrir-modal-cita", "modal-cita");
  vincular("btn-abrir-modal-cita-2", "modal-cita");
  vincular("btn-abrir-modal-pago", "modal-pago");
  vincular("btn-abrir-modal-esterilizacion", "modal-esterilizacion");

  document.querySelectorAll<HTMLButtonElement>("[data-cerrar-modal]").forEach((btn) => {
    btn.addEventListener("click", () => { if (btn.dataset.cerrarModal) cerrarModal(btn.dataset.cerrarModal); });
  });
  document.querySelectorAll<HTMLDialogElement>("dialog.modal-clinico").forEach((d) => {
    d.addEventListener("click", (ev) => { if (ev.target === d) d.close(); });
  });
  document.getElementById("btn-confirmar-accion")?.addEventListener("click", () => {
    const fn = accionConfirmarPendiente;
    accionConfirmarPendiente = null;
    cerrarModal("modal-confirmar");
    void fn?.();
  });

  const formPac = document.getElementById("form-modal-paciente") as HTMLFormElement | null;
  formPac?.addEventListener("submit", async (e) => {
    e.preventDefault();
    try {
      await registrarPacienteApi({
        documentoIdentidad: (document.getElementById("pac-doc") as HTMLInputElement).value.trim(),
        nombres: (document.getElementById("pac-nombres") as HTMLInputElement).value.trim(),
        apellidos: (document.getElementById("pac-apellidos") as HTMLInputElement).value.trim(),
        fechaNacimiento: (document.getElementById("pac-nacimiento") as HTMLInputElement).value,
        sexoBiologico: (document.getElementById("pac-sexo") as HTMLSelectElement).value as "Femenino" | "Masculino" | "Intersexual" | "NoEspecificado",
        telefono: (document.getElementById("pac-wa") as HTMLInputElement).value.trim(),
        correo: (document.getElementById("pac-correo") as HTMLInputElement).value.trim() || null,
        alertaMedica: (document.getElementById("pac-alergias") as HTMLInputElement).value.trim() || null
      });
      formPac.reset();
      cerrarModal("modal-paciente");
      await recargarTodoDesdeApi();
      notificarExito("Paciente registrado correctamente.");
    } catch (err) {
      notificarAlerta(err instanceof Error ? err.message : "Error al guardar paciente.");
    }
  });

  const formCita = document.getElementById("form-modal-cita") as HTMLFormElement | null;
  formCita?.addEventListener("submit", async (e) => {
    e.preventDefault();
    const pacienteId = (document.getElementById("cita-paciente-id") as HTMLSelectElement).value;
    const pac = pacientes.find((x) => x.id === pacienteId);
    const fechaInicio = new Date((document.getElementById("cita-fecha") as HTMLInputElement).value);
    const [procedimiento, valorTexto, duracionTexto] = (document.getElementById("cita-proc") as HTMLSelectElement).value.split("|");
    const durMin = Number(duracionTexto || "45");
    const fechaFin = new Date(fechaInicio.getTime() + durMin * 60_000);
    const [odontologoId, nombreOdontologo, correoOdontologo, especialidadOdontologo] = (document.getElementById("cita-odontologo") as HTMLSelectElement).value.split("|");
    const [operatorioId, nombreOperatorio] = (document.getElementById("cita-operatorio") as HTMLSelectElement).value.split("|");

    try {
      await programarCitaConCorreosApi({
        pacienteId,
        odontologoId,
        operatorioId,
        fechaInicio: fechaInicio.toISOString(),
        fechaFin: fechaFin.toISOString(),
        procedimiento,
        valorConsulta: Number(valorTexto || "0"),
        nombrePaciente: pac?.nombreCompleto ?? "Paciente",
        correoPaciente: pac?.correo ?? "",
        telefonoPaciente: pac?.telefono || undefined,
        nombreOdontologo,
        correoOdontologo,
        especialidadOdontologo,
        nombreOperatorio
      });
      formCita.reset();
      cerrarModal("modal-cita");
      await recargarTodoDesdeApi();
      notificarExito("Cita agendada en la agenda clínica.");
    } catch (err) {
      notificarAlerta(err instanceof Error ? err.message : "Error al agendar la cita.");
    }
  });

  const formCitaPac1 = document.getElementById("form-cita-paciente-paso1") as HTMLFormElement | null;
  const formCitaPac2 = document.getElementById("form-cita-paciente-paso2") as HTMLFormElement | null;
  const msgCitaPac = document.getElementById("mensaje-cita-paciente");
  const pregCitaEl = document.getElementById("cpac-pregunta-desafio");
  const respCitaInput = document.getElementById("cpac-respuesta-desafio") as HTMLInputElement | null;

  const btnRefrescarCita = document.getElementById("btn-refrescar-desafio-cita");
  const cargarDesafioCita = async (reintento = false): Promise<void> => {
    if (pregCitaEl) pregCitaEl.textContent = "Cargando…";
    if (btnRefrescarCita) btnRefrescarCita.textContent = "Cambiar pregunta";
    if (respCitaInput) respCitaInput.value = "";
    try {
      desafioCitaActual = await obtenerDesafioHumanoApi("cita");
      if (pregCitaEl) pregCitaEl.textContent = desafioCitaActual.pregunta;
    } catch {
      if (!reintento) {
        window.setTimeout(() => { void cargarDesafioCita(true); }, 1200);
        return;
      }
      desafioCitaActual = null;
      if (pregCitaEl) pregCitaEl.textContent = "API clínica detenida (puerto 5094)";
      if (btnRefrescarCita) btnRefrescarCita.textContent = "Reintentar";
    }
  };

  const abrirModalCitaPaciente = (): void => {
    verificacionCitaPendiente = null;
    if (formCitaPac1) formCitaPac1.style.display = "block";
    if (formCitaPac2) formCitaPac2.style.display = "none";
    if (msgCitaPac) { msgCitaPac.textContent = ""; msgCitaPac.classList.remove("error"); }
    const waInput = document.getElementById("cpac-wa") as HTMLInputElement | null;
    if (waInput && !waInput.value && perfilActual?.telefonoWhatsapp) waInput.value = perfilActual.telefonoWhatsapp;
    void cargarDesafioCita();
    abrirModal("modal-cita-paciente");
  };

  document.getElementById("btn-abrir-modal-cita-paciente")?.addEventListener("click", abrirModalCitaPaciente);
  document.getElementById("btn-abrir-modal-cita-paciente-2")?.addEventListener("click", abrirModalCitaPaciente);
  document.getElementById("btn-refrescar-desafio-cita")?.addEventListener("click", () => { void cargarDesafioCita(); });

  formCitaPac1?.addEventListener("submit", async (e) => {
    e.preventDefault();
    if (!desafioCitaActual) {
      if (msgCitaPac) { msgCitaPac.classList.add("error"); msgCitaPac.textContent = "Recarga la pregunta de seguridad para continuar."; }
      await cargarDesafioCita();
      return;
    }

    const documentoIdentidad = (document.getElementById("cpac-doc") as HTMLInputElement).value.trim();
    const telefonoWhatsapp = (document.getElementById("cpac-wa") as HTMLInputElement).value.trim();
    const fechaInicio = new Date((document.getElementById("cpac-fecha") as HTMLInputElement).value);
    const [procedimiento, valorTexto, duracionTexto] = (document.getElementById("cpac-proc") as HTMLSelectElement).value.split("|");
    const durMin = Number(duracionTexto || "45");
    const fechaFin = new Date(fechaInicio.getTime() + durMin * 60_000);
    const [odontologoId] = (document.getElementById("cpac-odontologo") as HTMLSelectElement).value.split("|");
    const [operatorioId] = (document.getElementById("cpac-operatorio") as HTMLSelectElement).value.split("|");
    const respuestaDesafio = respCitaInput?.value.trim() ?? "";
    const campoTrampa = (document.getElementById("cpac-sitio-web") as HTMLInputElement | null)?.value ?? "";

    try {
      const resp = await solicitarVerificacionCitaApi({
        documentoIdentidad,
        telefonoWhatsapp,
        odontologoId,
        operatorioId,
        fechaInicio: fechaInicio.toISOString(),
        fechaFin: fechaFin.toISOString(),
        procedimiento,
        desafioId: desafioCitaActual.desafioId,
        desafioEmitidoEn: desafioCitaActual.emitidoEnUnix,
        desafioFirma: desafioCitaActual.firmaHmac,
        respuestaDesafio,
        campoTrampa
      });
      verificacionCitaPendiente = {
        verificacionId: resp.verificacionId,
        documentoIdentidad,
        telefonoWhatsapp,
        odontologoId,
        operatorioId,
        fechaInicio: fechaInicio.toISOString(),
        fechaFin: fechaFin.toISOString(),
        procedimiento,
        valorConsulta: Number(valorTexto || "0")
      };
      if (formCitaPac2) formCitaPac2.style.display = "block";
      if (msgCitaPac) {
        msgCitaPac.classList.remove("error");
        msgCitaPac.textContent = resp.mensaje;
      }
      notificarInfo("Revisa tu correo para obtener el código de 6 dígitos.");
    } catch (err) {
      const msg = err instanceof Error ? err.message : "No fue posible verificar tu solicitud.";
      if (msgCitaPac) { msgCitaPac.classList.add("error"); msgCitaPac.textContent = msg; }
      notificarAlerta(msg);
      await cargarDesafioCita();
    }
  });

  formCitaPac2?.addEventListener("submit", async (e) => {
    e.preventDefault();
    if (!verificacionCitaPendiente) return;
    const codigoOtp = (document.getElementById("cpac-codigo-otp") as HTMLInputElement).value.trim();
    const aceptaCompromisoAsistencia = (document.getElementById("cpac-compromiso") as HTMLInputElement).checked;

    try {
      await reservarCitaPacienteApi({
        ...verificacionCitaPendiente,
        codigoOtp,
        aceptaCompromisoAsistencia
      });
      formCitaPac1?.reset();
      formCitaPac2.reset();
      cerrarModal("modal-cita-paciente");
      await recargarTodoDesdeApi();
      notificarExito("Tu cita fue verificada y reservada correctamente.");
    } catch (err) {
      const msg = err instanceof Error ? err.message : "Código inválido o expirado.";
      if (msgCitaPac) { msgCitaPac.classList.add("error"); msgCitaPac.textContent = msg; }
      notificarAlerta(msg);
    }
  });

  const formReprog = document.getElementById("form-modal-reprogramar") as HTMLFormElement | null;
  formReprog?.addEventListener("submit", async (e) => {
    e.preventDefault();
    const inicio = new Date((document.getElementById("reprog-fecha") as HTMLInputElement).value);
    const fin = new Date(inicio.getTime() + 45 * 60_000);
    const [odontologoId] = (document.getElementById("reprog-odontologo") as HTMLSelectElement).value.split("|");
    const nota = (document.getElementById("reprog-nota") as HTMLInputElement).value.trim();

    try {
      await reprogramarCitaApi(citaReprogramarId, {
        nuevaFechaInicio: inicio.toISOString(),
        nuevaFechaFin: fin.toISOString(),
        odontologoId,
        nota: nota || undefined
      });
      formReprog.reset();
      cerrarModal("modal-reprogramar");
      await recargarTodoDesdeApi();
      notificarExito("Cita reprogramada correctamente.");
    } catch (err) {
      notificarAlerta(err instanceof Error ? err.message : "No fue posible reprogramar.");
    }
  });

  const formPago = document.getElementById("form-modal-pago") as HTMLFormElement | null;
  formPago?.addEventListener("submit", async (e) => {
    e.preventDefault();
    try {
      const creada = await crearFacturaApi({
        pacienteId: (document.getElementById("pago-paciente-id") as HTMLSelectElement).value,
        procedimiento: (document.getElementById("pago-procedimiento") as HTMLInputElement).value.trim(),
        monto: Number((document.getElementById("pago-monto") as HTMLInputElement).value),
        metodoPago: (document.getElementById("pago-metodo") as HTMLSelectElement).value as "Efectivo" | "Tarjeta" | "Transferencia" | "Aseguradora"
      });
      formPago.reset();
      cerrarModal("modal-pago");
      await recargarTodoDesdeApi();

      const { descargarFacturaPdf } = await import("./facturaPdf.js");
      descargarFacturaPdf({
        numero: creada.numeroFactura,
        fecha: creada.emitidaEn ? formatearFechaCorta(creada.emitidaEn) : formatearFechaCorta(new Date().toISOString()),
        paciente: creada.paciente,
        procedimiento: creada.procedimiento,
        metodoPago: creada.metodoPago,
        montoPagado: creada.total,
        estado: creada.estado
      });
      notificarExito(`Factura ${creada.numeroFactura} emitida y descargada.`);
    } catch (err) {
      notificarAlerta(err instanceof Error ? err.message : "Error al emitir factura.");
    }
  });

  const formEst = document.getElementById("form-modal-esterilizacion") as HTMLFormElement | null;
  formEst?.addEventListener("submit", async (e) => {
    e.preventDefault();
    try {
      await registrarEsterilizacionApi({
        codigoLote: (document.getElementById("est-lote") as HTMLInputElement).value.trim().toUpperCase(),
        codigoAutoclave: (document.getElementById("est-equipo") as HTMLInputElement).value.trim(),
        temperaturaC: Number((document.getElementById("est-temp") as HTMLInputElement).value || "134"),
        presionKpa: Number((document.getElementById("est-presion") as HTMLInputElement).value || "210"),
        indicadorBiologicoOk: (document.getElementById("est-biologico") as HTMLSelectElement).value === "true",
        fechaExpiracion: (document.getElementById("est-vence") as HTMLInputElement).value
      });
      formEst.reset();
      cerrarModal("modal-esterilizacion");
      await recargarTodoDesdeApi();
      notificarExito("Ciclo de esterilización registrado.");
    } catch (err) {
      notificarAlerta(err instanceof Error ? err.message : "Error al registrar ciclo.");
    }
  });
}
