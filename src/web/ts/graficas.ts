import { Chart, registerables } from "chart.js";

Chart.register(...registerables);
Chart.defaults.font.family = '"Source Sans 3", system-ui, sans-serif';

let graficaProyeccion: Chart | null = null;
let graficaEspecialidades: Chart | null = null;
let graficaConfirmacion: Chart | null = null;

function colorTextoTema(): string {
  const oscuro = document.documentElement.getAttribute("data-tema") === "oscuro";
  return oscuro ? "#b8c4c8" : "#526066";
}

function colorGrillaTema(): string {
  const oscuro = document.documentElement.getAttribute("data-tema") === "oscuro";
  return oscuro ? "rgba(184, 196, 200, 0.12)" : "rgba(27, 38, 44, 0.08)";
}

export function renderizarGraficasFinancieras(
  ingresosMesActualMillones: number,
  proyeccionMesActualMillones = 24.0
): void {
  renderizarProyeccionChartJs(ingresosMesActualMillones, proyeccionMesActualMillones);
  renderizarEspecialidadesChartJs();
  renderizarConfirmacionChartJs();
}

function renderizarProyeccionChartJs(ingresosDic: number, proyeccionDic: number): void {
  const canvas = document.getElementById("grafica-proyeccion") as HTMLCanvasElement | null;
  if (!canvas) return;

  graficaProyeccion?.destroy();
  const ctx = canvas.getContext("2d");
  if (!ctx) return;

  const gradiente = ctx.createLinearGradient(0, 0, 0, 260);
  gradiente.addColorStop(0, "rgba(47, 93, 80, 0.86)");
  gradiente.addColorStop(1, "rgba(47, 93, 80, 0.32)");

  graficaProyeccion = new Chart(ctx, {
    type: "bar",
    data: {
      labels: ["Jul", "Ago", "Sep", "Oct", "Nov", "Dic"],
      datasets: [
        {
          type: "bar",
          label: "Ingresos Cobrados (M COP)",
          data: [14.2, 16.0, 15.4, 17.8, 16.9, Number(ingresosDic.toFixed(2))],
          backgroundColor: gradiente,
          borderColor: "#2f5d50",
          borderWidth: 1,
          borderRadius: 8,
          barPercentage: 0.54
        },
        {
          type: "line",
          label: "Proyeccion Odontologo (M COP)",
          data: [15.0, 16.5, 17.5, 19.0, 21.0, Number(proyeccionDic.toFixed(2))],
          borderColor: "#9c7a4c",
          backgroundColor: "rgba(156, 122, 76, 0.1)",
          borderWidth: 2.8,
          tension: 0.34,
          pointRadius: 4.5,
          pointHoverRadius: 6.5,
          pointBackgroundColor: "#9c7a4c",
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
          labels: { color: colorTextoTema(), usePointStyle: true, padding: 14 }
        },
        tooltip: {
          callbacks: {
            label: (context) => `${context.dataset.label}: $${context.parsed.y}M COP`
          }
        }
      },
      scales: {
        x: { grid: { display: false }, ticks: { color: colorTextoTema() } },
        y: {
          beginAtZero: true,
          grid: { color: colorGrillaTema() },
          ticks: {
            color: colorTextoTema(),
            callback: (val) => `$${val}M`
          }
        }
      }
    }
  });
}

function renderizarEspecialidadesChartJs(): void {
  const canvas = document.getElementById("grafica-especialidades") as HTMLCanvasElement | null;
  if (!canvas) return;

  graficaEspecialidades?.destroy();
  const ctx = canvas.getContext("2d");
  if (!ctx) return;

  graficaEspecialidades = new Chart(ctx, {
    type: "doughnut",
    data: {
      labels: ["Implantologia 3D", "Diseno Estetico", "Endodoncia", "Ortodoncia", "Operatoria"],
      datasets: [
        {
          data: [34, 28, 18, 12, 8],
          backgroundColor: ["#2f5d50", "#9c7a4c", "#3e5c76", "#5c8374", "#7b8a8f"],
          borderWidth: 0,
          hoverOffset: 7
        }
      ]
    },
    options: {
      responsive: true,
      maintainAspectRatio: false,
      cutout: "64%",
      plugins: {
        legend: {
          position: "right",
          labels: { color: colorTextoTema(), usePointStyle: true, padding: 12 }
        },
        tooltip: {
          callbacks: {
            label: (context) => ` ${context.label}: ${context.parsed}% de ingresos`
          }
        }
      }
    }
  });
}

function renderizarConfirmacionChartJs(): void {
  const canvas = document.getElementById("grafica-confirmacion") as HTMLCanvasElement | null;
  if (!canvas) return;

  graficaConfirmacion?.destroy();
  const ctx = canvas.getContext("2d");
  if (!ctx) return;

  const gradArea = ctx.createLinearGradient(0, 0, 0, 220);
  gradArea.addColorStop(0, "rgba(62, 92, 118, 0.28)");
  gradArea.addColorStop(1, "rgba(62, 92, 118, 0.02)");

  graficaConfirmacion = new Chart(ctx, {
    type: "line",
    data: {
      labels: ["Lun", "Mar", "Mie", "Jue", "Vie", "Sab"],
      datasets: [
        {
          label: "Confirmacion WhatsApp (%)",
          data: [86, 89, 91, 90, 94, 92],
          borderColor: "#3e5c76",
          backgroundColor: gradArea,
          borderWidth: 2.5,
          tension: 0.36,
          fill: true,
          pointRadius: 4
        },
        {
          label: "Ocupacion de Sillones (%)",
          data: [78, 82, 85, 84, 91, 80],
          borderColor: "#2f5d50",
          borderWidth: 2.5,
          borderDash: [5, 5],
          tension: 0.36,
          fill: false,
          pointRadius: 4
        }
      ]
    },
    options: {
      responsive: true,
      maintainAspectRatio: false,
      plugins: {
        legend: {
          position: "top",
          labels: { color: colorTextoTema(), usePointStyle: true }
        }
      },
      scales: {
        x: { grid: { display: false }, ticks: { color: colorTextoTema() } },
        y: {
          min: 60,
          max: 100,
          grid: { color: colorGrillaTema() },
          ticks: { color: colorTextoTema(), callback: (v) => `${v}%` }
        }
      }
    }
  });
}
