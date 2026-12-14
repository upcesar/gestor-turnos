import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { Colaborador } from './colaborador';

@Injectable({ providedIn: 'root' })
export class ColaboradorService {
  private readonly http = inject(HttpClient);

  listar(): Observable<Colaborador[]> {
    return this.http.get<Colaborador[]>('/api/colaboradores');
  }
}
