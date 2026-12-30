// @vitest-environment jsdom
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import {
  cerrarSesionJwt,
  enviarSolicitudPqrsApi,
  guardarSesionJwt,
  obtenerSesionJwt,
  programarCitaConCorreosApi
} from "../clienteApi.js";

describe("clienteApi - sesion JWT y solicitudes protegidas", () => {
  beforeEach(() => {
    sessionStorage.clear();
  });

  afterEach(() => {
    vi.restoreAllMocks();
  });

  it("persiste, recupera y elimina la sesion JWT en sessionStorage", () => {
    const sesion = {
      usuarioId: "u-1",
      nombreCompleto: "Dra. Carolina Valencia",
      correo: "dra.valencia@consultorioodontologia.co",
      rol: "ODONTOLOGO",
      tokenJwt: "token.jwt.valido",
      expiraEnUtc: "2026-12-31T23:59:59Z"
    };

    guardarSesionJwt(sesion);
    expect(obtenerSesionJwt()).toEqual(sesion);

    cerrarSesionJwt();
    expect(obtenerSesionJwt()).toBeNull();
  });

  it("adjunta cabecera Authorization Bearer al programar cita con correos", async () => {
    guardarSesionJwt({
      usuarioId: "u-1",
      nombreCompleto: "Dra. Carolina Valencia",
      correo: "dra.valencia@consultorioodontologia.co",
      rol: "ODONTOLOGO",
      tokenJwt: "jwt-secreto-prueba",
      expiraEnUtc: "2026-12-31T23:59:59Z"
    });

    const fetchMock = vi.spyOn(globalThis, "fetch").mockResolvedValue(
      new Response(
        JSON.stringify({
          id: "cita-123",
          estado: "Programada",
          procedimiento: "Micro-Diseno Estetico",
          valorConsulta: 1250000,
          correoPaciente: { correoDestino: "pac@correo.co", enviado: true, estado: "Enviado" },
          correoOdontologo: { correoDestino: "odo@correo.co", enviado: true, estado: "Enviado" }
        }),
        { status: 201, headers: { "Content-Type": "application/json" } }
      )
    );

    const resultado = await programarCitaConCorreosApi({
      pacienteId: "p-1",
      odontologoId: "o-1",
      operatorioId: "op-1",
      fechaInicio: "2026-12-31T14:00:00Z",
      fechaFin: "2026-12-31T14:45:00Z",
      procedimiento: "Micro-Diseno Estetico",
      valorConsulta: 1250000,
      nombrePaciente: "Camila Restrepo",
      correoPaciente: "pac@correo.co",
      nombreOdontologo: "Dra. Carolina Valencia",
      correoOdontologo: "odo@correo.co",
      especialidadOdontologo: "Rehabilitacion Oral",
      nombreOperatorio: "Operatorio 1"
    });

    expect(resultado.id).toBe("cita-123");
    expect(resultado.correoPaciente?.enviado).toBe(true);
    expect(resultado.correoOdontologo?.enviado).toBe(true);

    const [, init] = fetchMock.mock.calls[0];
    const cabeceras = init?.headers as Record<string, string>;
    expect(cabeceras.Authorization).toBe("Bearer jwt-secreto-prueba");
  });

  it("radica PQRS y propaga mensajes de error estructurados del servidor", async () => {
    vi.spyOn(globalThis, "fetch").mockResolvedValueOnce(
      new Response(
        JSON.stringify({ radicado: "PQRS-2026-4411", estado: "Recibido", recibidoEn: "2026-12-30T15:00:00Z" }),
        { status: 201, headers: { "Content-Type": "application/json" } }
      )
    );

    const ok = await enviarSolicitudPqrsApi({
      tipo: "Sugerencia de mejora",
      area: "Agenda y puntualidad",
      nombre: "Camila",
      correo: "camila@correo.co",
      detalle: "Confirmar citas de ortodoncia con mayor antelacion."
    });
    expect(ok.radicado).toBe("PQRS-2026-4411");

    vi.spyOn(globalThis, "fetch").mockResolvedValueOnce(
      new Response(
        JSON.stringify({ codigo: "CORREO_INVALIDO", mensaje: "Debe indicar un correo valido." }),
        { status: 400, headers: { "Content-Type": "application/json" } }
      )
    );

    await expect(
      enviarSolicitudPqrsApi({
        tipo: "Queja",
        area: "Atencion",
        nombre: "Usuario",
        correo: "invalido",
        detalle: "Detalle de prueba para validacion."
      })
    ).rejects.toThrow("Debe indicar un correo valido.");
  });
});
