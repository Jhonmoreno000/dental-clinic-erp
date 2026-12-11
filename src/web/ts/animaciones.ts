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
