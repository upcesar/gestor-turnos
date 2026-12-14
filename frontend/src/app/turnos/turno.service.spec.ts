import { HttpErrorResponse, provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { firstValueFrom, Observable } from 'rxjs';
import { ERROR_GENERICO, mensajeDeError } from '../shared/error-message';
import { TurnoService } from './turno.service';

describe('TurnoService', () => {
  const datos = {
    colaboradorId: 'ana',
    fecha: '2026-12-15',
    horaInicio: '09:00',
    horaFin: '14:00',
  };
  let servicio: TurnoService;
  let api: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    servicio = TestBed.inject(TurnoService);
    api = TestBed.inject(HttpTestingController);
  });

  afterEach(() => api.verify());

  it('lista los turnos con las horas sin segundos', async () => {
    // Arrange
    const listado = firstValueFrom(servicio.listar());

    // Act
    api.expectOne('/api/turnos').flush([{ id: '1', horaInicio: '22:00:00', horaFin: '06:00:00' }]);

    // Assert
    expect(await listado).toEqual([{ id: '1', horaInicio: '22:00', horaFin: '06:00' }]);
  });

  it.each([
    ['crear', 'POST', '/api/turnos', () => servicio.crear(datos), datos],
    ['modificar', 'PUT', '/api/turnos/7', () => servicio.modificar('7', datos), datos],
    ['borrar', 'DELETE', '/api/turnos/7', () => servicio.borrar('7'), null],
  ])(
    '%s un turno llama a la API',
    (_, metodo, ruta, operacion: () => Observable<unknown>, cuerpo) => {
      // Arrange
      const llamada = operacion();

      // Act
      llamada.subscribe();

      // Assert
      const peticion = api.expectOne(ruta);
      expect(peticion.request.method).toBe(metodo);
      expect(peticion.request.body).toEqual(cuerpo);
      peticion.flush(null);
    },
  );

  it('importa el archivo en el campo que espera la API', () => {
    // Arrange
    const archivo = new File(['x'], 'turnos.xlsx');

    // Act
    servicio.importar(archivo).subscribe();

    // Assert
    const peticion = api.expectOne('/api/turnos/importacion');
    expect((peticion.request.body as FormData).get('archivo')).toBe(archivo);
    peticion.flush({ importadas: [], fallidas: [] });
  });

  it('exporta el rango de fechas y no envía las que faltan', () => {
    // Arrange
    const desde = '2026-12-01';

    // Act
    servicio.exportar(desde, '').subscribe();

    // Assert
    api.expectOne('/api/turnos/exportacion?desde=2026-12-01').flush(new Blob());
  });

  it('lee el motivo de una exportación rechazada, que llega como archivo', async () => {
    // Arrange
    const rechazo = firstValueFrom(servicio.exportar('', '')).catch(mensajeDeError);
    const problema = new Blob([JSON.stringify({ detail: "La fecha 'desde' es obligatoria." })]);

    // Act
    api
      .expectOne('/api/turnos/exportacion')
      .flush(problema, { status: 400, statusText: 'Bad Request' });

    // Assert
    expect(await rechazo).toBe("La fecha 'desde' es obligatoria.");
  });

  it('usa un mensaje genérico si el error no viene de la API', async () => {
    // Arrange
    const rechazo = firstValueFrom(servicio.exportar('', '')).catch(mensajeDeError);

    // Act
    api
      .expectOne('/api/turnos/exportacion')
      .flush(new Blob(['Error del proxy']), { status: 500, statusText: 'Error' });

    // Assert
    expect(await rechazo).toBe(ERROR_GENERICO);
  });

  it('devuelve tal cual un error de la exportación que no llega como archivo', async () => {
    // Arrange
    const rechazo = firstValueFrom(servicio.exportar('', '')).catch((error: unknown) => error);

    // Act
    api
      .expectOne('/api/turnos/exportacion')
      .flush(null, { status: 502, statusText: 'Bad Gateway' });

    // Assert
    const error = (await rechazo) as HttpErrorResponse;
    expect(error.status).toBe(502);
    expect(mensajeDeError(error)).toBe(ERROR_GENERICO);
  });

  it('usa el mensaje genérico ante un fallo que no es de HTTP', () => {
    // Arrange
    const error = new Error('fallo interno');

    // Act
    const mensaje = mensajeDeError(error);

    // Assert
    expect(mensaje).toBe(ERROR_GENERICO);
  });

  it('muestra el motivo del ProblemDetails', () => {
    // Arrange
    const error = new HttpErrorResponse({ status: 409, error: { detail: 'El turno se solapa.' } });

    // Act
    const mensaje = mensajeDeError(error);

    // Assert
    expect(mensaje).toBe('El turno se solapa.');
  });
});
