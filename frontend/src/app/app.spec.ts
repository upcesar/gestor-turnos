import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { App } from './app';

describe('App', () => {
  it('muestra el listado de turnos al abrir la aplicación', async () => {
    // Arrange
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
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
