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
  });
}

function aplicarTema(tema: TemaVisual): void {
  document.documentElement.setAttribute("data-tema", tema);
  const botonTema = document.getElementById("boton-tema");
  if (botonTema) {
    botonTema.textContent = tema === "oscuro" ? "Modo Claro" : "Modo Oscuro";
  }
}
