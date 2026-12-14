import { Component, inject, output, signal } from '@angular/core';
import { mensajeDeError } from '../../shared/error-message';
import { InformeDeImportacion } from '../informe-de-importacion';
import { TurnoService } from '../turno.service';

@Component({
  selector: 'app-importacion-turnos',
  templateUrl: './importacion-turnos.html',
})
export class ImportacionTurnos {
  private readonly turnos = inject(TurnoService);

  readonly importados = output<void>();

  protected readonly archivo = signal<File | null>(null);
  protected readonly informe = signal<InformeDeImportacion | null>(null);
  protected readonly motivo = signal<string | null>(null);

  protected elegir(evento: Event): void {
    this.archivo.set((evento.target as HTMLInputElement).files?.[0] ?? null);
  }

  protected importar(): void {
    const archivo = this.archivo();
    if (!archivo) {
      this.motivo.set('Elige un archivo .xlsx.');
      return;
    }

    this.informe.set(null);
    this.motivo.set(null);
    this.turnos.importar(archivo).subscribe({
      next: (informe) => {
        this.informe.set(informe);
        if (informe.importadas.length > 0) this.importados.emit();
      },
      error: (error: unknown) => this.motivo.set(mensajeDeError(error)),
    });
  }
}
