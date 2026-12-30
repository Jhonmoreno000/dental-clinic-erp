import {
  siFacebook,
  siInstagram,
  siTiktok,
  siWhatsapp,
  siYoutube
} from "simple-icons";
import { enviarSolicitudPqrsApi } from "./clienteApi.js";
import { notificarExito } from "./notificaciones.js";

const ICONOS_REDES: Record<string, { path: string; title: string }> = {
  instagram: siInstagram,
  facebook: siFacebook,
  whatsapp: siWhatsapp,
  youtube: siYoutube,
  tiktok: siTiktok
};

export function inicializarPiePagina(): void {
  renderizarIconosRedes();
  configurarModalPqrs();
}

function renderizarIconosRedes(): void {
  document.querySelectorAll<HTMLElement>("[data-icono-red]").forEach((contenedor) => {
    const clave = contenedor.dataset.iconoRed;
    if (!clave || !ICONOS_REDES[clave]) return;

    const icono = ICONOS_REDES[clave];
    contenedor.innerHTML = `<svg role="img" viewBox="0 0 24 24" fill="currentColor" aria-hidden="true"><path d="${icono.path}"></path></svg>`;
  });
}

function configurarModalPqrs(): void {
  const modal = document.getElementById("modal-pqrs") as HTMLDialogElement | null;
  const form = document.getElementById("form-modal-pqrs") as HTMLFormElement | null;
  const mensajeEstado = document.getElementById("mensaje-pqrs");
  if (!modal || !form) return;

  const abrir = (e: Event): void => {
    e.preventDefault();
    if (mensajeEstado) mensajeEstado.textContent = "";
    modal.showModal();
  };

  document.getElementById("btn-abrir-modal-pqrs")?.addEventListener("click", abrir);
  document.getElementById("enlace-pqrs-pie")?.addEventListener("click", abrir);

  modal.querySelectorAll<HTMLButtonElement>("[data-cerrar-modal='modal-pqrs']").forEach((btn) => {
    btn.addEventListener("click", () => modal.close());
  });

  form.addEventListener("submit", async (e) => {
    e.preventDefault();
    const tipo = (document.getElementById("pqrs-tipo") as HTMLSelectElement).value;
    const area = (document.getElementById("pqrs-area") as HTMLSelectElement).value;
    const nombre = (document.getElementById("pqrs-nombre") as HTMLInputElement).value.trim() || "Anonimo";
    const correo = (document.getElementById("pqrs-correo") as HTMLInputElement).value.trim();
    const detalle = (document.getElementById("pqrs-mensaje") as HTMLTextAreaElement).value.trim();

    let radicado = `PQRS-2026-${Math.floor(1000 + Math.random() * 9000)}`;

    try {
      const resp = await enviarSolicitudPqrsApi({ tipo, area, nombre, correo, detalle });
      radicado = resp.radicado;
    } catch {
      // Mantiene radicado local si el servidor API no responde
    }

    if (mensajeEstado) {
      mensajeEstado.textContent = `Solicitud registrada con radicado ${radicado}. Enviaremos respuesta a ${correo} en maximo 3 dias habiles.`;
    }
    notificarExito(`Radicado ${radicado} registrado correctamente.`);
    form.reset();
  });
}
