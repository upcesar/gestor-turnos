import { DatePipe } from '@angular/common';
import { Component, computed, input, output } from '@angular/core';
import { Colaborador } from '../../colaboradores/colaborador';
import { terminaAlDiaSiguiente, TurnoDelListado } from '../turno';

@Component({
  selector: 'app-turno-table',
  imports: [DatePipe],
  templateUrl: './turno-table.html',
})
export class TurnoTable {
  readonly turnos = input.required<TurnoDelListado[]>();
  readonly colaboradores = input<Colaborador[]>([]);
  readonly editar = output<TurnoDelListado>();
  readonly borrar = output<TurnoDelListado>();

  protected readonly filas = computed(() => {
    const nombres = new Map(this.colaboradores().map((c) => [c.id, c.nombre]));
    return this.turnos().map((turno) => ({
      turno,
      colaborador: nombres.get(turno.colaboradorId) ?? '—',
      terminaAlDiaSiguiente: terminaAlDiaSiguiente(turno),
      festivo: textoDeFestivo(turno.coincideConFestivo),
    }));
  });
}

// ADR 000020: «Sin datos» no confunde un fallo con un día laborable
function textoDeFestivo(coincide: boolean | null): string {
  if (coincide === null) return 'Sin datos';
  return coincide ? 'Festivo' : 'No';
}
