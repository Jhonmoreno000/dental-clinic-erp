import {
  inicializarAnimacionesScroll,
  inicializarComparadorMicrodiseno,
  inicializarVisorFrames
} from "./animaciones.js";
import { obtenerAlertasSeguimiento } from "./clienteApi.js";
import { inicializarBannerCookies } from "./cookies.js";
import { inicializarOdontograma } from "./odontograma.js";
import { inicializarPanelOperativo } from "./panelControl.js";
import { inicializarTema } from "./tema.js";

const CLAVE_ROL = "clinica_dental_rol";

function inicializarLogin(): void {
  const formulario = document.getElementById("formulario-login") as HTMLFormElement | null;
  if (!formulario) return;

  formulario.addEventListener("submit", (evento) => {
    evento.preventDefault();
    const selectorRol = document.getElementById("rol") as HTMLSelectElement | null;
    const mensaje = document.getElementById("mensaje-login");
    const rol = selectorRol?.value ?? "ODONTOLOGO";

    sessionStorage.setItem(CLAVE_ROL, rol);
    if (mensaje) {
      mensaje.textContent = `Sesion iniciada como ${rol}. Redirigiendo al panel clinico...`;
    }

    window.setTimeout(() => {
      window.location.href = "panel.html";
    }, 350);
  });
}

function inicializarPanelClinico(): void {
  const etiquetaRol = document.getElementById("etiqueta-rol-activo");
  if (etiquetaRol) {
    const rol = sessionStorage.getItem(CLAVE_ROL) ?? "ODONTOLOGO";
    etiquetaRol.textContent = `Rol: ${rol}`;
  }

  const botonAlertas = document.getElementById("boton-cargar-alertas");
  const salida = document.getElementById("resultado-alertas");
  if (botonAlertas && salida) {
    botonAlertas.addEventListener("click", async () => {
      salida.textContent = "Consultando alertas y cola de WhatsApp...";
      try {
        const datos = await obtenerAlertasSeguimiento();
        salida.textContent = JSON.stringify(datos, null, 2);
      } catch (error) {
        const detalle = error instanceof Error ? error.message : "Backend no disponible.";
        salida.textContent = `No se pudo conectar con /api/v1/automatizaciones/alertas (${detalle}).`;
      }
    });
  }

  const botonSalir = document.getElementById("boton-cerrar-sesion");
  botonSalir?.addEventListener("click", () => sessionStorage.removeItem(CLAVE_ROL));
}

document.addEventListener("DOMContentLoaded", () => {
  inicializarTema();
  inicializarBannerCookies();
  inicializarAnimacionesScroll();
  inicializarComparadorMicrodiseno();
  inicializarVisorFrames();
  inicializarOdontograma();
  inicializarPanelOperativo();
  inicializarLogin();
  inicializarPanelClinico();
});
