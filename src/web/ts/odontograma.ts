import {
  eliminarHallazgoOdontogramaApi,
  type HallazgoOdontogramaApi,
  limpiarOdontogramaApi,
  listarOdontogramaApi,
  type PacienteApiResumen,
  registrarHallazgoOdontogramaApi
} from "./clienteApi.js";
import { renderizarIconos } from "./iconos.js";
import { notificarAlerta, notificarExito, notificarInfo } from "./notificaciones.js";
import { escaparHtml } from "./seguridadHtml.js";
import type { CondicionDental, SuperficieDental } from "./utilidades.js";

const CUADRANTE_1: readonly number[] = [18, 17, 16, 15, 14, 13, 12, 11];
const CUADRANTE_2: readonly number[] = [21, 22, 23, 24, 25, 26, 27, 28];
const CUADRANTE_4: readonly number[] = [48, 47, 46, 45, 44, 43, 42, 41];
const CUADRANTE_3: readonly number[] = [31, 32, 33, 34, 35, 36, 37, 38];

const ETIQUETA_CONDICION: Record<CondicionDental, string> = {
  CARIES: "Caries",
  RESINA: "Resina",
  CARILLA: "Carilla",
  ENDODONCIA: "Endodoncia",
  IMPLANTE: "Implante",
  CORONA: "Corona",
  AUSENTE: "Ausente"
};

const COLOR_CONDICION: Record<CondicionDental, string> = {
  CARIES: "var(--odo-caries)",
  RESINA: "var(--odo-resina)",
  CARILLA: "var(--odo-carilla)",
  ENDODONCIA: "var(--odo-endodoncia)",
  IMPLANTE: "var(--odo-implante)",
  CORONA: "var(--odo-corona)",
  AUSENTE: "var(--odo-ausente)"
};

let herramientaActiva: CondicionDental | "BORRAR" = "CARIES";
let pacienteActivoId = "";
let dienteModalActual = 0;
let arcadaActiva: "completa" | "superior" | "inferior" = "completa";
let hallazgosActuales: HallazgoOdontogramaApi[] = [];
let pacientesCatalogo: PacienteApiResumen[] = [];
let inicializado = false;

function mapaPorDiente(fdi: number): {
  caras: Partial<Record<Exclude<SuperficieDental, "COMPLETO">, CondicionDental>>;
  completo: CondicionDental | null;
} {
  const caras: Partial<Record<Exclude<SuperficieDental, "COMPLETO">, CondicionDental>> = {};
  let completo: CondicionDental | null = null;
  for (const h of hallazgosActuales) {
    if (h.codigoDienteFdi !== fdi) continue;
    const cond = h.codigoCondicion as CondicionDental;
    if (h.superficie === "COMPLETO") completo = cond;
    else caras[h.superficie as Exclude<SuperficieDental, "COMPLETO">] = cond;
  }
  return { caras, completo };
}

function claseCara(estado: ReturnType<typeof mapaPorDiente>, sup: Exclude<SuperficieDental, "COMPLETO">): string {
  const cond = estado.caras[sup] ?? estado.completo;
  return cond ? `cara-dental estado-${cond}` : "cara-dental";
}

function crearDiente(fdi: number): HTMLElement {
  const mapa = mapaPorDiente(fdi);
  const tiene = hallazgosActuales.some((h) => h.codigoDienteFdi === fdi);

  const card = document.createElement("div");
  card.className = `diente-card${tiene ? " con-hallazgo" : ""}`;
  card.dataset.dienteCard = String(fdi);

  let overlay = "";
  if (mapa.completo === "AUSENTE") {
    overlay = `<line x1="6" y1="6" x2="34" y2="34" stroke="#0f2740" stroke-width="3" stroke-linecap="round"/><line x1="34" y1="6" x2="6" y2="34" stroke="#0f2740" stroke-width="3" stroke-linecap="round"/>`;
  } else if (mapa.completo === "IMPLANTE") {
    overlay = `<circle cx="20" cy="20" r="6" fill="none" stroke="#ffffff" stroke-width="2.2"/><line x1="20" y1="10" x2="20" y2="30" stroke="#ffffff" stroke-width="1.8"/>`;
  } else if (mapa.completo === "ENDODONCIA") {
    overlay = `<polygon points="20,9 29,29 11,29" fill="none" stroke="#0f2740" stroke-width="2"/>`;
  } else if (mapa.completo === "CORONA") {
    overlay = `<circle cx="20" cy="20" r="14" fill="none" stroke="#ffffff" stroke-width="2.2" stroke-dasharray="4 2"/>`;
  }

  const derecho = fdi < 20 || (fdi >= 40 && fdi < 50);
  const supIzq: Exclude<SuperficieDental, "COMPLETO"> = derecho ? "D" : "M";
  const supDer: Exclude<SuperficieDental, "COMPLETO"> = derecho ? "M" : "D";

  card.innerHTML = `
    <svg class="diente-svg" viewBox="0 0 40 40" role="group" aria-label="Pieza dental FDI ${fdi}">
      <polygon class="${claseCara(mapa, "V")}" points="2,2 38,2 29,11 11,11" data-fdi="${fdi}" data-superficie="V" role="button" tabindex="0" aria-label="Pieza ${fdi} cara vestibular"></polygon>
      <polygon class="${claseCara(mapa, "L")}" points="11,29 29,29 38,38 2,38" data-fdi="${fdi}" data-superficie="L" role="button" tabindex="0" aria-label="Pieza ${fdi} cara lingual"></polygon>
      <polygon class="${claseCara(mapa, supIzq)}" points="2,2 11,11 11,29 2,38" data-fdi="${fdi}" data-superficie="${supIzq}" role="button" tabindex="0" aria-label="Pieza ${fdi} cara ${supIzq}"></polygon>
      <polygon class="${claseCara(mapa, supDer)}" points="38,2 38,38 29,29 29,11" data-fdi="${fdi}" data-superficie="${supDer}" role="button" tabindex="0" aria-label="Pieza ${fdi} cara ${supDer}"></polygon>
      <rect class="${claseCara(mapa, "O")}" x="11" y="11" width="18" height="18" rx="1.5" data-fdi="${fdi}" data-superficie="O" role="button" tabindex="0" aria-label="Pieza ${fdi} cara oclusal"></rect>
      ${overlay}
    </svg>
    <button type="button" class="codigo-fdi" data-abrir-diente="${fdi}" title="Editar pieza ${fdi}">${fdi}</button>
  `;
  return card;
}

function renderizarCuadrante(titulo: string, piezas: readonly number[]): HTMLElement {
  const wrap = document.createElement("div");
  const label = document.createElement("div");
  label.className = "cuadrante-etiqueta";
  label.textContent = titulo;
  wrap.appendChild(label);

  const grid = document.createElement("div");
  grid.className = "cuadrante-grid";
  piezas.forEach((fdi) => grid.appendChild(crearDiente(fdi)));
  wrap.appendChild(grid);
  return wrap;
}

function renderizarMapa(): void {
  const contenedor = document.getElementById("contenedor-odontograma");
  const etiqueta = document.getElementById("diente-seleccionado");
  const lista = document.getElementById("lista-hallazgos-paciente");
  const conteo = document.getElementById("conteo-hallazgos-odontograma");
  if (!contenedor) return;

  contenedor.innerHTML = "";

  const sup = document.createElement("div");
  sup.className = `arcada-fila${arcadaActiva === "inferior" ? " oculta-movil" : ""}`;
  sup.appendChild(renderizarCuadrante("Q1 · Superior Derecho", CUADRANTE_1));
  const sep1 = document.createElement("div");
  sep1.className = "linea-media-vertical";
  sup.appendChild(sep1);
  sup.appendChild(renderizarCuadrante("Q2 · Superior Izquierdo", CUADRANTE_2));
  contenedor.appendChild(sup);

  if (arcadaActiva === "completa") {
    const line = document.createElement("div");
    line.className = "linea-oclusal-horizontal";
    contenedor.appendChild(line);
  }

  const inf = document.createElement("div");
  inf.className = `arcada-fila${arcadaActiva === "superior" ? " oculta-movil" : ""}`;
  inf.appendChild(renderizarCuadrante("Q4 · Inferior Derecho", CUADRANTE_4));
  const sep2 = document.createElement("div");
  sep2.className = "linea-media-vertical";
  inf.appendChild(sep2);
  inf.appendChild(renderizarCuadrante("Q3 · Inferior Izquierdo", CUADRANTE_3));
  contenedor.appendChild(inf);

  contenedor.querySelectorAll<SVGElement>(".cara-dental").forEach((cara) => {
    const ejecutar = (): void => {
      void aplicarHerramienta(Number(cara.dataset.fdi), cara.dataset.superficie as SuperficieDental);
    };
    cara.addEventListener("click", ejecutar);
    cara.addEventListener("keydown", (e) => {
      if (e.key === "Enter" || e.key === " ") {
        e.preventDefault();
        ejecutar();
      }
    });
  });

  const modal = document.getElementById("modal-odontograma") as HTMLDialogElement | null;
  const codigoModal = document.getElementById("modal-diente-codigo");
  contenedor.querySelectorAll<HTMLButtonElement>("[data-abrir-diente]").forEach((btn) => {
    btn.addEventListener("click", () => {
      if (!pacienteActivoId) {
        notificarInfo("Registra o selecciona un paciente antes de editar el odontograma.");
        return;
      }
      dienteModalActual = Number(btn.dataset.abrirDiente);
      if (codigoModal) codigoModal.textContent = String(dienteModalActual);
      modal?.showModal();
    });
  });

  if (conteo) conteo.textContent = `${hallazgosActuales.length} hallazgo${hallazgosActuales.length === 1 ? "" : "s"}`;

  if (etiqueta) {
    if (!pacienteActivoId) {
      etiqueta.textContent = "Selecciona un paciente con historia clínica activa para registrar hallazgos.";
    } else if (hallazgosActuales.length > 0) {
      const h = hallazgosActuales[0];
      etiqueta.textContent = `Último registro: Pieza ${h.codigoDienteFdi} · ${h.superficie} · ${ETIQUETA_CONDICION[h.codigoCondicion as CondicionDental] ?? h.codigoCondicion}`;
    } else {
      etiqueta.textContent = "Mapa dental sin hallazgos registrados para este paciente.";
    }
  }

  if (lista) {
    if (hallazgosActuales.length === 0) {
      lista.innerHTML = `<p class="celda-subtexto">Sin hallazgos registrados.</p>`;
    } else {
      lista.innerHTML = "";
      hallazgosActuales.forEach((h) => {
        const cond = h.codigoCondicion as CondicionDental;
        const chip = document.createElement("span");
        chip.className = "chip-hallazgo";
        chip.innerHTML = `
          <span class="muestra-color" style="background-color: ${COLOR_CONDICION[cond] ?? "var(--color-borde-fuerte)"};"></span>
          <span class="mono">FDI ${h.codigoDienteFdi} (${escaparHtml(h.superficie)})</span>
          <span>${escaparHtml(ETIQUETA_CONDICION[cond] ?? cond)}${h.notasClinicas ? ` — ${escaparHtml(h.notasClinicas)}` : ""}</span>
          <button type="button" class="chip-hallazgo-quitar" data-quitar-id="${escaparHtml(h.id)}" aria-label="Eliminar hallazgo ${h.codigoDienteFdi}">
            <i data-lucide="x" class="icono-sm" aria-hidden="true"></i>
          </button>
        `;
        lista.appendChild(chip);
      });
      lista.querySelectorAll<HTMLButtonElement>("[data-quitar-id]").forEach((btn) => {
        btn.addEventListener("click", async () => {
          const id = btn.dataset.quitarId;
          if (!id || !pacienteActivoId) return;
          try {
            await eliminarHallazgoOdontogramaApi(pacienteActivoId, id);
            await cargarOdontogramaPaciente(pacienteActivoId);
            notificarInfo("Hallazgo eliminado.");
          } catch (error) {
            notificarAlerta(error instanceof Error ? error.message : "No fue posible eliminar el hallazgo.");
          }
        });
      });
      renderizarIconos();
    }
  }
}

async function aplicarHerramienta(fdi: number, superficie: SuperficieDental): Promise<void> {
  if (!pacienteActivoId) {
    notificarInfo("Selecciona primero un paciente registrado.");
    return;
  }

  try {
    if (herramientaActiva === "BORRAR") {
      const target = hallazgosActuales.find(
        (h) => h.codigoDienteFdi === fdi && (h.superficie === superficie || h.superficie === "COMPLETO")
      );
      if (!target) return;
      await eliminarHallazgoOdontogramaApi(pacienteActivoId, target.id);
      await cargarOdontogramaPaciente(pacienteActivoId);
      notificarInfo(`Hallazgo retirado de la pieza ${fdi}.`);
      return;
    }

    const completa =
      herramientaActiva === "AUSENTE" ||
      herramientaActiva === "IMPLANTE" ||
      herramientaActiva === "CORONA" ||
      herramientaActiva === "ENDODONCIA";

    await registrarHallazgoOdontogramaApi(pacienteActivoId, {
      codigoDienteFdi: fdi,
      superficie: completa ? "COMPLETO" : superficie,
      codigoCondicion: herramientaActiva
    });
    await cargarOdontogramaPaciente(pacienteActivoId);
    notificarExito(`${ETIQUETA_CONDICION[herramientaActiva]} guardado en pieza ${fdi}.`);
  } catch (error) {
    notificarAlerta(error instanceof Error ? error.message : "Error al actualizar odontograma.");
  }
}

export async function cargarOdontogramaPaciente(pacienteId: string): Promise<void> {
  pacienteActivoId = pacienteId;
  if (!pacienteId) {
    hallazgosActuales = [];
    renderizarMapa();
    return;
  }

  try {
    hallazgosActuales = await listarOdontogramaApi(pacienteId);
  } catch (error) {
    hallazgosActuales = [];
    notificarAlerta(error instanceof Error ? error.message : "No fue posible cargar el odontograma.");
  }
  renderizarMapa();
}

export function actualizarPacientesOdontograma(lista: PacienteApiResumen[]): void {
  pacientesCatalogo = lista;
  const selector = document.getElementById("odontograma-paciente") as HTMLSelectElement | null;
  if (!selector) return;

  if (!pacienteActivoId || !lista.some((p) => p.id === pacienteActivoId)) {
    pacienteActivoId = lista[0]?.id ?? "";
  }

  selector.innerHTML = "";
  if (lista.length === 0) {
    const opt = document.createElement("option");
    opt.value = "";
    opt.textContent = "Sin pacientes registrados";
    selector.appendChild(opt);
    renderizarMapa();
    return;
  }

  lista.forEach((p) => {
    const opt = document.createElement("option");
    opt.value = p.id;
    opt.textContent = `${p.nombreCompleto} — ${p.documentoIdentidad}`;
    if (p.id === pacienteActivoId) opt.selected = true;
    selector.appendChild(opt);
  });

  if (pacienteActivoId) void cargarOdontogramaPaciente(pacienteActivoId);
}

export function inicializarOdontograma(): void {
  const contenedor = document.getElementById("contenedor-odontograma");
  if (!contenedor) return;

  renderizarMapa();
  if (inicializado) return;
  inicializado = true;

  const selectorPaciente = document.getElementById("odontograma-paciente") as HTMLSelectElement | null;
  selectorPaciente?.addEventListener("change", () => {
    void cargarOdontogramaPaciente(selectorPaciente.value);
  });

  document.querySelectorAll<HTMLButtonElement>("[data-condicion-odo]").forEach((btn) => {
    btn.addEventListener("click", () => {
      herramientaActiva = (btn.dataset.condicionOdo as CondicionDental | "BORRAR") ?? "CARIES";
      document.querySelectorAll("[data-condicion-odo]").forEach((b) => {
        const activa = b === btn;
        b.classList.toggle("activa", activa);
        b.setAttribute("aria-pressed", String(activa));
      });
    });
  });

  document.querySelectorAll<HTMLButtonElement>("[data-arcada-odo]").forEach((btn) => {
    btn.addEventListener("click", () => {
      arcadaActiva = (btn.dataset.arcadaOdo as "completa" | "superior" | "inferior") ?? "completa";
      document.querySelectorAll("[data-arcada-odo]").forEach((b) => b.classList.toggle("activo", b === btn));
      renderizarMapa();
    });
  });

  const modal = document.getElementById("modal-odontograma") as HTMLDialogElement | null;
  const form = document.getElementById("form-modal-odontograma") as HTMLFormElement | null;
  form?.addEventListener("submit", async (e) => {
    e.preventDefault();
    if (!pacienteActivoId || !dienteModalActual) return;
    const superficie = (document.getElementById("odo-superficie") as HTMLSelectElement).value;
    const condicion = (document.getElementById("odo-condicion") as HTMLSelectElement).value;
    const nota = (document.getElementById("odo-nota") as HTMLInputElement | null)?.value.trim();

    try {
      await registrarHallazgoOdontogramaApi(pacienteActivoId, {
        codigoDienteFdi: dienteModalActual,
        superficie,
        codigoCondicion: condicion,
        notasClinicas: nota || undefined
      });
      form.reset();
      modal?.close();
      await cargarOdontogramaPaciente(pacienteActivoId);
      notificarExito(`Hallazgo guardado en pieza ${dienteModalActual}.`);
    } catch (error) {
      notificarAlerta(error instanceof Error ? error.message : "No fue posible guardar el hallazgo.");
    }
  });

  document.getElementById("btn-limpiar-odontograma")?.addEventListener("click", () => {
    if (!pacienteActivoId || hallazgosActuales.length === 0) {
      notificarInfo("No hay hallazgos para limpiar.");
      return;
    }

    const paciente = pacientesCatalogo.find((p) => p.id === pacienteActivoId);
    window.dispatchEvent(
      new CustomEvent("solicitar-confirmacion", {
        detail: {
          titulo: "Limpiar odontograma",
          mensaje: `¿Confirmas eliminar los ${hallazgosActuales.length} hallazgos de ${paciente?.nombreCompleto ?? "este paciente"}?`,
          textoConfirmar: "Sí, limpiar",
          alConfirmar: async () => {
            try {
              await limpiarOdontogramaApi(pacienteActivoId);
              await cargarOdontogramaPaciente(pacienteActivoId);
              notificarInfo("Mapa dental limpiado correctamente.");
            } catch (error) {
              notificarAlerta(error instanceof Error ? error.message : "No fue posible limpiar el mapa.");
            }
          }
        }
      })
    );
  });
}
