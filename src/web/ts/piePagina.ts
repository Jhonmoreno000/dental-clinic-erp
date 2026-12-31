import {
  siFacebook,
  siInstagram,
  siTiktok,
  siWhatsapp,
  siYoutube
} from "simple-icons";
import { enviarSolicitudPqrsApi } from "./clienteApi.js";
import { notificarAlerta, notificarExito } from "./notificaciones.js";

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
    if (mensajeEstado) {
      mensajeEstado.classList.remove("error");
      mensajeEstado.textContent = "";
    }
    modal.showModal();
  };

  document.getElementById("btn-abrir-modal-pqrs")?.addEventListener("click", abrir);
  document.getElementById("enlace-pqrs-pie")?.addEventListener("click", abrir);

  modal.querySelectorAll<HTMLButtonElement>("[data-cerrar-modal='modal-pqrs']").forEach((btn) => {
    btn.addEventListener("click", () => modal.close());
  });

  modal.addEventListener("click", (ev) => {
    if (ev.target === modal) modal.close();
  });

  form.addEventListener("submit", async (e) => {
    e.preventDefault();
    const boton = form.querySelector<HTMLButtonElement>('button[type="submit"]');
    boton?.classList.add("cargando");
    if (boton) boton.disabled = true;

    const tipo = (document.getElementById("pqrs-tipo") as HTMLSelectElement).value;
    const area = (document.getElementById("pqrs-area") as HTMLSelectElement).value;
    const nombre = (document.getElementById("pqrs-nombre") as HTMLInputElement).value.trim() || "Anónimo";
    const correo = (document.getElementById("pqrs-correo") as HTMLInputElement).value.trim();
    const detalle = (document.getElementById("pqrs-mensaje") as HTMLTextAreaElement).value.trim();
    const campoTrampa = (document.getElementById("pqrs-sitio-web") as HTMLInputElement | null)?.value ?? "";

    try {
      const resp = await enviarSolicitudPqrsApi({ tipo, area, nombre, correo, detalle, campoTrampa });
      if (mensajeEstado) {
        mensajeEstado.classList.remove("error");
        mensajeEstado.textContent = `Radicado oficial ${resp.radicado} registrado correctamente. Responderemos a ${correo} en un máximo de 3 días hábiles.`;
      }
      notificarExito(`Radicado ${resp.radicado} creado correctamente.`);
      form.reset();
    } catch (error) {
      const msg = error instanceof Error ? error.message : "No fue posible radicar la solicitud.";
      if (mensajeEstado) {
        mensajeEstado.classList.add("error");
        mensajeEstado.textContent = msg;
      }
      notificarAlerta("Error al radicar PQRS en el servidor.");
    } finally {
      boton?.classList.remove("cargando");
      if (boton) boton.disabled = false;
    }
  });
}
