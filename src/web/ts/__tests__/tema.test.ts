// @vitest-environment jsdom
import { beforeEach, describe, expect, it } from "vitest";
import { aplicarTema, inicializarTema } from "../tema.js";

describe("tema - alternancia de modo claro y oscuro", () => {
  beforeEach(() => {
    localStorage.clear();
    document.documentElement.removeAttribute("data-tema");
    document.body.innerHTML = `<button id="boton-tema" type="button"></button>`;
  });

  it("aplica tema oscuro, actualiza etiqueta e icono y guarda preferencia al alternar", () => {
    inicializarTema();
    expect(document.documentElement.getAttribute("data-tema")).toBe("claro");

    let eventoRecibido = "";
    window.addEventListener("tema-cambiado", (ev) => {
      eventoRecibido = (ev as CustomEvent<string>).detail;
    });

    const boton = document.getElementById("boton-tema") as HTMLButtonElement;
    boton.click();

    expect(document.documentElement.getAttribute("data-tema")).toBe("oscuro");
    expect(localStorage.getItem("clinica_dental_tema")).toBe("oscuro");
    expect(eventoRecibido).toBe("oscuro");
    expect(boton.textContent).toContain("Modo Claro");

    aplicarTema("claro");
    expect(document.documentElement.getAttribute("data-tema")).toBe("claro");
    expect(boton.textContent).toContain("Modo Oscuro");
  });
});
