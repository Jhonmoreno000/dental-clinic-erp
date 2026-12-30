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

export interface RegistroCorreoApi {
  id: string;
  citaId?: string | null;
  tipoDestinatario: "Paciente" | "Odontologo" | "Usuario";
  correoDestino: string;
  asunto: string;
  estado: "Enviado" | "Simulado" | "Fallido";
  idMensaje?: string | null;
  enviadoEn: string;
  resumenHtml?: string;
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
    const cuerpo = (await respuesta.json()) as { mensaje?: string; detail?: string; error?: string };
    return cuerpo.mensaje || cuerpo.detail || cuerpo.error || respaldo;
  } catch {
    return respaldo;
  }
}

export async function iniciarSesionApi(correo: string, contrasena: string): Promise<SesionAutenticada> {
  const respuesta = await fetch(`${URL_BASE_API}/autenticacion/iniciar-sesion`, {
    method: "POST",
    headers: construirCabeceras(true),
    body: JSON.stringify({ correo, contrasena })
  });

  if (!respuesta.ok) {
    throw new Error(await leerErrorApi(respuesta, `Error HTTP ${respuesta.status} al iniciar sesion.`));
  }

  return (await respuesta.json()) as SesionAutenticada;
}

export async function registrarUsuarioApi(datos: {
  nombreCompleto: string;
  correo: string;
  contrasena: string;
  telefonoWhatsapp?: string;
  rolCodigo?: string;
}): Promise<SesionAutenticada> {
  const respuesta = await fetch(`${URL_BASE_API}/autenticacion/registrar`, {
    method: "POST",
    headers: construirCabeceras(true),
    body: JSON.stringify({ ...datos, rolCodigo: datos.rolCodigo ?? "PACIENTE" })
  });

  if (!respuesta.ok) {
    throw new Error(await leerErrorApi(respuesta, `Error HTTP ${respuesta.status} al registrar cuenta.`));
  }

  return (await respuesta.json()) as SesionAutenticada;
}

export async function solicitarRecuperacionApi(correo: string): Promise<RecuperacionSolicitada> {
  const respuesta = await fetch(`${URL_BASE_API}/autenticacion/recuperar`, {
    method: "POST",
    headers: construirCabeceras(true),
    body: JSON.stringify({ correo })
  });

  if (!respuesta.ok) {
    throw new Error(await leerErrorApi(respuesta, `Error HTTP ${respuesta.status} al solicitar recuperacion.`));
  }

  return (await respuesta.json()) as RecuperacionSolicitada;
}

export async function restablecerContrasenaApi(
  correo: string,
  codigoVerificacion: string,
  nuevaContrasena: string
): Promise<void> {
  const respuesta = await fetch(`${URL_BASE_API}/autenticacion/restablecer`, {
    method: "POST",
    headers: construirCabeceras(true),
    body: JSON.stringify({ correo, codigoVerificacion, nuevaContrasena })
  });

  if (!respuesta.ok) {
    throw new Error(await leerErrorApi(respuesta, `Error HTTP ${respuesta.status} al restablecer contrasena.`));
  }
}

export async function listarOdontologosApi(): Promise<InfoOdontologoApi[]> {
  const respuesta = await fetch(`${URL_BASE_API}/citas/odontologos`, {
    headers: construirCabeceras(false)
  });

  if (!respuesta.ok) {
    throw new Error(`Error HTTP ${respuesta.status} al listar odontologos.`);
  }

  return (await respuesta.json()) as InfoOdontologoApi[];
}

export async function programarCitaConCorreosApi(
  solicitud: SolicitudProgramarCitaApi
): Promise<CitaProgramadaApi> {
  const respuesta = await fetch(`${URL_BASE_API}/citas`, {
    method: "POST",
    headers: construirCabeceras(true),
    body: JSON.stringify(solicitud)
  });

  if (!respuesta.ok) {
    throw new Error(await leerErrorApi(respuesta, `Error HTTP ${respuesta.status} al programar cita.`));
  }

  return (await respuesta.json()) as CitaProgramadaApi;
}

export async function listarCorreosCitasApi(): Promise<RegistroCorreoApi[]> {
  const respuesta = await fetch(`${URL_BASE_API}/citas/correos`, {
    headers: construirCabeceras(false)
  });

  if (!respuesta.ok) {
    throw new Error(`Error HTTP ${respuesta.status} al consultar correos enviados.`);
  }

  return (await respuesta.json()) as RegistroCorreoApi[];
}

export async function obtenerAlertasSeguimiento(): Promise<RespuestaAlertas> {
  const respuesta = await fetch(`${URL_BASE_API}/automatizaciones/alertas`, {
    headers: construirCabeceras(false)
  });

  if (!respuesta.ok) {
    throw new Error(`Error HTTP ${respuesta.status} al consultar alertas.`);
  }

  return (await respuesta.json()) as RespuestaAlertas;
}

export interface SolicitudPqrsApi {
  tipo: string;
  area: string;
  nombre: string;
  correo: string;
  detalle: string;
}

export interface RespuestaPqrsApi {
  radicado: string;
  estado: string;
  recibidoEn: string;
}

export async function enviarSolicitudPqrsApi(solicitud: SolicitudPqrsApi): Promise<RespuestaPqrsApi> {
  const respuesta = await fetch(`${URL_BASE_API}/atencion/pqrs`, {
    method: "POST",
    headers: construirCabeceras(true),
    body: JSON.stringify(solicitud)
  });

  if (!respuesta.ok) {
    throw new Error(await leerErrorApi(respuesta, `Error HTTP ${respuesta.status} al radicar PQRS.`));
  }

  return (await respuesta.json()) as RespuestaPqrsApi;
}
