import { renderizarIconos } from "./iconos.js";

const CLAVE_TEMA = "clinica_dental_tema";

export type TemaVisual = "claro" | "oscuro";

export function inicializarTema(): void {
  const temaGuardado = (localStorage.getItem(CLAVE_TEMA) as TemaVisual | null) ?? "claro";
  aplicarTema(temaGuardado);

  const botonTema = document.getElementById("boton-tema");
  if (!botonTema) return;

  botonTema.addEventListener("click", () => {
    const actual = document.documentElement.getAttribute("data-tema") as TemaVisual;
    const siguiente: TemaVisual = actual === "oscuro" ? "claro" : "oscuro";
    aplicarTema(siguiente);
    localStorage.setItem(CLAVE_TEMA, siguiente);
    window.dispatchEvent(new CustomEvent("tema-cambiado", { detail: siguiente }));
  });
}

export function aplicarTema(tema: TemaVisual): void {
  document.documentElement.setAttribute("data-tema", tema);
  document.documentElement.style.colorScheme = tema === "oscuro" ? "dark" : "light";

  const metaTheme = document.querySelector<HTMLMetaElement>('meta[name="theme-color"]');
  if (metaTheme) {
    metaTheme.content = tema === "oscuro" ? "#0b1622" : "#f7fafc";
  }

  const botonTema = document.getElementById("boton-tema");
  if (!botonTema) return;

  const nombreIcono = tema === "oscuro" ? "sun" : "moon";
  const texto = tema === "oscuro" ? "Modo Claro" : "Modo Oscuro";
  botonTema.setAttribute("aria-pressed", String(tema === "oscuro"));
  botonTema.setAttribute("aria-label", tema === "oscuro" ? "Cambiar a modo claro" : "Cambiar a modo oscuro");
  botonTema.innerHTML = `<i data-lucide="${nombreIcono}" class="icono-lucide" aria-hidden="true"></i><span class="texto-tema">${texto}</span>`;
  renderizarIconos();
}
