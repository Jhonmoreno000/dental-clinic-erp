import { notificarExito } from "./notificaciones.js";

const DIENTES_PERMANENTES_FDI: readonly number[] = [
  18, 17, 16, 15, 14, 13, 12, 11,
  21, 22, 23, 24, 25, 26, 27, 28,
  48, 47, 46, 45, 44, 43, 42, 41,
  31, 32, 33, 34, 35, 36, 37, 38
];

export function inicializarOdontograma(): void {
  const contenedor = document.getElementById("contenedor-odontograma");
  const etiqueta = document.getElementById("diente-seleccionado");
  const modal = document.getElementById("modal-odontograma") as HTMLDialogElement | null;
  const codigoModal = document.getElementById("modal-diente-codigo");
  const formulario = document.getElementById("form-modal-odontograma") as HTMLFormElement | null;

  if (!contenedor || !etiqueta) return;

  let dienteActual = 0;

  for (const codigoFdi of DIENTES_PERMANENTES_FDI) {
    const boton = document.createElement("button");
    boton.type = "button";
    boton.className = "diente-btn";
    boton.textContent = String(codigoFdi);
    boton.dataset.fdi = String(codigoFdi);
    boton.setAttribute("aria-label", `Organo dental FDI ${codigoFdi}`);

    boton.addEventListener("click", () => {
      dienteActual = codigoFdi;
      if (codigoModal) codigoModal.textContent = String(codigoFdi);
      if (modal) modal.showModal();
    });

    contenedor.appendChild(boton);
  }

  formulario?.addEventListener("submit", (e) => {
    e.preventDefault();
    const superficie = (document.getElementById("odo-superficie") as HTMLSelectElement).value;
    const condicion = (document.getElementById("odo-condicion") as HTMLSelectElement).value;
    const botonDiente = contenedor.querySelector<HTMLButtonElement>(`[data-fdi="${dienteActual}"]`);

    botonDiente?.classList.add("seleccionado");
    etiqueta.textContent = `Ultimo hallazgo registrado: Pieza ${dienteActual} | Zona ${superficie} | ${condicion}`;
    notificarExito(`Hallazgo guardado en pieza dental ${dienteActual}.`);
    modal?.close();
  });
}
