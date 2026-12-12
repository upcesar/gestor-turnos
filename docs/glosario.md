# Glosario (lenguaje ubicuo)

| Término | Definición | En el código | No usar |
|---|---|---|---|
| Colaborador | Persona con nombre, email y país a la que se asignan turnos | `Colaborador` | empleado, usuario, trabajador |
| Turno | Franja de trabajo de un colaborador: fecha, hora de inicio y hora de fin | `Turno` | jornada, horario, `Shift` |
| Solape | Dos turnos del mismo colaborador que comparten tiempo; está prohibido | `SeSolapaCon` | conflicto, choque, `Overlap` |
| Festivo | Día no laborable en el país de un colaborador | `Festivo` | feriado, vacaciones, `Holiday` |
| País | País del colaborador; determina sus festivos | `Pais` | nacionalidad, región |
| Importación | Alta de turnos desde un archivo `.xlsx`, validada fila a fila | `ImportacionDeTurnos` | carga masiva, `Upload` |
| Informe de importación | Filas importadas y filas fallidas con el motivo de cada error | `InformeDeImportacion` | resultado, log |
| Exportación | Descarga en Excel de los turnos de un rango de fechas | `ExportacionDeTurnos` | reporte, `Download` |

Los casos límite de estos términos (por ejemplo, si dos turnos contiguos se solapan) están abiertos en
[las ambigüedades](requirements.md#ambigüedades).
