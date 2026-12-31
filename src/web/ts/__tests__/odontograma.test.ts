// @vitest-environment jsdom
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { actualizarPacientesOdontograma, inicializarOdontograma } from "../odontograma.js";

describe("odontograma - integración real con API REST", () => {
  beforeEach(() => {
    sessionStorage.clear();
    document.body.innerHTML = `
      <select id="odontograma-paciente"></select>
      <button type="button" class="btn-condicion activa" data-condicion-odo="CARIES" aria-pressed="true">Caries</button>
      <div id="contenedor-odontograma"></div>
      <p id="diente-seleccionado"></p>
      <span id="conteo-hallazgos-odontograma"></span>
      <div id="lista-hallazgos-paciente"></div>
      <button id="btn-limpiar-odontograma" type="button">Limpiar</button>
    `;
  });

  afterEach(() => {
    vi.restoreAllMocks();
  });

  it("renderiza 32 piezas FDI en 4 cuadrantes con 5 caras SVG cada una", () => {
    inicializarOdontograma();

    expect(document.querySelectorAll(".cuadrante-grid").length).toBe(4);
    expect(document.querySelectorAll("[data-diente-card]").length).toBe(32);
    expect(document.querySelectorAll(".cara-dental").length).toBe(160);
  });

  it("carga hallazgos desde GET /api/v1/pacientes/{id}/odontograma", async () => {
    vi.spyOn(globalThis, "fetch").mockResolvedValue(
      new Response(
        JSON.stringify([
          {
            id: "hal-1",
            pacienteId: "pac-1",
            codigoDienteFdi: 16,
            superficie: "O",
            codigoCondicion: "CARIES",
            notasClinicas: "Evaluación inicial",
            registradoEn: "2026-12-31T15:00:00Z"
          }
        ]),
        { status: 200, headers: { "Content-Type": "application/json" } }
      )
    );

    inicializarOdontograma();
    actualizarPacientesOdontograma([
      {
        id: "pac-1",
        nombres: "Camila",
        apellidos: "Restrepo",
        nombreCompleto: "Camila Restrepo",
        documentoIdentidad: "1020304050",
        telefono: "+573001112233",
        correo: "camila@ejemplo.co",
        fechaNacimiento: "1994-05-10",
        sexoBiologico: "Femenino",
        tieneAlertaRiesgo: false,
        alertaMedica: "Sin alergias registradas",
        creadoEn: "2026-12-30T10:00:00Z"
      }
    ]);

    await new Promise((r) => setTimeout(r, 20));
    expect(document.getElementById("lista-hallazgos-paciente")?.textContent).toContain("FDI 16 (O)");
  });
});
