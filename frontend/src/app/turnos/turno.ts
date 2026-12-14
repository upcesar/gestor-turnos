/** Lo que se envía para dar de alta o modificar un turno. Horas como HH:mm. */
export interface DatosDeTurno {
  colaboradorId: string;
  fecha: string;
  horaInicio: string;
  horaFin: string;
}

export interface Turno extends DatosDeTurno {
  id: string;
}

export interface TurnoDelListado extends Turno {
  /** Nulo si no se puede saber. */
  coincideConFestivo: boolean | null;
}

/** Si la hora de fin es anterior a la de inicio, el turno termina al día siguiente. */
export function terminaAlDiaSiguiente(turno: Pick<Turno, 'horaInicio' | 'horaFin'>): boolean {
  return turno.horaFin < turno.horaInicio;
}
