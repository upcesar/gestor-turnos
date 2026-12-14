import { terminaAlDiaSiguiente } from './turno';

describe('Turno', () => {
  it.each([
    ['22:00', '06:00', true],
    ['18:00', '00:00', true],
    ['09:00', '14:00', false],
  ])('de %s a %s termina al día siguiente: %s', (horaInicio, horaFin, esperado) => {
    // Arrange
    const turno = { horaInicio, horaFin };

    // Act
    const resultado = terminaAlDiaSiguiente(turno);

    // Assert
    expect(resultado).toBe(esperado);
  });
});
