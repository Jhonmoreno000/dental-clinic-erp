import { renderizarIconos } from "./iconos.js";

interface FrameClinico {
  src: string;
  alt: string;
  descripcion: string;
}

const FRAMES_FLUJO_DIGITAL: readonly FrameClinico[] = [
  {
    src: "assets/imagenes/etapa-diagnostico.jpg",
    alt: "Especialista revisando radiografía panorámica digital junto al paciente en Medellín",
    descripcion: "Etapa 01 de 04 — Registro fotográfico, escaneo óptico y evaluación periodontal."
  },
  {
    src: "assets/imagenes/etapa-diseno-estetico.jpg",
    alt: "Carillas cerámicas artesanales sobre vidrio esmerilado junto a guía de color",
    descripcion: "Etapa 02 de 04 — Encerado digital y prueba funcional de proporciones dentales."
  },
  {
    src: "assets/imagenes/etapa-implantologia-cbct.jpg",
    alt: "Sala de tomografía dental CBCT y guía quirúrgica impresa en resina transparente",
    descripcion: "Etapa 03 de 04 — Cirugía guiada por tomografía CBCT y guías impresas en 3D."
  },
  {
    src: "assets/imagenes/etapa-bioseguridad.jpg",
    alt: "Central de esterilización con autoclave Clase B y bolsas estériles selladas",
    descripcion: "Etapa 04 de 04 — Ejecución bajo lote estéril trazable y control de seguimiento."
  }
];

function prefiereMovimientoReducido(): boolean {
  return window.matchMedia?.("(prefers-reduced-motion: reduce)").matches ?? false;
}

export function inicializarAnimacionesScroll(): void {
  const elementos = document.querySelectorAll<HTMLElement>(".revelar-scroll");
  if (elementos.length === 0) return;

  if (prefiereMovimientoReducido() || typeof IntersectionObserver === "undefined") {
    elementos.forEach((el) => el.classList.add("visible"));
    return;
  }

  const revelarHasta = (limiteY: number): void => {
    elementos.forEach((el) => {
      if (el.classList.contains("visible")) return;
      if (el.getBoundingClientRect().top <= limiteY) {
        el.classList.add("visible");
      }
    });
  };

  revelarHasta(window.innerHeight + 80);

  const observador = new IntersectionObserver(
    (entradas) => {
      for (const entrada of entradas) {
        if (entrada.isIntersecting) {
          entrada.target.classList.add("visible");
          observador.unobserve(entrada.target);
        }
      }
    },
    { threshold: 0.04, rootMargin: "0px 0px 100px 0px" }
  );

  elementos.forEach((el) => {
    if (!el.classList.contains("visible")) observador.observe(el);
  });

  const revelarPorAncla = (): void => {
    const hash = window.location.hash;
    if (!hash || hash.length < 2) return;
    const objetivo = document.getElementById(hash.slice(1));
    if (!objetivo) return;
    objetivo.querySelectorAll(".revelar-scroll").forEach((el) => el.classList.add("visible"));
    revelarHasta(objetivo.getBoundingClientRect().bottom + window.innerHeight);
  };

  window.addEventListener("hashchange", revelarPorAncla);
  document.querySelectorAll<HTMLAnchorElement>('a[href^="#"]').forEach((enlace) => {
    enlace.addEventListener("click", () => window.setTimeout(revelarPorAncla, 60));
  });
  window.addEventListener("scroll", () => revelarHasta(window.innerHeight + 120), { passive: true });
}

export function inicializarComparadorMicrodiseno(): void {
  const control = document.getElementById("control-comparador") as HTMLInputElement | null;
  const capaAntes = document.getElementById("capa-antes") as HTMLElement | null;
  const contenedor = document.querySelector<HTMLElement>(".comparador-dsd");

  if (!control || !capaAntes) return;

  const aplicarPorcentaje = (valor: number): void => {
    const seguro = Math.max(0, Math.min(100, Math.round(valor)));
    control.value = String(seguro);
    capaAntes.style.clipPath = `inset(0 ${100 - seguro}% 0 0)`;
    contenedor?.style.setProperty("--posicion-comparador", `${seguro}%`);
  };

  control.addEventListener("input", () => aplicarPorcentaje(Number(control.value)));

  if (contenedor) {
    let arrastrando = false;
    const actualizar = (clienteX: number): void => {
      const rect = contenedor.getBoundingClientRect();
      if (rect.width <= 0) return;
      aplicarPorcentaje(((clienteX - rect.left) / rect.width) * 100);
    };
    contenedor.addEventListener("pointerdown", (e) => {
      arrastrando = true;
      contenedor.setPointerCapture?.(e.pointerId);
      actualizar(e.clientX);
    });
    contenedor.addEventListener("pointermove", (e) => {
      if (arrastrando) actualizar(e.clientX);
    });
    const soltar = (e: PointerEvent): void => {
      arrastrando = false;
      contenedor.releasePointerCapture?.(e.pointerId);
    };
    contenedor.addEventListener("pointerup", soltar);
    contenedor.addEventListener("pointercancel", soltar);
  }

  aplicarPorcentaje(Number(control.value || "50"));
}

export function inicializarVisorFrames(): void {
  const imagen = document.getElementById("imagen-frame-actual") as HTMLImageElement | null;
  const descripcion = document.getElementById("descripcion-frame");
  const botonReproducir = document.getElementById("boton-reproducir-frames");
  const barraProgreso = document.getElementById("barra-progreso-frame");
  const botonesFrame = document.querySelectorAll<HTMLButtonElement>("#flujo-digital [data-frame]");

  if (!imagen || !descripcion || botonesFrame.length === 0) return;

  let indiceActual = 0;
  let reproduciendo = !prefiereMovimientoReducido();

  const sincronizarBoton = (): void => {
    if (!botonReproducir) return;
    botonReproducir.setAttribute("aria-pressed", String(!reproduciendo));
    botonReproducir.innerHTML = reproduciendo
      ? `<i data-lucide="pause" class="icono-sm" aria-hidden="true"></i><span>Pausar secuencia</span>`
      : `<i data-lucide="play" class="icono-sm" aria-hidden="true"></i><span>Reanudar secuencia</span>`;
    renderizarIconos();
  };

  const mostrarFrame = (indice: number): void => {
    const total = FRAMES_FLUJO_DIGITAL.length;
    indiceActual = ((indice % total) + total) % total;
    const frame = FRAMES_FLUJO_DIGITAL[indiceActual];
    imagen.src = frame.src;
    imagen.alt = frame.alt;
    descripcion.textContent = frame.descripcion;

    botonesFrame.forEach((btn, i) => {
      const activo = i === indiceActual;
      btn.classList.toggle("activo", activo);
      btn.setAttribute("aria-pressed", String(activo));
    });

    if (barraProgreso) {
      barraProgreso.style.width = `${((indiceActual + 1) / total) * 100}%`;
    }
  };

  let temporizador = 0;
  const reiniciarTemporizador = (): void => {
    window.clearInterval(temporizador);
    temporizador = window.setInterval(() => {
      if (reproduciendo) mostrarFrame(indiceActual + 1);
    }, 4600);
  };

  botonesFrame.forEach((btn) => {
    btn.addEventListener("click", () => {
      mostrarFrame(Number(btn.dataset.frame ?? "0"));
      reiniciarTemporizador();
    });
    btn.addEventListener("keydown", (evento) => {
      if (evento.key === "ArrowRight") {
        evento.preventDefault();
        mostrarFrame(indiceActual + 1);
        reiniciarTemporizador();
      } else if (evento.key === "ArrowLeft") {
        evento.preventDefault();
        mostrarFrame(indiceActual - 1);
        reiniciarTemporizador();
      }
    });
  });

  botonReproducir?.addEventListener("click", () => {
    reproduciendo = !reproduciendo;
    if (reproduciendo) reiniciarTemporizador();
    sincronizarBoton();
  });

  window.addEventListener("beforeunload", () => window.clearInterval(temporizador));
  mostrarFrame(0);
  reiniciarTemporizador();
  sincronizarBoton();
}

export function inicializarMenuMovil(): void {
  const boton = document.getElementById("boton-menu-movil");
  const menu = document.getElementById("menu-movil");
  if (!boton || !menu) return;

  const establecerEstado = (abierto: boolean): void => {
    menu.classList.toggle("abierto", abierto);
    boton.setAttribute("aria-expanded", String(abierto));
    boton.setAttribute("aria-label", abierto ? "Cerrar menú" : "Abrir menú");
    boton.innerHTML = `<i data-lucide="${abierto ? "x" : "menu"}" class="icono-lucide" aria-hidden="true"></i>`;
    renderizarIconos();
  };

  boton.addEventListener("click", () => establecerEstado(!menu.classList.contains("abierto")));
  menu.querySelectorAll("a").forEach((enlace) => enlace.addEventListener("click", () => establecerEstado(false)));
  document.addEventListener("keydown", (e) => {
    if (e.key === "Escape" && menu.classList.contains("abierto")) establecerEstado(false);
  });
}

export function inicializarScrollSpy(): void {
  const enlaces = document.querySelectorAll<HTMLAnchorElement>('.enlaces-nav a[href^="#"]');
  if (enlaces.length === 0 || typeof IntersectionObserver === "undefined") return;

  const secciones = Array.from(enlaces)
    .map((a) => document.getElementById(a.getAttribute("href")?.slice(1) ?? ""))
    .filter((s): s is HTMLElement => s !== null);

  const observador = new IntersectionObserver(
    (entradas) => {
      for (const entrada of entradas) {
        if (!entrada.isIntersecting) continue;
        enlaces.forEach((a) => a.classList.toggle("activo", a.getAttribute("href") === `#${entrada.target.id}`));
      }
    },
    { rootMargin: "-30% 0px -55% 0px", threshold: 0 }
  );

  secciones.forEach((s) => observador.observe(s));
}

export function inicializarEstadoHorario(): void {
  const badge = document.getElementById("estado-horario-clinica");
  if (!badge) return;

  const ahora = new Date();
  const dia = ahora.getDay();
  const minutos = ahora.getHours() * 60 + ahora.getMinutes();

  const abiertoEntreSemana = dia >= 1 && dia <= 5 && minutos >= 7 * 60 + 30 && minutos < 19 * 60;
  const abiertoSabado = dia === 6 && minutos >= 8 * 60 && minutos < 14 * 60;
  const abierto = abiertoEntreSemana || abiertoSabado;

  badge.classList.toggle("abierto", abierto);
  badge.classList.toggle("cerrado", !abierto);
  badge.textContent = abierto ? "Abierto ahora · Lun–Vie 07:30–19:00" : "Cerrado en este momento · Agenda digital disponible";
}

export function inicializarAnillosProgreso(): void {
  const anillos = document.querySelectorAll<HTMLElement>(".anillo-progreso");
  if (anillos.length === 0) return;
  window.requestAnimationFrame(() => {
    anillos.forEach((anillo) => {
      anillo.style.setProperty("--progreso-anillo", anillo.dataset.objetivo ?? "0%");
    });
  });
}
