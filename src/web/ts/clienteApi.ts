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

const URL_BASE_API = "/api/v1";

export async function obtenerAlertasSeguimiento(): Promise<RespuestaAlertas> {
  const respuesta = await fetch(`${URL_BASE_API}/automatizaciones/alertas`, {
    headers: { Accept: "application/json" }
  });

  if (!respuesta.ok) {
    throw new Error(`Error HTTP ${respuesta.status} al consultar alertas.`);
  }

  return (await respuesta.json()) as RespuestaAlertas;
}
