import { TestBed } from '@angular/core/testing';
import { App } from './app';

describe('App', () => {
  it('saluda al abrir la aplicación', async () => {
    // Arrange
    const fixture = TestBed.createComponent(App);

    // Act
    await fixture.whenStable();

    // Assert
    const pantalla = fixture.nativeElement as HTMLElement;
    expect(pantalla.querySelector('h1')?.textContent).toBe('Hola mundo');
  });
});
