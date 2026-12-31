export interface RespuestaAlertas {
  citasSinConfirmar: Array<{
    id: string;
    pacienteId: string;
    fechaInicio: string;
    alerta: string;
  }>;
  alertasActivas: Array<{
    id: string;
    tipoAlerta: string;
    severidad: string;
    titulo: string;
    descripcion: string;
    creadaEn: string;
  }>;
  notificacionesPendientes: number;
}

export interface SesionAutenticada {
  usuarioId: string;
  nombreCompleto: string;
  correo: string;
  rol: string;
  tokenJwt: string;
  expiraEnUtc: string;
}

export interface PerfilUsuarioApi {
  id: string;
  nombreCompleto: string;
  correo: string;
  telefonoWhatsapp?: string | null;
  rol: string;
  creadoEn: string;
}

export interface RecuperacionSolicitada {
  enviado: boolean;
  mensaje: string;
  codigoVistaPreviaLocal?: string | null;
}

export interface InfoOdontologoApi {
  id: string;
  nombreCompleto: string;
  correo: string;
  especialidad: string;
  registroProfesional: string;
}

export interface ProcedimientoCatalogoApi {
  id: string;
  codigoEstandar: string;
  especialidad: string;
  nombre: string;
  duracionBaseMin: number;
  tarifaBase: number;
  requiereConsentimiento: boolean;
}

export interface OperatorioCatalogoApi {
  id: string;
  codigo: string;
  nombre: string;
}

export interface SolicitudProgramarCitaApi {
  pacienteId: string;
  odontologoId: string;
  operatorioId: string;
  fechaInicio: string;
  fechaFin: string;
  procedimiento: string;
  valorConsulta: number;
  nombrePaciente: string;
  correoPaciente: string;
  telefonoPaciente?: string;
  nombreOdontologo: string;
  correoOdontologo: string;
  especialidadOdontologo: string;
  nombreOperatorio: string;
}

export interface DetalleCorreoCitaApi {
  correoDestino: string;
  enviado: boolean;
  estado: string;
  idMensaje?: string | null;
  error?: string | null;
}

export interface CitaProgramadaApi {
  id: string;
  estado: string;
  procedimiento: string;
  valorConsulta: number;
  correoPaciente?: DetalleCorreoCitaApi | null;
  correoOdontologo?: DetalleCorreoCitaApi | null;
}

export interface CitaApiResumen {
  id: string;
  pacienteId: string;
  odontologoId: string;
  operatorioId: string;
  operatorio: string;
  nombrePaciente: string | null;
  correoPaciente: string | null;
  nombreOdontologo: string | null;
  correoOdontologo: string | null;
  procedimiento: string;
  valorConsulta: number;
  fechaInicio: string;
  fechaFin: string;
  estado: string;
  motivoCancelacion?: string | null;
  verificadaHumano?: boolean;
  canalVerificacion?: string;
  confirmarAntesDe?: string | null;
  compromisoAsistenciaAceptado?: boolean;
  confirmadaEn?: string | null;
}

export interface DesafioHumanoApi {
  desafioId: string;
  pregunta: string;
  emitidoEnUnix: number;
  firmaHmac: string;
  turnstileHabilitado: boolean;
  turnstileSiteKey?: string | null;
}

export interface VerificacionCitaSolicitadaApi {
  verificacionId: string;
  expiraEnUtc: string;
  mensaje: string;
  codigoVistaPreviaLocal?: string | null;
}

export interface PacienteApiResumen {
  id: string;
  nombres: string;
  apellidos: string;
  nombreCompleto: string;
  documentoIdentidad: string;
  telefono: string;
  correo: string;
  fechaNacimiento: string;
  sexoBiologico: string;
  tieneAlertaRiesgo: boolean;
  alertaMedica: string;
  creadoEn: string;
}

export interface SolicitudRegistrarPacienteApi {
  documentoIdentidad: string;
  nombres: string;
  apellidos: string;
  fechaNacimiento: string;
  sexoBiologico: "Femenino" | "Masculino" | "Intersexual" | "NoEspecificado";
  telefono: string;
  correo?: string | null;
  alertaMedica?: string | null;
  nombreAcudiente?: string | null;
  telefonoAcudiente?: string | null;
}

export interface HallazgoOdontogramaApi {
  id: string;
  pacienteId: string;
  codigoDienteFdi: number;
  superficie: string;
  codigoCondicion: string;
  notasClinicas?: string | null;
  registradoEn: string;
}

export interface FacturaApiResumen {
  id: string;
  numeroFactura: string;
  pacienteId: string;
  paciente: string;
  procedimiento: string;
  metodoPago: string;
  subtotal: number;
  impuestos: number;
  total: number;
  montoPagado: number;
  estado: string;
  emitidaEn: string | null;
}

export interface CicloEsterilizacionApi {
  id: string;
  codigoAutoclave: string;
  codigoLote: string;
  fechaCiclo: string;
  temperaturaC: number;
  presionKpa: number;
  indicadorBiologicoOk: boolean;
  fechaExpiracion: string;
  vigente: boolean;
}

export interface ResumenPanelApi {
  ingresosMesCop: number;
  proyeccionMesCop: number;
  porcentajeMeta: number;
  tasaConfirmacion: number;
  ticketPromedioCop: number;
  facturasEmitidas: number;
  alertasActivas: number;
  totalPacientes: number;
  totalCitasPendientes: number;
  lotesPorVencer: number;
  serie: {
    etiquetas: string[];
    ingresos: number[];
    proyeccion: number[];
  };
  distribucionEspecialidades: {
    labels: string[];
    valores: number[];
  };
  proximasCitas: Array<{
    id: string;
    nombrePaciente: string | null;
    nombreOdontologo: string | null;
    procedimiento: string;
    valorConsulta: number;
    fechaInicio: string;
    estado: string;
  }>;
}

export interface RegistroCorreoApi {
  id: string;
  citaId?: string | null;
  tipoDestinatario: "Paciente" | "Odontologo" | "Usuario";
  correoDestino: string;
  asunto: string;
  estado: "Enviado" | "Simulado" | "Fallido";
  idMensaje?: string | null;
  detalleError?: string | null;
  enviadoEn: string;
}

export interface SolicitudPqrsApi {
  tipo: string;
  area: string;
  nombre: string;
  correo: string;
  detalle: string;
  campoTrampa?: string;
}

export interface RespuestaPqrsApi {
  radicado: string;
  estado: string;
  recibidoEn: string;
}

const URL_BASE_API = (import.meta.env.VITE_API_URL as string | undefined) || "/api/v1";
const CLAVE_SESION_JWT = "consultorio_odontologia_sesion_jwt";

export function guardarSesionJwt(sesion: SesionAutenticada): void {
  sessionStorage.setItem(CLAVE_SESION_JWT, JSON.stringify(sesion));
}

export function obtenerSesionJwt(): SesionAutenticada | null {
  const texto = sessionStorage.getItem(CLAVE_SESION_JWT);
  if (!texto) return null;
  try {
    return JSON.parse(texto) as SesionAutenticada;
  } catch {
    return null;
  }
}

export function cerrarSesionJwt(): void {
  sessionStorage.removeItem(CLAVE_SESION_JWT);
}

function construirCabeceras(incluirJson = true): HeadersInit {
  const cabeceras: Record<string, string> = { Accept: "application/json" };
  if (incluirJson) {
    cabeceras["Content-Type"] = "application/json";
  }
  const sesion = obtenerSesionJwt();
  if (sesion?.tokenJwt) {
    cabeceras.Authorization = `Bearer ${sesion.tokenJwt}`;
  }
  return cabeceras;
}

async function leerErrorApi(respuesta: Response, respaldo: string): Promise<string> {
  try {
    const cuerpo = (await respuesta.json()) as { mensaje?: string; detail?: string; error?: string; title?: string };
    return cuerpo.mensaje || cuerpo.detail || cuerpo.error || cuerpo.title || respaldo;
  } catch {
    return respaldo;
  }
}

async function solicitudJson<T>(ruta: string, opciones: RequestInit = {}, mensajeError = "Error de comunicación con la API."): Promise<T> {
  const tieneCuerpo = opciones.body !== undefined;
  const init: RequestInit = {
    ...opciones,
    headers: {
      ...construirCabeceras(tieneCuerpo),
      ...(opciones.headers as Record<string, string> | undefined)
    }
  };

  const puedeReintentarLocal =
    !import.meta.env.VITE_API_URL
    && typeof window !== "undefined"
    && (window.location.hostname === "localhost" || window.location.hostname === "127.0.0.1")
    && window.location.port !== "5094";

  let respuesta: Response;
  try {
    respuesta = await fetch(`${URL_BASE_API}${ruta}`, init);
  } catch (errorRed) {
    if (!puedeReintentarLocal) throw errorRed;
    respuesta = await fetch(`http://localhost:5094/api/v1${ruta}`, init);
  }

  if (puedeReintentarLocal && (respuesta.status === 502 || respuesta.status === 503 || respuesta.status === 504)) {
    try {
      respuesta = await fetch(`http://localhost:5094/api/v1${ruta}`, init);
    } catch {
      // Mantiene la respuesta original del proxy si el puerto local tampoco responde.
    }
  }

  if (!respuesta.ok) {
    const err = new Error(await leerErrorApi(respuesta, `${mensajeError} (HTTP ${respuesta.status})`));
    (err as Error & { status?: number }).status = respuesta.status;
    throw err;
  }

  if (respuesta.status === 204) {
    return undefined as T;
  }

  return (await respuesta.json()) as T;
}

export async function verificarSaludApi(timeoutMs = 2500): Promise<boolean> {
  const controlador = new AbortController();
  const temporizador = window.setTimeout(() => controlador.abort(), timeoutMs);
  try {
    const respuesta = await fetch(`${URL_BASE_API}/salud`, {
      method: "GET",
      headers: { Accept: "application/json" },
      signal: controlador.signal
    });
    return respuesta.ok;
  } catch {
    return false;
  } finally {
    window.clearTimeout(temporizador);
  }
}

export const iniciarSesionApi = (correo: string, contrasena: string): Promise<SesionAutenticada> =>
  solicitudJson("/autenticacion/iniciar-sesion", {
    method: "POST",
    body: JSON.stringify({ correo, contrasena })
  }, "No fue posible iniciar sesión.");

export const registrarUsuarioApi = (datos: {
  nombreCompleto: string;
  correo: string;
  contrasena: string;
  telefonoWhatsapp?: string;
  desafioId?: string;
  desafioEmitidoEn?: number;
  desafioFirma?: string;
  respuestaDesafio?: string;
  campoTrampa?: string;
  turnstileToken?: string;
}): Promise<SesionAutenticada> =>
  solicitudJson("/autenticacion/registrar", {
    method: "POST",
    body: JSON.stringify(datos)
  }, "No fue posible registrar la cuenta.");

export const obtenerDesafioHumanoApi = (proposito: "registro" | "cita" | "pqrs"): Promise<DesafioHumanoApi> =>
  solicitudJson(`/seguridad/desafio-humano?proposito=${encodeURIComponent(proposito)}`, {
    method: "GET"
  }, "No fue posible cargar la verificación de seguridad.");

export const solicitarVerificacionCitaApi = (datos: {
  documentoIdentidad: string;
  telefonoWhatsapp: string;
  odontologoId: string;
  operatorioId: string;
  fechaInicio: string;
  fechaFin: string;
  procedimiento: string;
  desafioId?: string;
  desafioEmitidoEn?: number;
  desafioFirma?: string;
  respuestaDesafio?: string;
  campoTrampa?: string;
  turnstileToken?: string;
}): Promise<VerificacionCitaSolicitadaApi> =>
  solicitudJson("/citas/solicitar-verificacion", {
    method: "POST",
    body: JSON.stringify(datos)
  }, "No fue posible enviar el código de verificación.");

export const reservarCitaPacienteApi = (datos: {
  verificacionId: string;
  codigoOtp: string;
  aceptaCompromisoAsistencia: boolean;
  documentoIdentidad: string;
  telefonoWhatsapp: string;
  odontologoId: string;
  operatorioId: string;
  fechaInicio: string;
  fechaFin: string;
  procedimiento: string;
  valorConsulta: number;
}): Promise<CitaProgramadaApi> =>
  solicitudJson("/citas/reservar-paciente", {
    method: "POST",
    body: JSON.stringify(datos)
  }, "No fue posible confirmar tu reserva.");

export const registrarInasistenciaCitaApi = (citaId: string, observacion?: string): Promise<void> =>
  solicitudJson(`/citas/${citaId}/inasistencia`, {
    method: "PATCH",
    body: JSON.stringify({ observacion: observacion || null })
  }, "No fue posible registrar la inasistencia.");

export const obtenerPerfilApi = (): Promise<PerfilUsuarioApi> =>
  solicitudJson("/autenticacion/perfil", { method: "GET" }, "Sesión no válida o expirada.");

export const solicitarRecuperacionApi = (correo: string): Promise<RecuperacionSolicitada> =>
  solicitudJson("/autenticacion/recuperar", {
    method: "POST",
    body: JSON.stringify({ correo })
  }, "No fue posible solicitar recuperación.");

export const restablecerContrasenaApi = (
  correo: string,
  codigoVerificacion: string,
  nuevaContrasena: string
): Promise<void> =>
  solicitudJson("/autenticacion/restablecer", {
    method: "POST",
    body: JSON.stringify({ correo, codigoVerificacion, nuevaContrasena })
  }, "No fue posible restablecer la contraseña.");

export const listarOdontologosApi = (): Promise<InfoOdontologoApi[]> =>
  solicitudJson("/citas/odontologos", { method: "GET" }, "No fue posible consultar especialistas.");

export const listarProcedimientosApi = (): Promise<ProcedimientoCatalogoApi[]> =>
  solicitudJson("/catalogo/procedimientos", { method: "GET" }, "No fue posible consultar el catálogo.");

export const listarOperatoriosApi = (): Promise<OperatorioCatalogoApi[]> =>
  solicitudJson("/catalogo/operatorios", { method: "GET" }, "No fue posible consultar operatorios.");

export const obtenerResumenPanelApi = (): Promise<ResumenPanelApi> =>
  solicitudJson("/panel/resumen", { method: "GET" }, "No fue posible cargar métricas del panel.");

export const listarCitasApi = (): Promise<CitaApiResumen[]> =>
  solicitudJson("/citas", { method: "GET" }, "No fue posible consultar la agenda.");

export const programarCitaConCorreosApi = (solicitud: SolicitudProgramarCitaApi): Promise<CitaProgramadaApi> =>
  solicitudJson("/citas", {
    method: "POST",
    body: JSON.stringify(solicitud)
  }, "No fue posible programar la cita.");

export const confirmarCitaApi = (citaId: string): Promise<void> =>
  solicitudJson(`/citas/${citaId}/confirmar`, { method: "PATCH" }, "No fue posible confirmar la cita.");

export const reprogramarCitaApi = (
  citaId: string,
  datos: { nuevaFechaInicio: string; nuevaFechaFin: string; odontologoId?: string; nota?: string }
): Promise<void> =>
  solicitudJson(`/citas/${citaId}/reprogramar`, {
    method: "PATCH",
    body: JSON.stringify(datos)
  }, "No fue posible reprogramar la cita.");

export const cancelarCitaApi = (citaId: string, motivo: string): Promise<void> =>
  solicitudJson(`/citas/${citaId}/cancelar`, {
    method: "PATCH",
    body: JSON.stringify({ motivo })
  }, "No fue posible cancelar la cita.");

export const listarCorreosCitasApi = (): Promise<RegistroCorreoApi[]> =>
  solicitudJson("/citas/correos", { method: "GET" }, "No fue posible consultar correos.");

export const listarPacientesApi = (): Promise<PacienteApiResumen[]> =>
  solicitudJson("/pacientes", { method: "GET" }, "No fue posible consultar pacientes.");

export const registrarPacienteApi = (solicitud: SolicitudRegistrarPacienteApi): Promise<{ id: string }> =>
  solicitudJson("/pacientes", {
    method: "POST",
    body: JSON.stringify(solicitud)
  }, "No fue posible registrar al paciente.");

export const listarOdontogramaApi = (pacienteId: string): Promise<HallazgoOdontogramaApi[]> =>
  solicitudJson(`/pacientes/${pacienteId}/odontograma`, { method: "GET" }, "No fue posible cargar el odontograma.");

export const registrarHallazgoOdontogramaApi = (
  pacienteId: string,
  datos: { codigoDienteFdi: number; superficie: string; codigoCondicion: string; notasClinicas?: string }
): Promise<HallazgoOdontogramaApi> =>
  solicitudJson(`/pacientes/${pacienteId}/odontograma`, {
    method: "POST",
    body: JSON.stringify(datos)
  }, "No fue posible guardar el hallazgo dental.");

export const eliminarHallazgoOdontogramaApi = (pacienteId: string, hallazgoId: string): Promise<void> =>
  solicitudJson(`/pacientes/${pacienteId}/odontograma/${hallazgoId}`, { method: "DELETE" }, "No fue posible eliminar el hallazgo.");

export const limpiarOdontogramaApi = (pacienteId: string): Promise<void> =>
  solicitudJson(`/pacientes/${pacienteId}/odontograma`, { method: "DELETE" }, "No fue posible limpiar el mapa dental.");

export const listarFacturasApi = (): Promise<FacturaApiResumen[]> =>
  solicitudJson("/facturas", { method: "GET" }, "No fue posible consultar facturas.");

export const crearFacturaApi = (datos: {
  pacienteId: string;
  procedimiento: string;
  monto: number;
  metodoPago: "Efectivo" | "Tarjeta" | "Transferencia" | "Aseguradora";
  codigoReferencia?: string;
}): Promise<FacturaApiResumen> =>
  solicitudJson("/facturas", {
    method: "POST",
    body: JSON.stringify({ ...datos, registrarPagoInmediato: true })
  }, "No fue posible emitir la factura.");

export const listarEsterilizacionApi = (): Promise<CicloEsterilizacionApi[]> =>
  solicitudJson("/esterilizacion", { method: "GET" }, "No fue posible consultar ciclos de autoclave.");

export const registrarEsterilizacionApi = (datos: {
  codigoAutoclave: string;
  codigoLote: string;
  temperaturaC: number;
  presionKpa: number;
  indicadorBiologicoOk: boolean;
  fechaExpiracion: string;
}): Promise<CicloEsterilizacionApi> =>
  solicitudJson("/esterilizacion", {
    method: "POST",
    body: JSON.stringify(datos)
  }, "No fue posible registrar el ciclo.");

export const renovarCicloEsterilizacionApi = (cicloId: string): Promise<CicloEsterilizacionApi> =>
  solicitudJson(`/esterilizacion/${cicloId}/renovar`, { method: "PATCH" }, "No fue posible renovar el lote.");

export const obtenerAlertasSeguimiento = (): Promise<RespuestaAlertas> =>
  solicitudJson("/automatizaciones/alertas", { method: "GET" }, "No fue posible consultar alertas.");

export const resolverAlertaApi = (alertaId: string): Promise<void> =>
  solicitudJson(`/automatizaciones/alertas/${alertaId}/resolver`, { method: "PATCH" }, "No fue posible resolver la alerta.");

export const resolverTodasAlertasApi = (): Promise<void> =>
  solicitudJson("/automatizaciones/alertas/resolver-todas", { method: "PATCH" }, "No fue posible resolver alertas.");

export const enviarSolicitudPqrsApi = (solicitud: SolicitudPqrsApi): Promise<RespuestaPqrsApi> =>
  solicitudJson("/atencion/pqrs", {
    method: "POST",
    body: JSON.stringify(solicitud)
  }, "No fue posible radicar la solicitud PQRS.");
