// @vitest-environment jsdom
import { beforeEach, describe, expect, it } from "vitest";
import { inicializarComparadorMicrodiseno, inicializarVisorFrames } from "../animaciones.js";

describe("animaciones - visor #flujo-digital y comparador DSD", () => {
  beforeEach(() => {
    document.body.innerHTML = `
      <section id="flujo-digital">
        <p id="descripcion-frame">Etapa 1</p>
        <img id="imagen-frame-actual" src="assets/imagenes/etapa-diagnostico.jpg" alt="inicial">
        <span id="barra-progreso-frame"></span>
        <button type="button" class="boton-frame activo" data-frame="0">1</button>
        <button type="button" class="boton-frame" data-frame="1">2</button>
        <button type="button" class="boton-frame" data-frame="2">3</button>
        <button type="button" class="boton-frame" data-frame="3">4</button>
        <button id="boton-reproducir-frames" type="button">Pausar secuencia</button>
      </section>
      <div class="comparador-dsd">
        <img id="capa-antes" src="antes.jpg" alt="antes">
      </div>
      <input id="control-comparador" type="range" min="0" max="100" value="50">
    `;
  });

  it("actualiza imagen única, descripción, botón activo y barra de progreso en las 4 etapas de #flujo-digital", () => {
    inicializarVisorFrames();

    const img = document.getElementById("imagen-frame-actual") as HTMLImageElement;
    const desc = document.getElementById("descripcion-frame");
    const barra = document.getElementById("barra-progreso-frame") as HTMLElement;
    const esperadas = [
      { src: "etapa-diagnostico.jpg", width: "25%", texto: "Etapa 01 de 04" },
      { src: "etapa-diseno-estetico.jpg", width: "50%", texto: "Etapa 02 de 04" },
      { src: "etapa-implantologia-cbct.jpg", width: "75%", texto: "Etapa 03 de 04" },
      { src: "etapa-bioseguridad.jpg", width: "100%", texto: "Etapa 04 de 04" }
    ];

    const rutasVistas = new Set<string>();
    esperadas.forEach((esp, idx) => {
      const btn = document.querySelector<HTMLButtonElement>(`#flujo-digital [data-frame="${idx}"]`);
      btn?.click();
      const srcActual = img.getAttribute("src") ?? "";
      rutasVistas.add(srcActual);
      expect(srcActual).toContain(esp.src);
      expect(desc?.textContent).toContain(esp.texto);
      expect(btn?.classList.contains("activo")).toBe(true);
      expect(barra.style.width).toBe(esp.width);
    });

    expect(rutasVistas.size).toBe(4);
  });

  it("alterna entre pausar y reanudar el recorrido del protocolo clínico", () => {
    inicializarVisorFrames();

    const btnPausa = document.getElementById("boton-reproducir-frames") as HTMLButtonElement;
    btnPausa.click();
    expect(btnPausa.textContent).toContain("Reanudar secuencia");

    btnPausa.click();
    expect(btnPausa.textContent).toContain("Pausar secuencia");
  });

  it("sincroniza el clip-path y la variable CSS --posicion-comparador del comparador DSD", () => {
    inicializarComparadorMicrodiseno();

    const control = document.getElementById("control-comparador") as HTMLInputElement;
    const capaAntes = document.getElementById("capa-antes") as HTMLElement;
    const contenedor = document.querySelector<HTMLElement>(".comparador-dsd");

    control.value = "72";
    control.dispatchEvent(new Event("input"));

    expect(capaAntes.style.clipPath).toMatch(/^inset\(0(px)? 28% 0(px)? 0(px)?\)$/);
    expect(contenedor?.style.getPropertyValue("--posicion-comparador")).toBe("72%");
  });
});
