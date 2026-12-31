import { Notyf } from "notyf";
import { escaparHtml } from "./seguridadHtml.js";

let instanciaNotyf: Notyf | null = null;

function obtenerNotyf(): Notyf {
  if (!instanciaNotyf) {
    instanciaNotyf = new Notyf({
      duration: 3600,
      position: { x: "right", y: "bottom" },
      dismissible: true,
      types: [
        { type: "success", background: "#164e73" },
        { type: "error", background: "#a8323c" },
        { type: "info", background: "#2a7886" }
      ]
    });
  }
  return instanciaNotyf;
}

export function notificarExito(mensaje: string): void {
  obtenerNotyf().success(escaparHtml(mensaje));
}

export function notificarAlerta(mensaje: string): void {
  obtenerNotyf().error(escaparHtml(mensaje));
}

export function notificarInfo(mensaje: string): void {
  obtenerNotyf().open({ type: "info", message: escaparHtml(mensaje) });
}
