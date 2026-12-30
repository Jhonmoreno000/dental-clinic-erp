import { Notyf } from "notyf";

let instanciaNotyf: Notyf | null = null;

function obtenerNotyf(): Notyf {
  if (!instanciaNotyf) {
    instanciaNotyf = new Notyf({
      duration: 3600,
      position: { x: "right", y: "bottom" },
      dismissible: true,
      types: [
        {
          type: "success",
          background: "#2f5d50"
        },
        {
          type: "error",
          background: "#9e4747"
        },
        {
          type: "info",
          background: "#3e5c76"
        }
      ]
    });
  }
  return instanciaNotyf;
}

export function notificarExito(mensaje: string): void {
  obtenerNotyf().success(mensaje);
}

export function notificarAlerta(mensaje: string): void {
  obtenerNotyf().error(mensaje);
}

export function notificarInfo(mensaje: string): void {
  obtenerNotyf().open({ type: "info", message: mensaje });
}
