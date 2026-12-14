import { Component } from '@angular/core';
import { TurnoListado } from './turnos/turno-listado/turno-listado';

@Component({
  selector: 'app-root',
  imports: [TurnoListado],
  templateUrl: './app.html',
})
export class App {}
