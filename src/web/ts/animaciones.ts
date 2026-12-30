import { renderizarIconos } from "./iconos.js";

interface FrameClinico {
  src: string;
  alt: string;
  descripcion: string;
}

const FRAMES_FLUJO_DIGITAL: readonly FrameClinico[] = [
  {
    src: "assets/imagenes/dsd-escaneo-previo.jpg",
    alt: "Diagnostico clinico y escaneo digital 3D",
    descripcion: "Etapa 1 de 4: Diagnostico clinico y escaneo digital tridimensional."
  },
  {
    src: "assets/imagenes/microdiseno-dental.jpg",
    alt: "Diseno estetico y restauracion ceramica",
    descripcion: "Etapa 2 de 4: Planificacion de restauraciones ceramicas con proporciones naturales."
  },
  {
    src: "assets/imagenes/implantologia-3d.jpg",
    alt: "Planificacion de implantologia guiada 3D",
    descripcion: "Etapa 3 de 4: Cirugia e implantologia planificada con respaldo tomografico."
  },
  {
    src: "assets/imagenes/clinica-operatorio.jpg",
    alt: "Consultorio de Odontologia equipado",
    descripcion: "Etapa 4 de 4: Atencion en sala esterilizada con seguimiento automatico por WhatsApp."
  }
];

export function inicializarAnimacionesScroll(): void {
  const elementos = document.querySelectorAll<HTMLElement>(".revelar-scroll");
  if (elementos.length === 0) return;

  const observador = new IntersectionObserver(
    (entradas) => {
      for (const entrada of entradas) {
        if (entrada.isIntersecting) {
          entrada.target.classList.add("visible");
          observador.unobserve(entrada.target);
        }
      }
    },
    { threshold: 0.14 }
  );

  elementos.forEach((el) => observador.observe(el));
}

export function inicializarComparadorMicrodiseno(): void {
  const control = document.getElementById("control-comparador") as HTMLInputElement | null;
  const capaAntes = document.getElementById("capa-antes") as HTMLElement | null;

  if (!control || !capaAntes) return;

  const actualizarCorte = (): void => {
    const porcentaje = Number(control.value);
    capaAntes.style.clipPath = `inset(0 ${100 - porcentaje}% 0 0)`;
  };

  control.addEventListener("input", actualizarCorte);
  actualizarCorte();
}

export function inicializarVisorFrames(): void {
  const imagen = document.getElementById("imagen-frame-actual") as HTMLImageElement | null;
  const descripcion = document.getElementById("descripcion-frame");
  const botonReproducir = document.getElementById("boton-reproducir-frames");
  const botonesFrame = document.querySelectorAll<HTMLButtonElement>("#protocolo .boton-frame");

  if (!imagen || !descripcion || botonesFrame.length === 0) return;

  let indiceActual = 0;
  let reproduciendo = true;

  const mostrarFrame = (indice: number): void => {
    indiceActual = indice % FRAMES_FLUJO_DIGITAL.length;
    const frame = FRAMES_FLUJO_DIGITAL[indiceActual];
    imagen.src = frame.src;
    imagen.alt = frame.alt;
    descripcion.textContent = frame.descripcion;

    botonesFrame.forEach((btn, i) => btn.classList.toggle("activo", i === indiceActual));
  };

  botonesFrame.forEach((btn) => {
    btn.addEventListener("click", () => {
      const indice = Number(btn.dataset.frame ?? "0");
      mostrarFrame(indice);
    });
  });

  const temporizador = window.setInterval(() => {
    if (reproduciendo) mostrarFrame(indiceActual + 1);
  }, 3200);

  botonReproducir?.addEventListener("click", () => {
    reproduciendo = !reproduciendo;
    botonReproducir.textContent = reproduciendo ? "Pausar Recorrido" : "Reanudar Recorrido";
  });

  window.addEventListener("beforeunload", () => window.clearInterval(temporizador));
}

export function inicializarMenuMovil(): void {
  const boton = document.getElementById("boton-menu-movil");
  const menu = document.getElementById("menu-movil");
  if (!boton || !menu) return;

  boton.addEventListener("click", () => {
    const abierto = menu.classList.toggle("abierto");
    boton.setAttribute("aria-expanded", String(abierto));
    boton.innerHTML = `<i data-lucide="${abierto ? "x" : "menu"}" class="icono-lucide"></i>`;
    renderizarIconos();
  });

  menu.querySelectorAll("a").forEach((enlace) => {
    enlace.addEventListener("click", () => {
      menu.classList.remove("abierto");
      boton.setAttribute("aria-expanded", "false");
      boton.innerHTML = `<i data-lucide="menu" class="icono-lucide"></i>`;
      renderizarIconos();
    });
  });
}

export function inicializarAnillosProgreso(): void {
  const anillos = document.querySelectorAll<HTMLElement>(".anillo-progreso");
  if (anillos.length === 0) return;

  window.requestAnimationFrame(() => {
    anillos.forEach((anillo) => {
      const objetivo = anillo.dataset.objetivo ?? "0%";
      anillo.style.setProperty("--progreso-anillo", objetivo);
    });
  });
}
