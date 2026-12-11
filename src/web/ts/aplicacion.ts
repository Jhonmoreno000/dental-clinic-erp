import { createIcons, icons } from "lucide";
import {
  inicializarAnillosProgreso,
  inicializarAnimacionesScroll,
  inicializarComparadorMicrodiseno,
  inicializarMenuMovil,
  inicializarVisorFrames
} from "./animaciones.js";
import { obtenerAlertasSeguimiento } from "./clienteApi.js";
import { inicializarBannerCookies } from "./cookies.js";
import { inicializarOdontograma } from "./odontograma.js";
import { inicializarPanelOperativo } from "./panelControl.js";
import { inicializarTema } from "./tema.js";

const CLAVE_ROL = "aura_dental_perfil";

function inicializarLogin(): void {
  const formulario = document.getElementById("formulario-login") as HTMLFormElement | null;
  if (!formulario) return;

  formulario.addEventListener("submit", (evento) => {
    evento.preventDefault();
    const selectorRol = document.getElementById("rol") as HTMLSelectElement | null;
    const mensaje = document.getElementById("mensaje-login");
    const perfil = selectorRol?.value ?? "Odontologo";

    sessionStorage.setItem(CLAVE_ROL, perfil);
    if (mensaje) {
      mensaje.textContent = `Bienvenido. Ingresando como ${perfil}...`;
    }

    window.setTimeout(() => {
      window.location.href = "panel.html";
    }, 350);
  });
}

function inicializarRegistro(): void {
  const formulario = document.getElementById("formulario-registro") as HTMLFormElement | null;
  if (!formulario) return;

  formulario.addEventListener("submit", (evento) => {
    evento.preventDefault();
    const clave = (document.getElementById("reg-clave") as HTMLInputElement).value;
    const confirmar = (document.getElementById("reg-confirmar") as HTMLInputElement).value;
    const nombre = (document.getElementById("reg-nombre") as HTMLInputElement).value.trim();
    const mensaje = document.getElementById("mensaje-registro");

    if (clave !== confirmar) {
      if (mensaje) mensaje.textContent = "Las contrasenas no coinciden. Verifica e intenta nuevamente.";
      return;
    }

    sessionStorage.setItem(CLAVE_ROL, `Paciente (${nombre})`);
    if (mensaje) {
      mensaje.textContent = `¡Cuenta creada con exito, ${nombre}! Redirigiendo a tu espacio...`;
    }

    window.setTimeout(() => {
      window.location.href = "panel.html";
    }, 500);
  });
}

function inicializarRecuperacion(): void {
  const paso1 = document.getElementById("formulario-recuperar-paso1") as HTMLFormElement | null;
  const paso2 = document.getElementById("formulario-recuperar-paso2") as HTMLFormElement | null;
  const mensaje = document.getElementById("mensaje-recuperar");
  if (!paso1 || !paso2) return;

  paso1.addEventListener("submit", (evento) => {
    evento.preventDefault();
    const contacto = (document.getElementById("rec-contacto") as HTMLInputElement).value.trim();
    paso2.style.display = "block";
    if (mensaje) {
      mensaje.textContent = `Enviamos un codigo de 6 digitos a ${contacto}. Ingresalo abajo para crear tu nueva contrasena.`;
    }
  });

  paso2.addEventListener("submit", (evento) => {
    evento.preventDefault();
    if (mensaje) {
      mensaje.textContent = "Tu contrasena ha sido actualizada correctamente. Ya puedes iniciar sesion.";
    }
    window.setTimeout(() => {
      window.location.href = "login.html";
    }, 800);
  });
}

function inicializarPanelClinico(): void {
  const etiquetaRol = document.getElementById("etiqueta-rol-activo");
  if (etiquetaRol) {
    const perfil = sessionStorage.getItem(CLAVE_ROL) ?? "Odontologo";
    etiquetaRol.textContent = `Perfil: ${perfil}`;
  }

  const botonAlertas = document.getElementById("boton-cargar-alertas");
  const salida = document.getElementById("resultado-alertas");
  if (botonAlertas && salida) {
    botonAlertas.addEventListener("click", async () => {
      salida.textContent = "Actualizando recordatorios de WhatsApp...";
      try {
        const datos = await obtenerAlertasSeguimiento();
        const sinConfirmar = datos.citasSinConfirmar.length;
        const pendientes = datos.notificacionesPendientes;
        const reprogramaciones = datos.alertasActivas.length;
        salida.textContent = `Resumen al dia: ${sinConfirmar} cita(s) por confirmar, ${reprogramaciones} solicitud(es) de cambio y ${pendientes} recordatorio(s) programados por WhatsApp.`;
      } catch {
        salida.textContent = "Recordatorios actualizados en modo local.";
      }
    });
  }

  const botonSalir = document.getElementById("boton-cerrar-sesion");
  botonSalir?.addEventListener("click", () => sessionStorage.removeItem(CLAVE_ROL));
}

document.addEventListener("DOMContentLoaded", () => {
  inicializarTema();
  inicializarMenuMovil();
  inicializarBannerCookies();
  inicializarAnimacionesScroll();
  inicializarAnillosProgreso();
  inicializarComparadorMicrodiseno();
  inicializarVisorFrames();
  inicializarOdontograma();
  inicializarPanelOperativo();
  inicializarLogin();
  inicializarRegistro();
  inicializarRecuperacion();
  inicializarPanelClinico();
  createIcons({ icons });
});
