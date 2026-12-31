import "@fontsource/cormorant-garamond/500.css";
import "@fontsource/cormorant-garamond/500-italic.css";
import "@fontsource/cormorant-garamond/600.css";
import "@fontsource/cormorant-garamond/600-italic.css";
import "@fontsource/cormorant-garamond/700.css";
import "@fontsource/inter/400.css";
import "@fontsource/inter/500.css";
import "@fontsource/inter/600.css";
import "@fontsource/inter/700.css";
import "notyf/notyf.min.css";

import {
  inicializarAnillosProgreso,
  inicializarAnimacionesScroll,
  inicializarComparadorMicrodiseno,
  inicializarEstadoHorario,
  inicializarMenuMovil,
  inicializarScrollSpy,
  inicializarVisorFrames
} from "./animaciones.js";
import {
  type DesafioHumanoApi,
  guardarSesionJwt,
  iniciarSesionApi,
  listarOdontologosApi,
  listarProcedimientosApi,
  obtenerDesafioHumanoApi,
  type ProcedimientoCatalogoApi,
  registrarUsuarioApi,
  restablecerContrasenaApi,
  solicitarRecuperacionApi
} from "./clienteApi.js";
import { inicializarBannerCookies } from "./cookies.js";
import { renderizarIconos } from "./iconos.js";
import { notificarAlerta, notificarExito, notificarInfo } from "./notificaciones.js";
import { escaparHtml } from "./seguridadHtml.js";
import { inicializarTema } from "./tema.js";
import { formatearMonedaCop } from "./utilidades.js";

function establecerCargaBoton(form: HTMLFormElement, cargando: boolean): void {
  const boton = form.querySelector<HTMLButtonElement>('button[type="submit"]');
  if (!boton) return;
  boton.disabled = cargando;
  boton.classList.toggle("cargando", cargando);
}

function inicializarBotonesVerClave(): void {
  document.querySelectorAll<HTMLButtonElement>(".boton-ver-clave").forEach((btn) => {
    btn.addEventListener("click", () => {
      const targetId = btn.dataset.toggleClave;
      if (!targetId) return;
      const input = document.getElementById(targetId) as HTMLInputElement | null;
      if (!input) return;
      const mostrar = input.type === "password";
      input.type = mostrar ? "text" : "password";
      btn.setAttribute("aria-label", mostrar ? "Ocultar contraseña" : "Mostrar contraseña");
      btn.setAttribute("aria-pressed", String(mostrar));
      btn.innerHTML = `<i data-lucide="${mostrar ? "eye-off" : "eye"}" class="icono-lucide" aria-hidden="true"></i>`;
      renderizarIconos();
    });
  });
}

function calcularNivelFortaleza(clave: string): number {
  let puntaje = 0;
  if (clave.length >= 8) puntaje++;
  if (/[A-Z]/.test(clave) && /[a-z]/.test(clave)) puntaje++;
  if (/\d/.test(clave)) puntaje++;
  if (/[^A-Za-z0-9]/.test(clave)) puntaje++;
  return puntaje;
}

function inicializarMedidorFortaleza(): void {
  const pares = [
    { inputId: "reg-clave", barraId: "reg-fortaleza-relleno", textoId: "reg-fortaleza-texto" },
    { inputId: "rec-nueva-clave", barraId: "rec-fortaleza-relleno", textoId: "rec-fortaleza-texto" }
  ];
  const etiquetas = ["Sin clave", "Débil", "Regular", "Buena", "Segura"];

  pares.forEach(({ inputId, barraId, textoId }) => {
    const input = document.getElementById(inputId) as HTMLInputElement | null;
    const barra = document.getElementById(barraId);
    const texto = document.getElementById(textoId);
    if (!input || !barra || !texto) return;
    input.addEventListener("input", () => {
      const nivel = input.value.length === 0 ? 0 : calcularNivelFortaleza(input.value);
      barra.className = `barra-fortaleza-relleno${nivel > 0 ? ` nivel-${nivel}` : ""}`;
      texto.textContent = etiquetas[nivel];
    });
  });
}

async function inicializarDirectorioYArancelPublico(): Promise<void> {
  const contMedicos = document.getElementById("lista-especialistas-api");
  const contArancel = document.getElementById("tabla-arancel-cuerpo");
  const contFiltros = document.getElementById("filtros-especialidades-api");
  if (!contMedicos && !contArancel) return;

  if (contMedicos) {
    try {
      const medicos = await listarOdontologosApi();
      contMedicos.innerHTML = medicos
        .map(
          (m) => `
          <div class="fila-especialista">
            <div>
              <strong>${escaparHtml(m.nombreCompleto)}</strong>
              <span class="especialidad-med">${escaparHtml(m.especialidad)}</span>
            </div>
            <span class="registro-medico">${escaparHtml(m.registroProfesional)}</span>
          </div>`
        )
        .join("");
    } catch {
      contMedicos.innerHTML = `<p class="celda-subtexto" style="padding: 1.25rem 0;">Directorio médico temporalmente sin conexión con el servidor clínico.</p>`;
    }
  }

  if (contArancel) {
    let catalogo: ProcedimientoCatalogoApi[] = [];
    const renderizar = (filtro: string): void => {
      const filas = catalogo.filter((p) => filtro === "Todas" || p.especialidad === filtro);
      if (filas.length === 0) {
        contArancel.innerHTML = `<p class="celda-subtexto" style="padding: 1.25rem 0;">Sin procedimientos para esta categoría.</p>`;
        return;
      }
      contArancel.innerHTML = filas
        .map(
          (p) => `
          <div class="fila-arancel">
            <span class="codigo-estandar">${escaparHtml(p.codigoEstandar)}</span>
            <div class="nombre-proc">
              <strong>${escaparHtml(p.nombre)}</strong>
              <span>${p.requiereConsentimiento ? "Requiere consentimiento informado firmado" : "Evaluación ambulatoria directa"}</span>
            </div>
            <span style="font-size: 0.85rem; color: var(--color-texto-secundario);">${escaparHtml(p.especialidad)}</span>
            <span class="mono" style="font-size: 0.8rem;">${p.duracionBaseMin} min</span>
            <span class="valor-moneda" style="font-size: 0.86rem; font-weight: 500;">${formatearMonedaCop(p.tarifaBase)}</span>
            <a href="registro.html" class="enlace-editorial" style="font-size: 0.82rem; justify-self: end;">Agendar</a>
          </div>`
        )
        .join("");
    };

    try {
      catalogo = await listarProcedimientosApi();
      const especialidades = ["Todas", ...Array.from(new Set(catalogo.map((p) => p.especialidad)))];
      if (contFiltros) {
        contFiltros.innerHTML = especialidades
          .map(
            (esp, idx) =>
              `<button type="button" class="boton-frame${idx === 0 ? " activo" : ""}" data-filtro-esp="${escaparHtml(esp)}" aria-pressed="${idx === 0}">${escaparHtml(esp)}</button>`
          )
          .join("");
        contFiltros.querySelectorAll<HTMLButtonElement>("[data-filtro-esp]").forEach((btn) => {
          btn.addEventListener("click", () => {
            const val = btn.dataset.filtroEsp ?? "Todas";
            contFiltros.querySelectorAll("[data-filtro-esp]").forEach((b) => {
              const act = b === btn;
              b.classList.toggle("activo", act);
              b.setAttribute("aria-pressed", String(act));
            });
            renderizar(val);
          });
        });
      }
      renderizar("Todas");
    } catch {
      contArancel.innerHTML = `<p class="celda-subtexto" style="padding: 1.5rem 0;">El arancel se consulta directamente desde el sistema clínico. Por el momento no fue posible cargar las tarifas vigentes; intenta nuevamente en unos minutos o comunícate por WhatsApp.</p>`;
    }
  }
}

function inicializarLogin(): void {
  const formulario = document.getElementById("formulario-login") as HTMLFormElement | null;
  if (!formulario) return;

  const mensaje = document.getElementById("mensaje-login");
  if (new URLSearchParams(window.location.search).get("expirada") === "1" && mensaje) {
    mensaje.textContent = "Tu sesión expiró. Ingresa nuevamente para continuar.";
    mensaje.classList.add("error");
  }

  formulario.addEventListener("submit", async (evento) => {
    evento.preventDefault();
    const correo = (document.getElementById("correo") as HTMLInputElement).value.trim();
    const contrasena = (document.getElementById("contrasena") as HTMLInputElement).value;

    if (mensaje) {
      mensaje.classList.remove("error");
      mensaje.textContent = "Verificando credenciales en el servidor…";
    }
    establecerCargaBoton(formulario, true);

    try {
      const sesion = await iniciarSesionApi(correo, contrasena);
      guardarSesionJwt(sesion);
      if (mensaje) mensaje.textContent = `Acceso autorizado para ${sesion.nombreCompleto}. Redirigiendo…`;
      notificarExito(`Bienvenido, ${sesion.nombreCompleto}.`);
      window.setTimeout(() => { window.location.href = "panel.html"; }, 300);
    } catch (error) {
      const detalle = error instanceof Error ? error.message : "Credenciales inválidas.";
      if (mensaje) {
        mensaje.classList.add("error");
        mensaje.textContent = detalle.includes("Failed to fetch")
          ? "No fue posible conectar con el servicio clínico en este momento. Intenta nuevamente en unos minutos."
          : detalle;
      }
      notificarAlerta("No fue posible iniciar sesión.");
    } finally {
      establecerCargaBoton(formulario, false);
    }
  });
}

function inicializarRegistro(): void {
  const formulario = document.getElementById("formulario-registro") as HTMLFormElement | null;
  if (!formulario) return;

  const preguntaEl = document.getElementById("reg-pregunta-desafio");
  const respuestaInput = document.getElementById("reg-respuesta-desafio") as HTMLInputElement | null;
  const btnRefrescar = document.getElementById("btn-refrescar-desafio-reg");
  let desafioActual: DesafioHumanoApi | null = null;

  const cargarDesafio = async (reintento = false): Promise<void> => {
    if (preguntaEl) preguntaEl.textContent = "Cargando…";
    if (btnRefrescar) btnRefrescar.textContent = "Cambiar pregunta";
    if (respuestaInput) respuestaInput.value = "";
    try {
      desafioActual = await obtenerDesafioHumanoApi("registro");
      if (preguntaEl) preguntaEl.textContent = desafioActual.pregunta;
    } catch {
      if (!reintento) {
        window.setTimeout(() => { void cargarDesafio(true); }, 1200);
        return;
      }
      desafioActual = null;
      if (preguntaEl) preguntaEl.textContent = "API clínica detenida (puerto 5094)";
      if (btnRefrescar) btnRefrescar.textContent = "Reintentar";
    }
  };

  void cargarDesafio();
  btnRefrescar?.addEventListener("click", () => { void cargarDesafio(); });

  formulario.addEventListener("submit", async (evento) => {
    evento.preventDefault();
    const nombre = (document.getElementById("reg-nombre") as HTMLInputElement).value.trim();
    const correo = (document.getElementById("reg-correo") as HTMLInputElement).value.trim();
    const whatsapp = (document.getElementById("reg-whatsapp") as HTMLInputElement).value.trim();
    const clave = (document.getElementById("reg-clave") as HTMLInputElement).value;
    const confirmar = (document.getElementById("reg-confirmar") as HTMLInputElement).value;
    const campoTrampa = (document.getElementById("reg-sitio-web") as HTMLInputElement | null)?.value ?? "";
    const respuestaDesafio = respuestaInput?.value.trim() ?? "";
    const mensaje = document.getElementById("mensaje-registro");

    if (clave !== confirmar) {
      if (mensaje) {
        mensaje.classList.add("error");
        mensaje.textContent = "Las contraseñas no coinciden.";
      }
      notificarAlerta("Las contraseñas ingresadas no coinciden.");
      (document.getElementById("reg-confirmar") as HTMLInputElement).focus();
      return;
    }

    if (!desafioActual) {
      if (mensaje) {
        mensaje.classList.add("error");
        mensaje.textContent = "No fue posible cargar la verificación de seguridad. Intenta recargar la pregunta.";
      }
      await cargarDesafio();
      return;
    }

    if (mensaje) {
      mensaje.classList.remove("error");
      mensaje.textContent = "Creando tu cuenta de paciente…";
    }
    establecerCargaBoton(formulario, true);

    try {
      const sesion = await registrarUsuarioApi({
        nombreCompleto: nombre,
        correo,
        contrasena: clave,
        telefonoWhatsapp: whatsapp,
        desafioId: desafioActual.desafioId,
        desafioEmitidoEn: desafioActual.emitidoEnUnix,
        desafioFirma: desafioActual.firmaHmac,
        respuestaDesafio,
        campoTrampa
      });
      guardarSesionJwt(sesion);
      notificarExito(`Cuenta creada para ${sesion.nombreCompleto}.`);
      window.setTimeout(() => { window.location.href = "panel.html"; }, 350);
    } catch (error) {
      const detalle = error instanceof Error ? error.message : "No fue posible registrar la cuenta.";
      if (mensaje) {
        mensaje.classList.add("error");
        mensaje.textContent = detalle;
      }
      notificarAlerta(detalle);
      await cargarDesafio();
    } finally {
      establecerCargaBoton(formulario, false);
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
    if (mensaje) {
      mensaje.classList.remove("error");
      mensaje.textContent = "Enviando código de verificación…";
    }
    establecerCargaBoton(paso1, true);

    try {
      const respuesta = await solicitarRecuperacionApi(correoSolicitado);
      paso2.style.display = "block";
      if (mensaje) mensaje.textContent = respuesta.mensaje;
      notificarInfo("Revisa tu correo electrónico para obtener el código.");
    } catch (error) {
      const detalle = error instanceof Error ? error.message : "Error al solicitar el código.";
      if (mensaje) {
        mensaje.classList.add("error");
        mensaje.textContent = detalle;
      }
      notificarAlerta(detalle);
    } finally {
      establecerCargaBoton(paso1, false);
    }
  });

  paso2.addEventListener("submit", async (evento) => {
    evento.preventDefault();
    const codigo = (document.getElementById("rec-codigo") as HTMLInputElement).value.trim();
    const nuevaClave = (document.getElementById("rec-nueva-clave") as HTMLInputElement).value;
    establecerCargaBoton(paso2, true);

    try {
      await restablecerContrasenaApi(correoSolicitado, codigo, nuevaClave);
      if (mensaje) mensaje.textContent = "Contraseña actualizada. Redirigiendo al inicio de sesión…";
      notificarExito("Contraseña restablecida correctamente.");
      window.setTimeout(() => { window.location.href = "login.html"; }, 700);
    } catch (error) {
      const detalle = error instanceof Error ? error.message : "Código inválido o expirado.";
      if (mensaje) {
        mensaje.classList.add("error");
        mensaje.textContent = detalle;
      }
      notificarAlerta(detalle);
    } finally {
      establecerCargaBoton(paso2, false);
    }
  });
}

document.addEventListener("DOMContentLoaded", () => {
  inicializarTema();
  inicializarMenuMovil();
  inicializarBannerCookies();
  inicializarAnimacionesScroll();
  inicializarScrollSpy();
  inicializarEstadoHorario();
  inicializarAnillosProgreso();
  inicializarComparadorMicrodiseno();
  inicializarVisorFrames();
  inicializarBotonesVerClave();
  inicializarMedidorFortaleza();
  inicializarLogin();
  inicializarRegistro();
  inicializarRecuperacion();
  void inicializarDirectorioYArancelPublico();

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
