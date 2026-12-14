import { formatDate } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { catchError, EMPTY, startWith, Subject, switchMap, tap } from 'rxjs';
import { Colaborador } from '../../colaboradores/colaborador';
import { ColaboradorService } from '../../colaboradores/colaborador.service';
import { mensajeDeError } from '../../shared/error-message';
import { ExportacionTurnos } from '../exportacion-turnos/exportacion-turnos';
import { ImportacionTurnos } from '../importacion-turnos/importacion-turnos';
import { DatosDeTurno, TurnoDelListado } from '../turno';
import { Edicion, TurnoForm } from '../turno-form/turno-form';
import { TurnoTable } from '../turno-table/turno-table';
import { TurnoService } from '../turno.service';

@Component({
  selector: 'app-turno-listado',
  imports: [TurnoTable, TurnoForm, ImportacionTurnos, ExportacionTurnos],
  templateUrl: './turno-listado.html',
})
export class TurnoListado {
  private readonly servicio = inject(TurnoService);
  private readonly recargas = new Subject<void>();

  protected readonly turnos = signal<TurnoDelListado[] | null>(null);
  protected readonly colaboradores = signal<Colaborador[] | null>(null);
  protected readonly cargando = signal(true);
  protected readonly errorDeCarga = signal<string | null>(null);
  protected readonly errorDeBorrado = signal<string | null>(null);
  protected readonly motivoDeRechazo = signal<string | null>(null);
  protected readonly edicion = signal<Edicion>({ turno: null });

  constructor() {
    inject(ColaboradorService)
      .listar()
      .pipe(takeUntilDestroyed())
      .subscribe({
        next: (colaboradores) => this.colaboradores.set(colaboradores),
        error: (error: unknown) => this.errorDeCarga.set(mensajeDeError(error)),
      });

    // Con switchMap, una respuesta lenta no pisa a la de una recarga posterior
    this.recargas
      .pipe(
        startWith(undefined),
        tap(() => this.cargando.set(true)),
        switchMap(() =>
          this.servicio.listar().pipe(
            catchError((error: unknown) => {
              this.cargando.set(false);
              this.errorDeCarga.set(mensajeDeError(error));
              return EMPTY;
            }),
          ),
        ),
        takeUntilDestroyed(),
      )
      .subscribe((turnos) => {
        this.cargando.set(false);
        this.errorDeCarga.set(null);
        this.turnos.set(turnos);
      });
  }

  protected recargar(): void {
    this.recargas.next();
  }

  protected editar(turno: TurnoDelListado | null): void {
    this.motivoDeRechazo.set(null);
    this.edicion.set({ turno });
  }

  protected guardar(datos: DatosDeTurno): void {
    const turno = this.edicion().turno;
    const peticion = turno ? this.servicio.modificar(turno.id, datos) : this.servicio.crear(datos);

    this.motivoDeRechazo.set(null);
    peticion.subscribe({
      next: () => {
        this.editar(null);
        this.recargar();
      },
      error: (error: unknown) => this.motivoDeRechazo.set(mensajeDeError(error)),
    });
  }

  protected borrar(turno: TurnoDelListado): void {
    const fecha = formatDate(turno.fecha, 'dd/MM/yyyy', 'en-US');
    if (!confirm(`¿Borrar el turno del ${fecha} a las ${turno.horaInicio}?`)) return;

    this.errorDeBorrado.set(null);
    this.servicio.borrar(turno.id).subscribe({
      next: () => {
        if (this.edicion().turno?.id === turno.id) this.editar(null);
        this.recargar();
      },
      error: (error: unknown) => this.errorDeBorrado.set(mensajeDeError(error)),
    });
  }
}
