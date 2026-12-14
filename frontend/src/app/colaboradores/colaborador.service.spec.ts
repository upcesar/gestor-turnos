import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { firstValueFrom } from 'rxjs';
import { ColaboradorService } from './colaborador.service';

describe('ColaboradorService', () => {
  it('lista los colaboradores', async () => {
    // Arrange
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    const listado = firstValueFrom(TestBed.inject(ColaboradorService).listar());

    // Act
    TestBed.inject(HttpTestingController)
      .expectOne('/api/colaboradores')
      .flush([{ id: 'ana' }]);

    // Assert
    expect(await listado).toEqual([{ id: 'ana' }]);
  });
});
