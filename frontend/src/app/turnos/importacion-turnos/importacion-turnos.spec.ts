import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ImportacionTurnos } from './importacion-turnos';

describe('Importación de turnos', () => {
  let fixture: ComponentFixture<ImportacionTurnos>;
  let api: HttpTestingController;
  let pantalla: HTMLElement;

  beforeEach(async () => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    fixture = TestBed.createComponent(ImportacionTurnos);
    api = TestBed.inject(HttpTestingController);
    pantalla = fixture.nativeElement;
    await fixture.whenStable();
  });

  afterEach(() => api.verify());

  function elegir(...archivos: File[]) {
    const entrada = pantalla.querySelector<HTMLInputElement>('input[type="file"]')!;
    Object.defineProperty(entrada, 'files', { value: archivos, configurable: true });
    entrada.dispatchEvent(new Event('change'));
  }

  async function importar() {
    pantalla.querySelector('button')!.click();
    await fixture.whenStable();
  }

  const aviso = () => pantalla.querySelector('[role="alert"]')?.textContent;

  it('pide elegir un archivo antes de importar', async () => {
    // Arrange
    const sinElegir = aviso();

    // Act
    await importar();

    // Assert
    expect(sinElegir).toBeUndefined();
    expect(aviso()).toBe('Elige un archivo .xlsx.');
    api.expectNone('/api/turnos/importacion');
  });

  it('no importa un archivo que se ha quitado', async () => {
    // Arrange
    elegir(new File(['x'], 'turnos.xlsx'));
    elegir();

    // Act
    await importar();

    // Assert
    expect(aviso()).toBe('Elige un archivo .xlsx.');
    api.expectNone('/api/turnos/importacion');
  });

  it('no avisa de cambios si ninguna fila se importa', async () => {
    // Arrange
    const avisado = vi.fn();
    fixture.componentInstance.importados.subscribe(avisado);
    elegir(new File(['x'], 'turnos.xlsx'));
    await importar();

    // Act
    api.expectOne('/api/turnos/importacion').flush({
      importadas: [],
      fallidas: [{ fila: 2, motivo: 'La fecha del turno es obligatoria.' }],
    });
    await fixture.whenStable();

    // Assert
    expect(avisado).not.toHaveBeenCalled();
    expect(pantalla.textContent).toContain('Filas importadas: 0.');
  });

  it('muestra el motivo si la API rechaza el archivo', async () => {
    // Arrange
    elegir(new File(['x'], 'turnos.xlsx'));
    await importar();

    // Act
    api
      .expectOne('/api/turnos/importacion')
      .flush(
        { detail: 'El archivo no es un Excel (.xlsx) válido.' },
        { status: 400, statusText: 'Bad Request' },
      );
    await fixture.whenStable();

    // Assert
    expect(aviso()).toBe('El archivo no es un Excel (.xlsx) válido.');
  });
});
