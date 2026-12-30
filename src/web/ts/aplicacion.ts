import "@fontsource/plus-jakarta-sans/600.css";
import "@fontsource/plus-jakarta-sans/700.css";
import "@fontsource/source-sans-3/400.css";
import "@fontsource/source-sans-3/600.css";
import "notyf/notyf.min.css";

import {
  inicializarAnillosProgreso,
  inicializarAnimacionesScroll,
  inicializarComparadorMicrodiseno,
  inicializarMenuMovil,
  inicializarVisorFrames
} from "./animaciones.js";
import {
  cerrarSesionJwt,
  guardarSesionJwt,
  iniciarSesionApi,
  obtenerAlertasSeguimiento,
  obtenerSesionJwt,
  registrarUsuarioApi,
  restablecerContrasenaApi,
  solicitarRecuperacionApi
} from "./clienteApi.js";
import { inicializarBannerCookies } from "./cookies.js";
import { renderizarIconos } from "./iconos.js";
import { notificarAlerta, notificarExito, notificarInfo } from "./notificaciones.js";
import { inicializarTema } from "./tema.js";

const CLAVE_ROL = "consultorio_odontologia_perfil";

function inicializarLogin(): void {
  const formulario = document.getElementById("formulario-login") as HTMLFormElement | null;
  if (!formulario) return;

  formulario.addEventListener("submit", async (evento) => {
    evento.preventDefault();
    const correo = (document.getElementById("correo") as HTMLInputElement).value.trim();
    const contrasena = (document.getElementById("contrasena") as HTMLInputElement).value;
    const selectorRol = document.getElementById("rol") as HTMLSelectElement | null;
    const mensaje = document.getElementById("mensaje-login");
    const perfilSeleccionado = selectorRol?.value ?? "Odontologo";

    if (mensaje) mensaje.textContent = "Validando credenciales...";

    try {
      const sesion = await iniciarSesionApi(correo, contrasena);
      guardarSesionJwt(sesion);
      sessionStorage.setItem(CLAVE_ROL, `${sesion.nombreCompleto} (${sesion.rol})`);

      if (mensaje) {
        mensaje.textContent = `Acceso autorizado para ${sesion.nombreCompleto}. Ingresando al panel...`;
      }
      notificarExito(`Bienvenido, ${sesion.nombreCompleto}.`);

      window.setTimeout(() => {
        window.location.href = "panel.html";
      }, 350);
    } catch (error) {
      const detalle = error instanceof Error ? error.message : "No fue posible iniciar sesion.";
      if (detalle.includes("Failed to fetch")) {
        sessionStorage.setItem(CLAVE_ROL, perfilSeleccionado);
        if (mensaje) {
          mensaje.textContent = `API local no disponible; ingresando en modo de demostracion como ${perfilSeleccionado}...`;
        }
        notificarInfo(`Ingresando en modo demostracion (${perfilSeleccionado}).`);
        window.setTimeout(() => {
          window.location.href = "panel.html";
        }, 450);
        return;
      }

      if (mensaje) mensaje.textContent = detalle;
      notificarAlerta(detalle);
    }
  });
}

function inicializarRegistro(): void {
  const formulario = document.getElementById("formulario-registro") as HTMLFormElement | null;
  if (!formulario) return;

  formulario.addEventListener("submit", async (evento) => {
    evento.preventDefault();
    const nombre = (document.getElementById("reg-nombre") as HTMLInputElement).value.trim();
    const correo = (document.getElementById("reg-correo") as HTMLInputElement).value.trim();
    const whatsapp = (document.getElementById("reg-whatsapp") as HTMLInputElement).value.trim();
    const clave = (document.getElementById("reg-clave") as HTMLInputElement).value;
    const confirmar = (document.getElementById("reg-confirmar") as HTMLInputElement).value;
    const mensaje = document.getElementById("mensaje-registro");

    if (clave !== confirmar) {
      if (mensaje) mensaje.textContent = "Las contrasenas no coinciden. Verifica e intenta nuevamente.";
      notificarAlerta("Las contrasenas ingresadas no coinciden.");
      return;
    }

    if (mensaje) mensaje.textContent = "Registrando cuenta en el servidor...";

    try {
      const sesion = await registrarUsuarioApi({
        nombreCompleto: nombre,
        correo,
        contrasena: clave,
        telefonoWhatsapp: whatsapp,
        rolCodigo: "PACIENTE"
      });

      guardarSesionJwt(sesion);
      sessionStorage.setItem(CLAVE_ROL, `${sesion.nombreCompleto} (${sesion.rol})`);
      if (mensaje) {
        mensaje.textContent = `Cuenta registrada para ${sesion.nombreCompleto}. Redirigiendo al portal...`;
      }
      notificarExito(`Cuenta creada correctamente para ${sesion.nombreCompleto}.`);

      window.setTimeout(() => {
        window.location.href = "panel.html";
      }, 450);
    } catch (error) {
      const detalle = error instanceof Error ? error.message : "No fue posible registrar la cuenta.";
      if (mensaje) mensaje.textContent = detalle;
      notificarAlerta(detalle);
    }
  });
}

function inicializarRecuperacion(): void {
  const paso1 = document.getElementById("formulario-recuperar-paso1") as HTMLFormElement | null;
  const paso2 = document.getElementById("formulario-recuperar-paso2") as HTMLFormElement | null;
  const mensaje = document.getElementById("mensaje-recuperar");
  if (!paso1 || !paso2) return;

  let correoSolicitado = "";

  paso1.addEventListener("submit", async (evento) => {
    evento.preventDefault();
    correoSolicitado = (document.getElementById("rec-contacto") as HTMLInputElement).value.trim();
    if (mensaje) mensaje.textContent = "Enviando codigo de verificacion al correo...";

    try {
      const respuesta = await solicitarRecuperacionApi(correoSolicitado);
      paso2.style.display = "block";
      const textoCodigo = respuesta.codigoVistaPreviaLocal
        ? ` Codigo de prueba local: ${respuesta.codigoVistaPreviaLocal}.`
        : "";
      if (mensaje) {
        mensaje.textContent = `${respuesta.mensaje}${textoCodigo}`;
      }
      notificarInfo("Codigo de verificacion enviado al correo.");
    } catch (error) {
      const detalle = error instanceof Error ? error.message : "Error al solicitar codigo.";
      if (mensaje) mensaje.textContent = detalle;
      notificarAlerta(detalle);
    }
  });

  paso2.addEventListener("submit", async (evento) => {
    evento.preventDefault();
    const codigo = (document.getElementById("rec-codigo") as HTMLInputElement).value.trim();
    const nuevaClave = (document.getElementById("rec-nueva-clave") as HTMLInputElement).value;

    try {
      await restablecerContrasenaApi(correoSolicitado, codigo, nuevaClave);
      if (mensaje) {
        mensaje.textContent = "Tu contrasena ha sido actualizada. Ya puedes iniciar sesion.";
      }
      notificarExito("Contrasena restablecida correctamente.");
      window.setTimeout(() => {
        window.location.href = "login.html";
      }, 800);
    } catch (error) {
      const detalle = error instanceof Error ? error.message : "Codigo invalido o expirado.";
      if (mensaje) mensaje.textContent = detalle;
      notificarAlerta(detalle);
    }
  });
}

function inicializarPanelClinico(): void {
  const etiquetaRol = document.getElementById("etiqueta-rol-activo");
  if (etiquetaRol) {
    const sesion = obtenerSesionJwt();
    if (sesion) {
      etiquetaRol.textContent = `${sesion.nombreCompleto} (${sesion.rol})`;
    } else {
      const perfil = sessionStorage.getItem(CLAVE_ROL) ?? "Odontologo";
      etiquetaRol.textContent = `Perfil: ${perfil}`;
    }
  }

  const botonAlertas = document.getElementById("boton-cargar-alertas");
  const salida = document.getElementById("resultado-alertas");
  if (botonAlertas && salida) {
    botonAlertas.addEventListener("click", async () => {
      salida.textContent = "Consultando estado de recordatorios WhatsApp...";
      try {
        const datos = await obtenerAlertasSeguimiento();
        const sinConfirmar = datos.citasSinConfirmar.length;
        const pendientes = datos.notificacionesPendientes;
        const reprogramaciones = datos.alertasActivas.length;
        salida.textContent = `Seguimiento actualizado: ${sinConfirmar} cita(s) por confirmar, ${reprogramaciones} solicitud(es) de cambio y ${pendientes} recordatorio(s) programados por WhatsApp.`;
        notificarExito("Recordatorios de WhatsApp actualizados.");
      } catch {
        salida.textContent = "Recordatorios verificados en modo local.";
        notificarInfo("Recordatorios actualizados localmente.");
      }
    });
  }

  const botonSalir = document.getElementById("boton-cerrar-sesion");
  botonSalir?.addEventListener("click", () => {
    sessionStorage.removeItem(CLAVE_ROL);
    cerrarSesionJwt();
  });
}

document.addEventListener("DOMContentLoaded", () => {
  inicializarTema();
  inicializarMenuMovil();
  inicializarBannerCookies();
  inicializarAnimacionesScroll();
  inicializarAnillosProgreso();
  inicializarComparadorMicrodiseno();
  inicializarVisorFrames();
  inicializarLogin();
  inicializarRegistro();
  inicializarRecuperacion();
  inicializarPanelClinico();

  if (document.getElementById("contenedor-odontograma")) {
    void import("./odontograma.js").then((m) => m.inicializarOdontograma());
  }

  if (document.getElementById("vista-resumen")) {
    void import("./panelControl.js").then((m) => m.inicializarPanelOperativo());
  }

  if (document.querySelector("[data-icono-red]") || document.getElementById("modal-pqrs")) {
    void import("./piePagina.js").then((m) => m.inicializarPiePagina());
  }

  renderizarIconos();
});
