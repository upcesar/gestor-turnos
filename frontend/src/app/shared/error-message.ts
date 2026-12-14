import { HttpErrorResponse } from '@angular/common/http';

export const ERROR_GENERICO = 'No se pudo completar la operación. Inténtalo de nuevo.';

/** El motivo que da la API en su ProblemDetails. */
export function mensajeDeError(error: unknown): string {
  const detalle = error instanceof HttpErrorResponse ? error.error?.detail : undefined;
  return typeof detalle === 'string' ? detalle : ERROR_GENERICO;
}
