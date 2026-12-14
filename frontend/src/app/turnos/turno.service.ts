import { HttpClient, HttpErrorResponse, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { catchError, from, map, Observable, switchMap, throwError } from 'rxjs';
import { InformeDeImportacion } from './informe-de-importacion';
import { DatosDeTurno, Turno, TurnoDelListado } from './turno';

const RUTA = '/api/turnos';

@Injectable({ providedIn: 'root' })
export class TurnoService {
  private readonly http = inject(HttpClient);

  listar(): Observable<TurnoDelListado[]> {
    return this.http.get<TurnoDelListado[]>(RUTA).pipe(map((turnos) => turnos.map(sinSegundos)));
  }

  crear(datos: DatosDeTurno): Observable<Turno> {
    return this.http.post<Turno>(RUTA, datos);
  }

  modificar(id: string, datos: DatosDeTurno): Observable<Turno> {
    return this.http.put<Turno>(`${RUTA}/${id}`, datos);
  }

  borrar(id: string): Observable<void> {
    return this.http.delete<void>(`${RUTA}/${id}`);
  }

  importar(archivo: File): Observable<InformeDeImportacion> {
    const formulario = new FormData();
    formulario.append('archivo', archivo);
    return this.http.post<InformeDeImportacion>(`${RUTA}/importacion`, formulario);
  }

  exportar(desde: string, hasta: string): Observable<Blob> {
    // Una fecha vacía no se envía: así la API explica que falta
    let params = new HttpParams();
    if (desde) params = params.set('desde', desde);
    if (hasta) params = params.set('hasta', hasta);

    return this.http
      .get(`${RUTA}/exportacion`, { params, responseType: 'blob' })
      .pipe(catchError(conProblemaLegible));
  }
}

/** La API devuelve HH:mm:ss y los campos de hora usan HH:mm. */
function sinSegundos(turno: TurnoDelListado): TurnoDelListado {
  return {
    ...turno,
    horaInicio: turno.horaInicio.slice(0, 5),
    horaFin: turno.horaFin.slice(0, 5),
  };
}

/** Al pedir un archivo, el ProblemDetails del error también llega como archivo. */
function conProblemaLegible(error: HttpErrorResponse): Observable<never> {
  if (!(error.error instanceof Blob)) return throwError(() => error);

  return from(error.error.text()).pipe(
    map(leerJson),
    switchMap((problema) =>
      throwError(() => new HttpErrorResponse({ status: error.status, error: problema })),
    ),
  );
}

function leerJson(texto: string): unknown {
  try {
    return JSON.parse(texto);
  } catch {
    // Un error que no viene de la API, como el del proxy: se mostrará el mensaje genérico
    return null;
  }
}
