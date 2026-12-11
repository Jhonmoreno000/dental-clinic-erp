const DIENTES_SUPERIORES_FDI: readonly number[] = [
  18, 17, 16, 15, 14, 13, 12, 11,
  21, 22, 23, 24, 25, 26, 27, 28
];

export function inicializarOdontograma(): void {
  const contenedor = document.getElementById("contenedor-odontograma");
  const etiqueta = document.getElementById("diente-seleccionado");
  if (!contenedor || !etiqueta) return;

  for (const codigoFdi of DIENTES_SUPERIORES_FDI) {
    const boton = document.createElement("button");
    boton.type = "button";
    boton.className = "diente-btn";
    boton.textContent = String(codigoFdi);
    boton.setAttribute("aria-label", `Organo dental FDI ${codigoFdi}`);

    boton.addEventListener("click", () => {
      contenedor.querySelectorAll(".diente-btn.seleccionado").forEach((b) => b.classList.remove("seleccionado"));
      boton.classList.add("seleccionado");
      etiqueta.textContent = `Diente seleccionado: FDI ${codigoFdi} (Listo para registrar hallazgo)`;
    });

    contenedor.appendChild(boton);
  }
}
