import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ExportacionTurnos } from './exportacion-turnos';

describe('Exportación de turnos', () => {
  let fixture: ComponentFixture<ExportacionTurnos>;
  let api: HttpTestingController;
  let pantalla: HTMLElement;

  beforeEach(async () => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    fixture = TestBed.createComponent(ExportacionTurnos);
    api = TestBed.inject(HttpTestingController);
    pantalla = fixture.nativeElement;
    await fixture.whenStable();
  });

  afterEach(() => vi.restoreAllMocks());

  async function exportar(desde: string, hasta: string) {
    const [inicio, fin] = pantalla.querySelectorAll('input');
    for (const [campo, valor] of [
      [inicio, desde],
      [fin, hasta],
    ] as const) {
      campo.value = valor;
      campo.dispatchEvent(new Event('input'));
    }
    pantalla.querySelector('button')!.click();
    await fixture.whenStable();
  }

  it('descarga el archivo del rango de fechas indicado', async () => {
    // Arrange: jsdom no implementa las direcciones de objetos
    URL.createObjectURL = vi.fn(() => 'blob:turnos');
    URL.revokeObjectURL = vi.fn();
    const pulsado = vi.spyOn(HTMLAnchorElement.prototype, 'click').mockImplementation(() => {});
    await exportar('2026-12-01', '2026-12-31');

    // Act
    api
      .expectOne('/api/turnos/exportacion?desde=2026-12-01&hasta=2026-12-31')
      .flush(new Blob(['x']));

    // Assert
    const enlace = pulsado.mock.contexts[0] as HTMLAnchorElement;
    expect(enlace.download).toBe('turnos_2026-12-01_2026-12-31.xlsx');
  });

  it('muestra el motivo si el rango no es válido', async () => {
    // Arrange
    await exportar('2026-12-31', '2026-12-01');
    const motivo = "La fecha 'hasta' no puede ser anterior a la fecha 'desde'.";

    // Act
    api
      .expectOne((peticion) => peticion.url === '/api/turnos/exportacion')
      .flush(new Blob([JSON.stringify({ detail: motivo })]), {
        status: 400,
        statusText: 'Bad Request',
      });

    // Assert
    await vi.waitFor(async () => {
      await fixture.whenStable();
      expect(pantalla.querySelector('[role="alert"]')?.textContent).toBe(motivo);
    });
  });
});
