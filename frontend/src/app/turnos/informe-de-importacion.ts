export interface FilaFallida {
  fila: number;
  motivo: string;
}

export interface InformeDeImportacion {
  importadas: { fila: number; turnoId: string }[];
  fallidas: FilaFallida[];
}
