import { describe, expect, it } from "vitest";
import { formatearMonedaCop, generarCsv } from "../utilidades.js";

describe("utilidades - formato moneda y exportación CSV", () => {
  it("formatea valores en pesos colombianos sin decimales", () => {
    const texto = formatearMonedaCop(1250000);
    expect(texto).toContain("1.250.000");
  });

  it("genera CSV UTF-8 con BOM escapando comas, comillas y saltos de línea", () => {
    const csv = generarCsv(
      ["Paciente", "Nota", "Valor"],
      [['Juan "El Grande", Pérez', "Línea 1\nLínea 2", 420000]]
    );

    expect(csv.startsWith("\uFEFFPaciente,Nota,Valor\r\n")).toBe(true);
    expect(csv).toContain('"Juan ""El Grande"", Pérez"');
    expect(csv).toContain('"Línea 1\nLínea 2"');
    expect(csv).toContain("420000");
  });
});
