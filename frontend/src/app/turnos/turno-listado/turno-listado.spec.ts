import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { TurnoListado } from './turno-listado';

const ANA = { id: 'ana', nombre: 'Ana García', email: 'ana@example.com', pais: 'ES' };

function turno(id: string, coincideConFestivo: boolean | null, horaInicio = '09:00:00') {
  return {
    id,
    colaboradorId: 'ana',
    fecha: '2026-12-25',
    horaInicio,
    horaFin: '14:00:00',
    coincideConFestivo,
  };
}

describe('Listado de turnos', () => {
  let fixture: ComponentFixture<TurnoListado>;
  let api: HttpTestingController;
  let pantalla: HTMLElement;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    fixture = TestBed.createComponent(TurnoListado);
    api = TestBed.inject(HttpTestingController);
    pantalla = fixture.nativeElement;
    fixture.detectChanges();
  });

  afterEach(() => {
    vi.restoreAllMocks();
    api.verify();
  });

  async function responder(colaboradores: object[], turnos: object[]) {
    api.expectOne('/api/colaboradores').flush(colaboradores);
    api.expectOne('/api/turnos').flush(turnos);
    await fixture.whenStable();
  }

  const celdas = () =>
    [...pantalla.querySelectorAll('app-turno-table tbody tr')].map((fila) =>
      [...fila.querySelectorAll('td')]
        .slice(0, 5)
        .map((td) => td.textContent!.replace(/\s+/g, ' ').trim()),
    );

  const pulsar = async (texto: string) => {
    [...pantalla.querySelectorAll('button')].find((b) => b.textContent!.trim() === texto)!.click();
    await fixture.whenStable();
  };

  function rellenar(campo: string, valor: string) {
    const control = pantalla.querySelector<HTMLInputElement>(`[formControlName="${campo}"]`)!;
    control.value = valor;
    control.dispatchEvent(new Event(control.tagName === 'SELECT' ? 'change' : 'input'));
  }

  function rellenarAlta() {
    rellenar('colaboradorId', 'ana');
    rellenar('fecha', '2026-12-15');
    rellenar('horaInicio', '09:00');
    rellenar('horaFin', '14:00');
  }

  it('muestra colaborador, fecha, horas y los tres valores de festivo', async () => {
    // Arrange
    const turnos = [turno('1', true, '22:00:00'), turno('2', false), turno('3', null)];

    // Act
    await responder([ANA], turnos);

    // Assert
    expect(celdas()).toEqual([
      ['Ana García', '25/12/2026', '22:00', '14:00 (día siguiente)', 'Festivo'],
      ['Ana García', '25/12/2026', '09:00', '14:00', 'No'],
      ['Ana García', '25/12/2026', '09:00', '14:00', 'Sin datos'],
    ]);
  });

  it('avisa de que no hay turnos', async () => {
    // Arrange
    const turnos: object[] = [];

    // Act
    await responder([ANA], turnos);

    // Assert
    expect(pantalla.textContent).toContain('No hay turnos.');
    expect(pantalla.textContent).not.toContain('No existen colaboradores');
  });

  it('avisa de que no existen colaboradores solo cuando la API no devuelve ninguno', async () => {
    // Arrange
    const mientrasCarga = pantalla.textContent;

    // Act
    await responder([], []);

    // Assert
    expect(mientrasCarga).not.toContain('No existen colaboradores');
    expect(pantalla.textContent).toContain('No existen colaboradores');
  });

  it('si la carga falla lo dice y no afirma que no existen colaboradores', async () => {
    // Arrange
    const fallo = { status: 500, statusText: 'Error' };

    // Act
    api.expectOne('/api/colaboradores').flush(null, fallo);
    api.expectOne('/api/turnos').flush(null, fallo);
    await fixture.whenStable();

    // Assert
    expect(pantalla.querySelector('[role="alert"]')?.textContent).toContain('No se pudo');
    expect(pantalla.textContent).not.toContain('No existen colaboradores');
    expect(pantalla.textContent).not.toContain('Cargando');
  });

  it('exige todos los campos antes de guardar', async () => {
    // Arrange
    await responder([ANA], []);

    // Act
    await pulsar('Guardar');

    // Assert
    expect(pantalla.textContent).toContain('Rellena todos los campos.');
    api.expectNone('/api/turnos');
  });

  it('da de alta un turno, vacía el formulario y recarga el listado', async () => {
    // Arrange
    await responder([ANA], []);
    rellenarAlta();

    // Act
    await pulsar('Guardar');
    const alta = api.expectOne({ method: 'POST', url: '/api/turnos' });
    alta.flush({});
    api.expectOne({ method: 'GET', url: '/api/turnos' }).flush([turno('1', false)]);
    await fixture.whenStable();

    // Assert
    expect(alta.request.body).toEqual({
      colaboradorId: 'ana',
      fecha: '2026-12-15',
      horaInicio: '09:00',
      horaFin: '14:00',
    });
    expect(pantalla.querySelector<HTMLInputElement>('[formControlName="fecha"]')!.value).toBe('');
    expect(celdas()).toHaveLength(1);
  });

  it('muestra el motivo de un solape y conserva lo escrito', async () => {
    // Arrange
    await responder([ANA], []);
    rellenarAlta();
    await pulsar('Guardar');

    // Act
    api
      .expectOne({ method: 'POST', url: '/api/turnos' })
      .flush({ detail: 'El turno se solapa.' }, { status: 409, statusText: 'Conflict' });
    await fixture.whenStable();

    // Assert
    expect(pantalla.textContent).toContain('El turno se solapa.');
    expect(pantalla.querySelector<HTMLInputElement>('[formControlName="fecha"]')!.value).toBe(
      '2026-12-15',
    );
  });

  it('carga el turno al editarlo, lo modifica y permite cancelar', async () => {
    // Arrange
    await responder([ANA], [turno('7', false)]);

    // Act
    await pulsar('Editar');
    const cargado = pantalla.querySelector<HTMLInputElement>(
      '[formControlName="horaInicio"]',
    )!.value;
    await pulsar('Guardar');
    const cambio = api.expectOne('/api/turnos/7');
    cambio.flush({});
    api.expectOne('/api/turnos').flush([turno('7', false)]);
    await pulsar('Editar');
    await pulsar('Cancelar');

    // Assert
    expect(cargado).toBe('09:00');
    expect(cambio.request.method).toBe('PUT');
    expect(pantalla.textContent).toContain('Nuevo turno');
  });

  it('borra un turno solo tras confirmar', async () => {
    // Arrange
    await responder([ANA], [turno('7', false)]);
    const confirmar = vi
      .spyOn(window, 'confirm')
      .mockReturnValueOnce(false)
      .mockReturnValueOnce(true);

    // Act
    await pulsar('Borrar');
    api.expectNone('/api/turnos/7');
    await pulsar('Borrar');
    api.expectOne({ method: 'DELETE', url: '/api/turnos/7' }).flush(null);
    api.expectOne('/api/turnos').flush([]);
    await fixture.whenStable();

    // Assert
    expect(confirmar).toHaveBeenCalledTimes(2);
    expect(confirmar).toHaveBeenCalledWith('¿Borrar el turno del 25/12/2026 a las 09:00?');
    expect(pantalla.textContent).toContain('No hay turnos.');
  });

  it('si no se puede borrar muestra el motivo y conserva el turno', async () => {
    // Arrange
    await responder([ANA], [turno('7', false)]);
    vi.spyOn(window, 'confirm').mockReturnValue(true);
    await pulsar('Borrar');

    // Act
    api
      .expectOne({ method: 'DELETE', url: '/api/turnos/7' })
      .flush({ detail: 'No existe el turno.' }, { status: 404, statusText: 'Not Found' });
    await fixture.whenStable();

    // Assert
    expect(pantalla.textContent).toContain('No existe el turno.');
    expect(celdas()).toHaveLength(1);
  });

  it('al borrar el turno que se está editando vuelve al alta', async () => {
    // Arrange
    await responder([ANA], [turno('7', false)]);
    vi.spyOn(window, 'confirm').mockReturnValue(true);
    await pulsar('Editar');

    // Act
    await pulsar('Borrar');
    api.expectOne({ method: 'DELETE', url: '/api/turnos/7' }).flush(null);
    api.expectOne('/api/turnos').flush([]);
    await fixture.whenStable();

    // Assert
    expect(pantalla.textContent).toContain('Nuevo turno');
  });

  it('muestra «—» si el colaborador de un turno no está en la lista', async () => {
    // Arrange
    const turnos = [turno('1', null)];

    // Act
    await responder([], turnos);

    // Assert
    expect(celdas()[0][0]).toBe('—');
  });

  it('recarga el listado tras importar turnos', async () => {
    // Arrange
    await responder([ANA], []);
    const entrada = pantalla.querySelector<HTMLInputElement>('input[type="file"]')!;
    Object.defineProperty(entrada, 'files', { value: [new File(['x'], 'turnos.xlsx')] });
    entrada.dispatchEvent(new Event('change'));

    // Act
    await pulsar('Importar');
    api.expectOne('/api/turnos/importacion').flush({
      importadas: [{ fila: 2, turnoId: '1' }],
      fallidas: [{ fila: 3, motivo: 'La fecha del turno es obligatoria.' }],
    });
    api.expectOne('/api/turnos').flush([turno('1', false)]);
    await fixture.whenStable();

    // Assert
    expect(pantalla.textContent).toContain('Filas importadas: 1. Filas fallidas: 1.');
    expect(pantalla.textContent).toContain('La fecha del turno es obligatoria.');
    expect(celdas()).toHaveLength(1);
  });
});
