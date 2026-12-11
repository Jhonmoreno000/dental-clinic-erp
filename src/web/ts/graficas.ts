export function renderizarGraficasFinancieras(ingresosMesActualMillones: number): void {
  animarProgreso((factor) => {
    dibujarGraficaProyeccion(ingresosMesActualMillones, factor);
    dibujarGraficaEspecialidades(factor);
  });
}

function animarProgreso(alDibujar: (factor: number) => void): void {
  const duracionMs = 700;
  const inicio = performance.now();

  const paso = (ahora: number): void => {
    const t = Math.min(1, (ahora - inicio) / duracionMs);
    const easeOut = 1 - Math.pow(1 - t, 3);
    alDibujar(easeOut);
    if (t < 1) window.requestAnimationFrame(paso);
  };

  window.requestAnimationFrame(paso);
}

function dibujarGraficaProyeccion(ingresosMesActualMillones: number, factor: number): void {
  const canvas = document.getElementById("grafica-proyeccion") as HTMLCanvasElement | null;
  if (!canvas) return;
  const ctx = canvas.getContext("2d");
  if (!ctx) return;

  const meses = ["Jul", "Ago", "Sep", "Oct", "Nov", "Dic"];
  const reales = [14.2, 16.0, 15.4, 17.8, 16.9, ingresosMesActualMillones];
  const proyeccion = [15.0, 16.5, 17.5, 19.0, 21.0, 24.0];

  ctx.clearRect(0, 0, canvas.width, canvas.height);

  const margenIzq = 48;
  const margenInf = 34;
  const anchoUtil = canvas.width - margenIzq - 24;
  const altoUtil = canvas.height - margenInf - 20;
  const maxValor = 26;
  const pasoX = anchoUtil / meses.length;

  ctx.font = "12px Segoe UI, sans-serif";
  ctx.fillStyle = "#64748b";
  ctx.strokeStyle = "rgba(148, 163, 184, 0.22)";

  for (let i = 0; i <= 4; i++) {
    const valor = (maxValor / 4) * i;
    const y = 20 + altoUtil - (valor / maxValor) * altoUtil;
    ctx.beginPath();
    ctx.moveTo(margenIzq, y);
    ctx.lineTo(canvas.width - 16, y);
    ctx.stroke();
    ctx.fillText(`$${valor.toFixed(0)}M`, 4, y + 4);
  }

  meses.forEach((mes, i) => {
    const xCentro = margenIzq + pasoX * i + pasoX / 2;
    const altoReal = ((reales[i] * factor) / maxValor) * altoUtil;
    const yReal = 20 + altoUtil - altoReal;

    const grad = ctx.createLinearGradient(0, yReal, 0, 20 + altoUtil);
    grad.addColorStop(0, "#14b8a6");
    grad.addColorStop(1, "#0f766e");
    ctx.fillStyle = grad;
    ctx.fillRect(xCentro - 16, yReal, 32, altoReal);

    ctx.fillStyle = "#64748b";
    ctx.fillText(mes, xCentro - 10, canvas.height - 10);
  });

  ctx.beginPath();
  ctx.strokeStyle = "#d97706";
  ctx.lineWidth = 3;
  proyeccion.forEach((valor, i) => {
    const x = margenIzq + pasoX * i + pasoX / 2;
    const y = 20 + altoUtil - ((valor * factor) / maxValor) * altoUtil;
    if (i === 0) ctx.moveTo(x, y);
    else ctx.lineTo(x, y);
  });
  ctx.stroke();
}

function dibujarGraficaEspecialidades(factor: number): void {
  const canvas = document.getElementById("grafica-especialidades") as HTMLCanvasElement | null;
  if (!canvas) return;
  const ctx = canvas.getContext("2d");
  if (!ctx) return;

  const datos: Array<{ nombre: string; porcentaje: number; color: string }> = [
    { nombre: "Implantologia 3D", porcentaje: 34, color: "#0d9488" },
    { nombre: "Micro-Diseno DSD", porcentaje: 28, color: "#d97706" },
    { nombre: "Endodoncia", porcentaje: 18, color: "#0284c7" },
    { nombre: "Ortodoncia", porcentaje: 12, color: "#059669" },
    { nombre: "Operatoria", porcentaje: 8, color: "#64748b" }
  ];

  ctx.clearRect(0, 0, canvas.width, canvas.height);
  ctx.font = "12px Segoe UI, sans-serif";

  datos.forEach((item, i) => {
    const y = 22 + i * 42;
    ctx.fillStyle = "#64748b";
    ctx.fillText(`${item.nombre} (${item.porcentaje}%)`, 8, y);

    ctx.fillStyle = "rgba(148, 163, 184, 0.2)";
    ctx.fillRect(8, y + 8, canvas.width - 24, 14);

    ctx.fillStyle = item.color;
    ctx.fillRect(8, y + 8, ((canvas.width - 24) * item.porcentaje * factor) / 40, 14);
  });
}
