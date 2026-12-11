const CLAVE_COOKIES = "clinica_dental_consentimiento_cookies";

export function inicializarBannerCookies(): void {
  if (localStorage.getItem(CLAVE_COOKIES)) return;

  const banner = document.createElement("aside");
  banner.className = "banner-cookies";
  banner.setAttribute("role", "dialog");
  banner.setAttribute("aria-label", "Consentimiento de cookies y privacidad");

  banner.innerHTML = `
    <div class="banner-cookies-contenido">
      <p>
        Utilizamos cookies tecnicas esenciales para seguridad de sesion y modo oscuro. Puede consultar nuestra
        <a href="privacidad.html" class="enlace-legal">Politica de Privacidad y Cookies</a> y
        <a href="terminos.html" class="enlace-legal">Terminos de Seguridad</a>.
      </p>
      <div class="banner-cookies-acciones">
        <button id="btn-cookies-esenciales" type="button" class="boton boton-secundario">Solo Esenciales</button>
        <button id="btn-cookies-aceptar" type="button" class="boton boton-primario">Aceptar Todas</button>
      </div>
    </div>
  `;

  document.body.appendChild(banner);

  document.getElementById("btn-cookies-esenciales")?.addEventListener("click", () => {
    guardarPreferencia("esenciales", banner);
  });

  document.getElementById("btn-cookies-aceptar")?.addEventListener("click", () => {
    guardarPreferencia("todas", banner);
  });
}

function guardarPreferencia(nivel: "esenciales" | "todas", banner: HTMLElement): void {
  localStorage.setItem(CLAVE_COOKIES, JSON.stringify({ nivel, fechaUtc: new Date().toISOString() }));
  banner.remove();
}
