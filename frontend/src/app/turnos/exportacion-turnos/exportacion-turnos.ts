import { Component, inject, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule } from '@angular/forms';
import { mensajeDeError } from '../../shared/error-message';
import { TurnoService } from '../turno.service';

@Component({
  selector: 'app-exportacion-turnos',
  imports: [ReactiveFormsModule],
  templateUrl: './exportacion-turnos.html',
})
export class ExportacionTurnos {
  private readonly turnos = inject(TurnoService);

  protected readonly rango = inject(NonNullableFormBuilder).group({ desde: '', hasta: '' });
  protected readonly motivo = signal<string | null>(null);

  protected exportar(): void {
    const { desde, hasta } = this.rango.getRawValue();

    this.motivo.set(null);
    this.turnos.exportar(desde, hasta).subscribe({
      next: (archivo) => descargar(archivo, `turnos_${desde}_${hasta}.xlsx`),
      error: (error: unknown) => this.motivo.set(mensajeDeError(error)),
    });
  }
}

function descargar(archivo: Blob, nombre: string): void {
  const enlace = document.createElement('a');
  enlace.href = URL.createObjectURL(archivo);
  enlace.download = nombre;
  enlace.click();
  URL.revokeObjectURL(enlace.href);
}
