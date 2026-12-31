import { Chart, registerables } from "chart.js";

Chart.register(...registerables);
Chart.defaults.font.family = '"Inter", system-ui, sans-serif';

export interface DatosGraficasReales {
  serieEtiquetas: string[];
  serieIngresos: number[];
  serieProyeccion: number[];
  distribucionLabels: string[];
  distribucionValores: number[];
}

let graficaProyeccion: Chart | null = null;
let graficaEspecialidades: Chart | null = null;
let ultimoDatos: DatosGraficasReales | null = null;
let resizeRegistrado = false;
let timerResize: number | undefined;

function esTemaOscuro(): boolean {
  return document.documentElement.getAttribute("data-tema") === "oscuro";
}

function colorTexto(): string {
  return esTemaOscuro() ? "#a3bacf" : "#425b73";
}

function colorGrilla(): string {
  return esTemaOscuro() ? "rgba(240, 245, 250, 0.08)" : "rgba(15, 39, 64, 0.08)";
}

export function renderizarGraficasFinancieras(datos: DatosGraficasReales): void {
  ultimoDatos = datos;
  renderizarProyeccion(datos);
  renderizarEspecialidades(datos);

  if (!resizeRegistrado) {
    resizeRegistrado = true;
    window.addEventListener("resize", () => {
      window.clearTimeout(timerResize);
      timerResize = window.setTimeout(() => {
        if (ultimoDatos) renderizarEspecialidades(ultimoDatos);
      }, 180);
    });
  }
}

function renderizarProyeccion(datos: DatosGraficasReales): void {
  const canvas = document.getElementById("grafica-proyeccion") as HTMLCanvasElement | null;
  if (!canvas) return;

  graficaProyeccion?.destroy();
  const ctx = canvas.getContext("2d");
  if (!ctx) return;

  const oscuro = esTemaOscuro();
  const barra = oscuro ? "#3b82b0" : "#164e73";
  const linea = oscuro ? "#6ebac0" : "#2a7886";

  graficaProyeccion = new Chart(ctx, {
    type: "bar",
    data: {
      labels: datos.serieEtiquetas,
      datasets: [
        {
          type: "bar",
          label: "Ingresos cobrados (M COP)",
          data: datos.serieIngresos,
          backgroundColor: barra,
          borderRadius: 2,
          barPercentage: 0.52
        },
        {
          type: "line",
          label: "Proyección agenda (M COP)",
          data: datos.serieProyeccion,
          borderColor: linea,
          borderWidth: 2,
          tension: 0.25,
          pointRadius: 3.5,
          pointBackgroundColor: linea,
          fill: false
        }
      ]
    },
    options: {
      responsive: true,
      maintainAspectRatio: false,
      interaction: { mode: "index", intersect: false },
      plugins: {
        legend: {
          position: "top",
          labels: { color: colorTexto(), usePointStyle: true, padding: 16, boxWidth: 8 }
        },
        tooltip: {
          callbacks: {
            label: (c) => `${c.dataset.label}: $${c.parsed.y}M COP`
          }
        }
      },
      scales: {
        x: { grid: { display: false }, ticks: { color: colorTexto() } },
        y: {
          beginAtZero: true,
          grid: { color: colorGrilla() },
          ticks: { color: colorTexto(), callback: (v) => `$${v}M` }
        }
      }
    }
  });
}

function renderizarEspecialidades(datos: DatosGraficasReales): void {
  const canvas = document.getElementById("grafica-especialidades") as HTMLCanvasElement | null;
  if (!canvas) return;

  graficaEspecialidades?.destroy();
  const ctx = canvas.getContext("2d");
  if (!ctx) return;

  const oscuro = esTemaOscuro();
  const enMovil = window.innerWidth < 768;
  const tieneDatos = datos.distribucionValores.some((v) => v > 0);

  const labels = tieneDatos ? datos.distribucionLabels : ["Sin registros aún"];
  const valores = tieneDatos ? datos.distribucionValores : [100];
  const colores = tieneDatos
    ? oscuro
      ? ["#76b8de", "#6ebac0", "#5594bf", "#8f96d4", "#6b859e"]
      : ["#164e73", "#2a7886", "#4b8cb5", "#5c63a2", "#7e95ab"]
    : [oscuro ? "#20364d" : "#d8e3ec"];

  graficaEspecialidades = new Chart(ctx, {
    type: "doughnut",
    data: {
      labels,
      datasets: [
        {
          data: valores,
          backgroundColor: colores,
          borderWidth: 2,
          borderColor: oscuro ? "#112030" : "#ffffff"
        }
      ]
    },
    options: {
      responsive: true,
      maintainAspectRatio: false,
      cutout: "66%",
      plugins: {
        legend: {
          position: enMovil ? "bottom" : "right",
          labels: { color: colorTexto(), usePointStyle: true, padding: 12, boxWidth: 8 }
        },
        tooltip: {
          callbacks: {
            label: (c) => (tieneDatos ? ` ${c.label}: ${c.parsed}%` : " Sin movimientos facturados")
          }
        }
      }
    }
  });
}
