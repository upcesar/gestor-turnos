import { Component, effect, inject, input, output, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Colaborador } from '../../colaboradores/colaborador';
import { DatosDeTurno, Turno } from '../turno';

/** Qué se está editando; sin turno es un alta. Cada objeto nuevo reinicia el formulario. */
export interface Edicion {
  turno: Turno | null;
}

@Component({
  selector: 'app-turno-form',
  imports: [ReactiveFormsModule],
  templateUrl: './turno-form.html',
})
export class TurnoForm {
  /** Nulo mientras no se conocen. */
  readonly colaboradores = input<Colaborador[] | null>(null);
  readonly edicion = input<Edicion>({ turno: null });
  readonly motivo = input<string | null>(null);
  readonly guardar = output<DatosDeTurno>();
  readonly cancelar = output<void>();

  protected readonly formulario = inject(NonNullableFormBuilder).group({
    colaboradorId: ['', Validators.required],
    fecha: ['', Validators.required],
    horaInicio: ['', Validators.required],
    horaFin: ['', Validators.required],
  });
  protected readonly faltanDatos = signal(false);

  constructor() {
    effect(() => {
      const { turno } = this.edicion();
      this.faltanDatos.set(false);
      this.formulario.reset(
        turno
          ? {
              colaboradorId: turno.colaboradorId,
              fecha: turno.fecha,
              horaInicio: turno.horaInicio,
              horaFin: turno.horaFin,
            }
          : {},
      );
    });
  }

  protected enviar(): void {
    this.faltanDatos.set(this.formulario.invalid);
    if (this.formulario.valid) this.guardar.emit(this.formulario.getRawValue());
  }
}
