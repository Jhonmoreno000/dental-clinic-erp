// @vitest-environment jsdom
import { describe, expect, it } from "vitest";
import { notificarAlerta, notificarExito, notificarInfo } from "../notificaciones.js";

describe("notificaciones - prevencion de XSS en toasts Notyf", () => {
  it("escapa etiquetas HTML en toasts de exito, alerta e info para no inyectar nodos DOM", () => {
    document.body.innerHTML = "";
    const cargaMaliciosa = `<img src="x" onerror="window.__xss=1">Paciente`;

    notificarExito(cargaMaliciosa);
    notificarAlerta(cargaMaliciosa);
    notificarInfo(cargaMaliciosa);

    expect(document.querySelectorAll("img").length).toBe(0);
    expect(document.body.textContent).toContain(`<img src="x" onerror="window.__xss=1">Paciente`);
  });
});
