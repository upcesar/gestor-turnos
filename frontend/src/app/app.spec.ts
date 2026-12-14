import { provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { App } from './app';
import { appConfig } from './app.config';

describe('App', () => {
  it('muestra el listado de turnos al abrir la aplicación', async () => {
    // Arrange: los proveedores con los que arranca, con la red simulada
    TestBed.configureTestingModule({
      providers: [...appConfig.providers, provideHttpClientTesting()],
    });
    const fixture = TestBed.createComponent(App);

    // Act
    await fixture.whenStable();

    // Assert
    const pantalla = fixture.nativeElement as HTMLElement;
    expect(pantalla.querySelector('h1')?.textContent).toBe('Gestor de turnos');
    expect(pantalla.querySelector('app-turno-listado')).not.toBeNull();
  });
});
