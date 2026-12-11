interface FrameClinico {
  src: string;
  alt: string;
  descripcion: string;
}

const FRAMES_FLUJO_DIGITAL: readonly FrameClinico[] = [
  {
    src: "assets/imagenes/dsd-escaneo-previo.jpg",
    alt: "Escaneo intraoral 3D y grilla aurea",
    descripcion: "Frame 1 de 4: Escaneo intraoral 3D y proporcion aurea antes de la restauracion."
  },
  {
    src: "assets/imagenes/microdiseno-dental.jpg",
    alt: "Micro-diseno dental con carillas ceramicas",
    descripcion: "Frame 2 de 4: Calibracion de micro-diseno ceramico y armonia dental."
  },
  {
    src: "assets/imagenes/implantologia-3d.jpg",
    alt: "Implantologia guiada 3D y endodoncia",
    descripcion: "Frame 3 de 4: Planificacion 3D de implantes osteointegrados y rehabilitacion."
  },
  {
    src: "assets/imagenes/clinica-operatorio.jpg",
    alt: "Operatorio odontologico digital",
    descripcion: "Frame 4 de 4: Ejecucion en operatorio con trazabilidad de esterilizacion y WhatsApp."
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
  const botonesFrame = document.querySelectorAll<HTMLButtonElement>(".boton-frame");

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
    botonReproducir.textContent = reproduciendo ? "Pausar Animacion" : "Reanudar Animacion";
  });

  window.addEventListener("beforeunload", () => window.clearInterval(temporizador));
}
